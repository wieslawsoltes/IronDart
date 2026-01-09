// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Reflection;
using System.Reflection.Emit;
using IronDart.Backend.TypeSystem;
using IronDart.Kernel;

namespace IronDart.Backend.Emit;

/// <summary>
/// Compiles a Dart class to a .NET type.
/// </summary>
public class ClassCompiler
{
    private readonly TypeMapper _typeMapper;
    private readonly ModuleBuilder _moduleBuilder;
    
    public ClassCompiler(TypeMapper typeMapper, ModuleBuilder moduleBuilder)
    {
        _typeMapper = typeMapper;
        _moduleBuilder = moduleBuilder;
    }

    /// <summary>
    /// Compiles a Dart class to a TypeBuilder.
    /// </summary>
    public TypeBuilder CompileClass(Class dartClass, string? namespacePrefix = null)
    {
        var typeName = namespacePrefix != null 
            ? $"{namespacePrefix}.{dartClass.Name}"
            : dartClass.Name ?? "AnonymousClass";
        
        // Determine base type
        Type baseType = typeof(object);
        if (dartClass.SuperType is InterfaceType superType)
        {
            baseType = _typeMapper.MapType(superType);
        }
        
        // Determine interfaces
        var interfaces = dartClass.ImplementedTypes
            .Select(t => _typeMapper.MapType(t))
            .Where(t => t.IsInterface)
            .ToArray();
        
        // Create type attributes
        var typeAttributes = TypeAttributes.Public | TypeAttributes.Class;
        
        if (dartClass.IsAbstract)
            typeAttributes |= TypeAttributes.Abstract;
        
        if (dartClass.IsSealed)
            typeAttributes |= TypeAttributes.Sealed;
        
        // Create type builder
        var typeBuilder = _moduleBuilder.DefineType(
            typeName,
            typeAttributes,
            baseType,
            interfaces
        );
        
        // Register for forward references
        _typeMapper.RegisterTypeBuilder(dartClass, typeBuilder);
        
        // Add type parameters (generics)
        if (dartClass.TypeParameters.Count > 0)
        {
            var genericNames = dartClass.TypeParameters.Select(tp => tp.Name ?? "T").ToArray();
            var genericParams = typeBuilder.DefineGenericParameters(genericNames);
            
            // Set constraints
            for (int i = 0; i < dartClass.TypeParameters.Count; i++)
            {
                var dartParam = dartClass.TypeParameters[i];
                var genericParam = genericParams[i];
                
                if (dartParam.Bound != null)
                {
                    var boundType = _typeMapper.MapType(dartParam.Bound);
                    if (boundType.IsInterface)
                    {
                        genericParam.SetInterfaceConstraints(boundType);
                    }
                    else
                    {
                        genericParam.SetBaseTypeConstraint(boundType);
                    }
                }
            }
        }
        
        // Compile fields
        var fieldBuilders = new Dictionary<Field, FieldBuilder>();
        foreach (var field in dartClass.Fields)
        {
            var fieldBuilder = CompileField(typeBuilder, field);
            fieldBuilders[field] = fieldBuilder;
        }
        
        // Compile constructors
        foreach (var constructor in dartClass.Constructors)
        {
            CompileConstructor(typeBuilder, constructor, fieldBuilders);
        }
        
        // If no constructors, add default
        if (dartClass.Constructors.Count == 0 && !dartClass.IsAbstract)
        {
            var defaultCtor = typeBuilder.DefineConstructor(
                MethodAttributes.Public,
                CallingConventions.HasThis,
                Type.EmptyTypes
            );
            var il = defaultCtor.GetILGenerator();
            
            // Call base constructor
            il.Emit(OpCodes.Ldarg_0);
            var baseCtor = baseType.GetConstructor(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null) ?? typeof(object).GetConstructor(Type.EmptyTypes)!;
            il.Emit(OpCodes.Call, baseCtor);
            il.Emit(OpCodes.Ret);
        }
        
        // Compile procedures (methods)
        foreach (var procedure in dartClass.Procedures)
        {
            CompileProcedure(typeBuilder, procedure);
        }
        
        return typeBuilder;
    }

