// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Reflection;
using System.Reflection.Emit;
using IronDart.Backend.Emit;
using IronDart.Backend.TypeSystem;
using IronDart.Kernel;

namespace IronDart.Backend;

/// <summary>
/// Compiles Dart Kernel IR components to .NET assemblies.
/// </summary>
public class DartCompiler
{
    private readonly CompilerOptions _options;
    
    /// <summary>
    /// Creates a new Dart compiler with the specified options.
    /// </summary>
    public DartCompiler(CompilerOptions? options = null)
    {
        _options = options ?? new CompilerOptions();
    }

    /// <summary>
    /// Compiles a Dart Kernel component to a .NET assembly.
    /// </summary>
    public Assembly Compile(Component component)
    {
        var assemblyName = new AssemblyName(_options.AssemblyName ?? "DartAssembly");
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            assemblyName,
            AssemblyBuilderAccess.RunAndCollect
        );
        
        var moduleBuilder = assemblyBuilder.DefineDynamicModule(assemblyName.Name!);
        var typeMapper = new TypeMapper(moduleBuilder);
        var classCompiler = new ClassCompiler(typeMapper, moduleBuilder);
        
        var typeBuilders = new List<TypeBuilder>();
        
        // First pass: Create type definitions for forward references
        foreach (var library in component.Libraries)
        {
            var namespaceName = GetNamespaceName(library);
            
            foreach (var cls in library.Classes)
            {
                var typeBuilder = classCompiler.CompileClass(cls, namespaceName);
                typeBuilders.Add(typeBuilder);
            }
        }
        
        // Second pass: Create all types
        var types = new List<Type>();
        foreach (var typeBuilder in typeBuilders)
        {
            try
            {
                var type = typeBuilder.CreateType();
                if (type != null)
                {
                    types.Add(type);
                }
            }
            catch (TypeLoadException ex)
            {
                if (_options.ThrowOnError)
                    throw;
                    
                Console.Error.WriteLine($"Warning: Could not create type {typeBuilder.Name}: {ex.Message}");
            }
        }
        
        // Compile top-level procedures into a static class
        foreach (var library in component.Libraries)
        {
            if (library.Procedures.Count > 0)
            {
                var namespaceName = GetNamespaceName(library);
                var topLevelClassName = $"{namespaceName}.TopLevel";
                
                var topLevelType = moduleBuilder.DefineType(
                    topLevelClassName,
                    TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed
                );
                
                foreach (var procedure in library.Procedures)
                {
                    CompileTopLevelProcedure(topLevelType, procedure, typeMapper);
                }
                
                topLevelType.CreateType();
            }
        }
        
        return assemblyBuilder;
    }

    /// <summary>
    /// Compiles a Dart Kernel component and saves it to a file.
    /// </summary>
    public void CompileToFile(Component component, string outputPath)
    {
        // Note: In .NET Core/5+, saving assemblies to disk requires different approach
        // For now, this is a placeholder that would require System.Reflection.Metadata
        // to write the PE file manually
        
        throw new NotSupportedException(
            "Saving assemblies to disk is not supported in .NET Core with AssemblyBuilder. " +
            "Use the Compile() method to get an in-memory assembly, or implement PE file writing.");
    }

    /// <summary>
    /// Compiles a single library to a type.
    /// </summary>
    public Type[] CompileLibrary(Library library, ModuleBuilder moduleBuilder)
    {
        var typeMapper = new TypeMapper(moduleBuilder);
        var classCompiler = new ClassCompiler(typeMapper, moduleBuilder);
        var namespaceName = GetNamespaceName(library);
        var types = new List<Type>();
        
        foreach (var cls in library.Classes)
        {
            var typeBuilder = classCompiler.CompileClass(cls, namespaceName);
            var type = typeBuilder.CreateType();
            if (type != null)
            {
                types.Add(type);
            }
        }
        
        return types.ToArray();
    }

    private void CompileTopLevelProcedure(TypeBuilder typeBuilder, Procedure procedure, TypeMapper typeMapper)
    {
        var function = procedure.Function;
        if (function == null) return;
        
        var returnType = function.ReturnType != null 
            ? typeMapper.MapType(function.ReturnType) 
            : typeof(void);
        
        var paramTypes = function.PositionalParameters
            .Select(p => p.Type != null ? typeMapper.MapType(p.Type) : typeof(object))
            .ToArray();
        
        var methodAttributes = MethodAttributes.Public | MethodAttributes.Static;
        
        var methodBuilder = typeBuilder.DefineMethod(
            procedure.Name ?? "Method",
            methodAttributes,
            returnType,
            paramTypes
        );
        
        if (!procedure.IsExternal && function.Body != null)
        {
            var il = methodBuilder.GetILGenerator();
            var methodCompiler = new MethodCompiler(typeMapper, il);
            methodCompiler.CompileProcedure(procedure);
        }
    }

    private static string GetNamespaceName(Library library)
    {
        var uriString = library.ImportUri?.ToString() ?? library.Name ?? "DartLibrary";
        
        // Convert dart: URIs to namespaces
        if (uriString.StartsWith("dart:"))
        {
            var name = uriString.Substring(5);
            return $"Dart.{CapitalizeFirst(name)}";
        }
        
        // Convert package: URIs
        if (uriString.StartsWith("package:"))
        {
            var parts = uriString.Substring(8).Split('/');
            return string.Join(".", parts.Take(parts.Length - 1).Select(CapitalizeFirst));
        }
        
        // Convert file paths
        if (uriString.Contains('/'))
        {
            var parts = uriString.Split('/');
            var fileName = Path.GetFileNameWithoutExtension(parts[^1]);
            return CapitalizeFirst(fileName);
        }
        
        return CapitalizeFirst(uriString);
    }

    private static string CapitalizeFirst(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}

/// <summary>
/// Options for the Dart compiler.
/// </summary>
public class CompilerOptions
{
    /// <summary>
    /// The name of the output assembly.
    /// </summary>
    public string? AssemblyName { get; set; }
    
    /// <summary>
    /// The output path for the compiled assembly.
    /// </summary>
    public string? OutputPath { get; set; }
    
    /// <summary>
    /// Whether to optimize the generated IL.
    /// </summary>
    public bool Optimize { get; set; }
    
    /// <summary>
    /// Whether to include debug information.
    /// </summary>
    public bool Debug { get; set; }
    
    /// <summary>
    /// Whether to throw exceptions on compilation errors.
    /// </summary>
    public bool ThrowOnError { get; set; } = true;
    
    /// <summary>
    /// The target framework version.
    /// </summary>
    public string? TargetFramework { get; set; }
    
    /// <summary>
    /// Additional assembly references to include.
    /// </summary>
    public List<string> References { get; } = new();
}