    /// <summary>
    /// Compiles a Dart field to a FieldBuilder.
    /// </summary>
    private FieldBuilder CompileField(TypeBuilder typeBuilder, Field field)
    {
        var fieldType = field.Type != null 
            ? _typeMapper.MapType(field.Type) 
            : typeof(object);
        
        var attributes = TypeMapper.GetFieldAttributes(field);
        
        // Create backing field
        var fieldName = field.Name ?? "field";
        if (field.Name?.StartsWith('_') != true)
        {
            // For public fields, use backing field pattern
            fieldName = $"<{fieldName}>k__BackingField";
        }
        
        var fieldBuilder = typeBuilder.DefineField(fieldName, fieldType, attributes);
        
        // For non-private fields, create property with getter/setter
        if (field.Name?.StartsWith('_') != true)
        {
            CreateProperty(typeBuilder, field, fieldBuilder);
        }
        
        return fieldBuilder;
    }

    /// <summary>
    /// Creates a property for a field (Dart's field access is via properties).
    /// </summary>
    private void CreateProperty(TypeBuilder typeBuilder, Field field, FieldBuilder fieldBuilder)
    {
        var propertyName = field.Name ?? "Property";
        var propertyType = fieldBuilder.FieldType;
        
        var propertyBuilder = typeBuilder.DefineProperty(
            propertyName,
            PropertyAttributes.None,
            propertyType,
            null
        );
        
        var methodAttributes = MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig;
        if (field.IsStatic)
            methodAttributes |= MethodAttributes.Static;
        else
            methodAttributes |= MethodAttributes.Virtual;
        
        // Getter
        var getterBuilder = typeBuilder.DefineMethod(
            $"get_{propertyName}",
            methodAttributes,
            propertyType,
            Type.EmptyTypes
        );
        
        var getterIL = getterBuilder.GetILGenerator();
        if (field.IsStatic)
        {
            getterIL.Emit(OpCodes.Ldsfld, fieldBuilder);
        }
        else
        {
            getterIL.Emit(OpCodes.Ldarg_0);
            getterIL.Emit(OpCodes.Ldfld, fieldBuilder);
        }
        getterIL.Emit(OpCodes.Ret);
        
        propertyBuilder.SetGetMethod(getterBuilder);
        
        // Setter (if not final)
        if (!field.IsFinal)
        {
            var setterBuilder = typeBuilder.DefineMethod(
                $"set_{propertyName}",
                methodAttributes,
                null,
                new[] { propertyType }
            );
            
            var setterIL = setterBuilder.GetILGenerator();
            if (field.IsStatic)
            {
                setterIL.Emit(OpCodes.Ldarg_0);
                setterIL.Emit(OpCodes.Stsfld, fieldBuilder);
            }
            else
            {
                setterIL.Emit(OpCodes.Ldarg_0);
                setterIL.Emit(OpCodes.Ldarg_1);
                setterIL.Emit(OpCodes.Stfld, fieldBuilder);
            }
            setterIL.Emit(OpCodes.Ret);
            
            propertyBuilder.SetSetMethod(setterBuilder);
        }
    }

    /// <summary>
    /// Compiles a Dart constructor.
    /// </summary>
    private void CompileConstructor(
        TypeBuilder typeBuilder, 
        Constructor constructor,
        Dictionary<Field, FieldBuilder> fieldBuilders)
    {
        var function = constructor.Function;
        if (function == null) return;
        
        // Get parameter types
        var paramTypes = function.PositionalParameters
            .Select(p => p.Type != null ? _typeMapper.MapType(p.Type) : typeof(object))
            .ToList();
        
        // Add named parameters as optional with defaults
        paramTypes.AddRange(function.NamedParameters
            .Select(p => p.Type != null ? _typeMapper.MapType(p.Type) : typeof(object)));
        
        var methodAttributes = MethodAttributes.Public;
        
        if (constructor.IsConst)
        {
            // Const constructors create immutable instances
            // In .NET, we'll just make them regular constructors
        }
        
        // Create constructor builder
        var ctorBuilder = typeBuilder.DefineConstructor(
            methodAttributes,
            CallingConventions.HasThis,
            paramTypes.ToArray()
        );
        
        // Define parameter names
        for (int i = 0; i < function.PositionalParameters.Count; i++)
        {
            ctorBuilder.DefineParameter(i + 1, ParameterAttributes.None, 
                function.PositionalParameters[i].Name ?? $"arg{i}");
        }
        
        for (int i = 0; i < function.NamedParameters.Count; i++)
        {
            var param = function.NamedParameters[i];
            var attr = param.IsRequired ? ParameterAttributes.None : ParameterAttributes.Optional;
            ctorBuilder.DefineParameter(
                function.PositionalParameters.Count + i + 1, 
                attr, 
                param.Name ?? $"named{i}");
        }
        
        var ctorIL = ctorBuilder.GetILGenerator();
        var methodCompiler2 = new MethodCompiler(_typeMapper, ctorIL);
        methodCompiler2.CompileConstructor(constructor);
    }

    /// <summary>
    /// Compiles a Dart procedure (method/getter/setter).
    /// </summary>
    private void CompileProcedure(TypeBuilder typeBuilder, Procedure procedure)
    {
        var function = procedure.Function;
        if (function == null) return;
        
        // Get return type
        var returnType = function.ReturnType != null 
            ? _typeMapper.MapType(function.ReturnType) 
            : typeof(void);
        
        // Get parameter types
        var paramTypes = function.PositionalParameters
            .Select(p => p.Type != null ? _typeMapper.MapType(p.Type) : typeof(object))
            .ToList();
        
        paramTypes.AddRange(function.NamedParameters
            .Select(p => p.Type != null ? _typeMapper.MapType(p.Type) : typeof(object)));
        
        var methodAttributes = TypeMapper.GetMethodAttributes(procedure);
        var callingConventions = TypeMapper.GetCallingConventions(procedure);
        
        // Handle different procedure kinds
        var methodName = procedure.Name ?? "Method";
        
        switch (procedure.Kind)
        {
            case ProcedureKind.Getter:
                methodName = $"get_{methodName}";
                methodAttributes |= MethodAttributes.SpecialName;
                break;
                
            case ProcedureKind.Setter:
                methodName = $"set_{methodName}";
                methodAttributes |= MethodAttributes.SpecialName;
                break;
                
            case ProcedureKind.Operator:
                methodName = GetOperatorMethodName(methodName);
                methodAttributes |= MethodAttributes.SpecialName;
                break;
        }
        
        // Handle generic methods
        GenericTypeParameterBuilder[]? genericParams = null;
        
        var methodBuilder = typeBuilder.DefineMethod(
            methodName,
            methodAttributes,
            callingConventions,
            returnType,
            paramTypes.ToArray()
        );
        
        // Add type parameters if generic
        if (function.TypeParameters.Count > 0)
        {
            var genericNames = function.TypeParameters.Select(tp => tp.Name ?? "T").ToArray();
            genericParams = methodBuilder.DefineGenericParameters(genericNames);
        }
        
        // Define parameters
        for (int i = 0; i < function.PositionalParameters.Count; i++)
        {
            var param = function.PositionalParameters[i];
            methodBuilder.DefineParameter(i + 1, ParameterAttributes.None, param.Name ?? $"arg{i}");
        }
        
        for (int i = 0; i < function.NamedParameters.Count; i++)
        {
            var param = function.NamedParameters[i];
            var attr = param.IsRequired ? ParameterAttributes.None : ParameterAttributes.Optional;
            methodBuilder.DefineParameter(
                function.PositionalParameters.Count + i + 1,
                attr,
                param.Name ?? $"named{i}");
        }
        
        // Compile method body (if not external/abstract)
        if (!procedure.IsExternal && !procedure.IsAbstract && function.Body != null)
        {
            var il = methodBuilder.GetILGenerator();
            var methodCompiler = new MethodCompiler(_typeMapper, il);
            methodCompiler.CompileProcedure(procedure);
        }
    }

    /// <summary>
    /// Gets the .NET operator method name for a Dart operator.
    /// </summary>
    private static string GetOperatorMethodName(string dartOperator)
    {
        return dartOperator switch
        {
            "+" => "op_Addition",
            "-" => "op_Subtraction",
            "*" => "op_Multiply",
            "/" => "op_Division",
            "~/" => "op_IntegerDivision",
            "%" => "op_Modulus",
            "==" => "op_Equality",
            "!=" => "op_Inequality",
            "<" => "op_LessThan",
            ">" => "op_GreaterThan",
            "<=" => "op_LessThanOrEqual",
            ">=" => "op_GreaterThanOrEqual",
            "&" => "op_BitwiseAnd",
            "|" => "op_BitwiseOr",
            "^" => "op_ExclusiveOr",
            "~" => "op_OnesComplement",
            "<<" => "op_LeftShift",
            ">>" => "op_RightShift",
            ">>>" => "op_UnsignedRightShift",
            "[]" => "get_Item",
            "[]=" => "set_Item",
            "unary-" => "op_UnaryNegation",
            _ => $"op_{dartOperator}"
        };
    }
}
