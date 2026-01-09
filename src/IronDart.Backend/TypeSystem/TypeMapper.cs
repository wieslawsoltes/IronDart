// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System.Reflection;
using System.Reflection.Emit;
using IronDart.Kernel;

namespace IronDart.Backend.TypeSystem;

/// <summary>
/// Maps Dart types to .NET CLR types.
/// </summary>
public class TypeMapper
{
    private readonly ModuleBuilder _moduleBuilder;
    private readonly Dictionary<string, Type> _typeCache = new();
    private readonly Dictionary<Class, TypeBuilder> _pendingTypes = new();
    private readonly Dictionary<TypeParameter, GenericTypeParameterBuilder> _typeParameterMap = new();

    #region Core Type Mappings

    /// <summary>
    /// Gets the type mappings for Dart core types.
    /// </summary>
    public static IReadOnlyDictionary<string, Type> CoreTypeMappings { get; } = new Dictionary<string, Type>
    {
        // Numeric types
        ["dart:core::int"] = typeof(long),
        ["dart:core::double"] = typeof(double),
        ["dart:core::num"] = typeof(double), // num is the supertype, use double
        
        // Boolean and string
        ["dart:core::bool"] = typeof(bool),
        ["dart:core::String"] = typeof(string),
        
        // Object hierarchy
        ["dart:core::Object"] = typeof(object),
        ["dart:core::Null"] = typeof(object), // Null represented as null reference
        ["dart:core::dynamic"] = typeof(object),
        ["dart:core::void"] = typeof(void),
        ["dart:core::Never"] = typeof(void), // Never returns, use void
        
        // Collection types
        ["dart:core::List"] = typeof(List<>),
        ["dart:core::Map"] = typeof(Dictionary<,>),
        ["dart:core::Set"] = typeof(HashSet<>),
        ["dart:core::Iterable"] = typeof(IEnumerable<>),
        ["dart:core::Iterator"] = typeof(IEnumerator<>),
        
        // Async types
        ["dart:async::Future"] = typeof(Task<>),
        ["dart:async::FutureOr"] = typeof(object), // FutureOr<T> can be T or Future<T>
        ["dart:async::Stream"] = typeof(IAsyncEnumerable<>),
        ["dart:async::StreamSubscription"] = typeof(IAsyncDisposable),
        ["dart:async::Completer"] = typeof(TaskCompletionSource<>),
        
        // Function type (generic representation)
        ["dart:core::Function"] = typeof(Delegate),
        
        // Type type
        ["dart:core::Type"] = typeof(Type),
        
        // Symbol type
        ["dart:core::Symbol"] = typeof(string), // Symbols as strings in .NET
        
        // Duration and DateTime
        ["dart:core::Duration"] = typeof(TimeSpan),
        ["dart:core::DateTime"] = typeof(DateTime),
        ["dart:core::Stopwatch"] = typeof(System.Diagnostics.Stopwatch),
        
        // Uri
        ["dart:core::Uri"] = typeof(Uri),
        
        // BigInt
        ["dart:core::BigInt"] = typeof(System.Numerics.BigInteger),
        
        // RegExp
        ["dart:core::RegExp"] = typeof(System.Text.RegularExpressions.Regex),
        
        // Exceptions
        ["dart:core::Exception"] = typeof(Exception),
        ["dart:core::Error"] = typeof(Exception),
        ["dart:core::ArgumentError"] = typeof(ArgumentException),
        ["dart:core::RangeError"] = typeof(ArgumentOutOfRangeException),
        ["dart:core::StateError"] = typeof(InvalidOperationException),
        ["dart:core::UnsupportedError"] = typeof(NotSupportedException),
        ["dart:core::FormatException"] = typeof(FormatException),
        ["dart:core::TypeError"] = typeof(InvalidCastException),
        ["dart:core::NoSuchMethodError"] = typeof(MissingMethodException),
        
        // Typed data
        ["dart:typed_data::Uint8List"] = typeof(byte[]),
        ["dart:typed_data::Int8List"] = typeof(sbyte[]),
        ["dart:typed_data::Uint16List"] = typeof(ushort[]),
        ["dart:typed_data::Int16List"] = typeof(short[]),
        ["dart:typed_data::Uint32List"] = typeof(uint[]),
        ["dart:typed_data::Int32List"] = typeof(int[]),
        ["dart:typed_data::Uint64List"] = typeof(ulong[]),
        ["dart:typed_data::Int64List"] = typeof(long[]),
        ["dart:typed_data::Float32List"] = typeof(float[]),
        ["dart:typed_data::Float64List"] = typeof(double[]),
        ["dart:typed_data::ByteBuffer"] = typeof(byte[]),
        ["dart:typed_data::ByteData"] = typeof(Memory<byte>),
        
        // Math
        ["dart:math::Point"] = typeof(System.Drawing.Point),
        ["dart:math::Rectangle"] = typeof(System.Drawing.Rectangle),
        ["dart:math::Random"] = typeof(Random),
        
        // IO types
        ["dart:io::File"] = typeof(System.IO.FileInfo),
        ["dart:io::Directory"] = typeof(System.IO.DirectoryInfo),
        ["dart:io::Platform"] = typeof(Environment),
    };

    /// <summary>
    /// Mappings for primitive types by simple name (for quick lookup).
    /// </summary>
    private static readonly Dictionary<string, Type> s_primitivesByName = new()
    {
        ["int"] = typeof(long),
        ["double"] = typeof(double),
        ["num"] = typeof(double),
        ["bool"] = typeof(bool),
        ["String"] = typeof(string),
        ["Object"] = typeof(object),
        ["dynamic"] = typeof(object),
        ["void"] = typeof(void),
        ["Never"] = typeof(void),
        ["Null"] = typeof(object),
    };

    #endregion

    public TypeMapper(ModuleBuilder moduleBuilder)
    {
        _moduleBuilder = moduleBuilder;
        
        // Initialize cache with core mappings
        foreach (var mapping in CoreTypeMappings)
        {
            _typeCache[mapping.Key] = mapping.Value;
        }
    }

    #region Type Mapping Methods

    /// <summary>
    /// Maps a Dart type to a .NET type.
    /// </summary>
    public Type MapType(DartType dartType)
    {
        return dartType switch
        {
            null => typeof(object),
            InterfaceType interfaceType => MapInterfaceType(interfaceType),
            FunctionType functionType => MapFunctionType(functionType),
            TypeParameterType typeParamType => MapTypeParameterType(typeParamType),
            TypedefType typedefType => MapTypedefType(typedefType),
            RecordType recordType => MapRecordType(recordType),
            FutureOrType futureOrType => MapFutureOrType(futureOrType),
            ExtensionType extensionType => MapExtensionType(extensionType),
            DynamicType => typeof(object),
            VoidType => typeof(void),
            NeverType => typeof(void),
            NullType => typeof(object),
            InvalidType => typeof(object),
            _ => typeof(object) // Fallback
        };
    }

    /// <summary>
    /// Maps a Dart type to a .NET type, taking nullability into account.
    /// </summary>
    public Type MapTypeWithNullability(DartType dartType)
    {
        var baseType = MapType(dartType);
        
        // Don't wrap void in Nullable - void cannot be a type argument
        if (baseType == typeof(void))
        {
            return baseType;
        }
        
        // Value types need to be wrapped in Nullable<T> for nullable Dart types
        if (baseType.IsValueType && dartType.Nullability == Nullability.Nullable)
        {
            return typeof(Nullable<>).MakeGenericType(baseType);
        }
        
        return baseType;
    }

    /// <summary>
    /// Maps a Dart interface type (class type) to a .NET type.
    /// </summary>
    private Type MapInterfaceType(InterfaceType interfaceType)
    {
        var dartClass = interfaceType.Class;
        if (dartClass == null)
            return typeof(object);

        // Build canonical name
        var canonicalName = BuildCanonicalName(dartClass);
        
        // Check cache first
        if (_typeCache.TryGetValue(canonicalName, out var cachedType))
        {
            // Handle generic type arguments
            if (interfaceType.TypeArguments.Count > 0 && cachedType.IsGenericTypeDefinition)
            {
                var typeArgs = interfaceType.TypeArguments.Select(MapType).ToArray();
                try
                {
                    return cachedType.MakeGenericType(typeArgs);
                }
                catch
                {
                    // If generic instantiation fails, return the open generic type
                    return cachedType;
                }
            }
            return cachedType;
        }

        // Check primitive names
        if (dartClass.Name != null && s_primitivesByName.TryGetValue(dartClass.Name, out var primitiveType))
        {
            return primitiveType;
        }

        // Check if we have a pending type builder
        if (_pendingTypes.TryGetValue(dartClass, out var typeBuilder))
        {
            return typeBuilder;
        }

        // Type not found - return object as fallback
        return typeof(object);
    }

    /// <summary>
    /// Maps a Dart function type to a .NET delegate type.
    /// </summary>
    private Type MapFunctionType(FunctionType functionType)
    {
        var returnType = MapType(functionType.ReturnType);
        var paramTypes = functionType.PositionalParameters.Select(MapType).ToList();
        
        // Add named parameters as additional positional (order matters in .NET)
        paramTypes.AddRange(functionType.NamedParameters.Select(n => MapType(n.Type)));
        
        // Use Func<> or Action<> delegates
        if (returnType == typeof(void))
        {
            return GetActionType(paramTypes.ToArray());
        }
        else
        {
            var allTypes = paramTypes.Append(returnType).ToArray();
            return GetFuncType(allTypes);
        }
    }

    /// <summary>
    /// Gets an Action type for the given parameter types.
    /// </summary>
    private static Type GetActionType(Type[] paramTypes)
    {
        return paramTypes.Length switch
        {
            0 => typeof(Action),
            1 => typeof(Action<>).MakeGenericType(paramTypes),
            2 => typeof(Action<,>).MakeGenericType(paramTypes),
            3 => typeof(Action<,,>).MakeGenericType(paramTypes),
            4 => typeof(Action<,,,>).MakeGenericType(paramTypes),
            5 => typeof(Action<,,,,>).MakeGenericType(paramTypes),
            6 => typeof(Action<,,,,,>).MakeGenericType(paramTypes),
            7 => typeof(Action<,,,,,,>).MakeGenericType(paramTypes),
            8 => typeof(Action<,,,,,,,>).MakeGenericType(paramTypes),
            9 => typeof(Action<,,,,,,,,>).MakeGenericType(paramTypes),
            10 => typeof(Action<,,,,,,,,,>).MakeGenericType(paramTypes),
            11 => typeof(Action<,,,,,,,,,,>).MakeGenericType(paramTypes),
            12 => typeof(Action<,,,,,,,,,,,>).MakeGenericType(paramTypes),
            13 => typeof(Action<,,,,,,,,,,,,>).MakeGenericType(paramTypes),
            14 => typeof(Action<,,,,,,,,,,,,,>).MakeGenericType(paramTypes),
            15 => typeof(Action<,,,,,,,,,,,,,,>).MakeGenericType(paramTypes),
            16 => typeof(Action<,,,,,,,,,,,,,,,>).MakeGenericType(paramTypes),
            _ => typeof(Delegate) // Fallback for many parameters
        };
    }

    /// <summary>
    /// Gets a Func type for the given parameter types (last is return type).
    /// </summary>
    private static Type GetFuncType(Type[] allTypes)
    {
        return allTypes.Length switch
        {
            1 => typeof(Func<>).MakeGenericType(allTypes),
            2 => typeof(Func<,>).MakeGenericType(allTypes),
            3 => typeof(Func<,,>).MakeGenericType(allTypes),
            4 => typeof(Func<,,,>).MakeGenericType(allTypes),
            5 => typeof(Func<,,,,>).MakeGenericType(allTypes),
            6 => typeof(Func<,,,,,>).MakeGenericType(allTypes),
            7 => typeof(Func<,,,,,,>).MakeGenericType(allTypes),
            8 => typeof(Func<,,,,,,,>).MakeGenericType(allTypes),
            9 => typeof(Func<,,,,,,,,>).MakeGenericType(allTypes),
            10 => typeof(Func<,,,,,,,,,>).MakeGenericType(allTypes),
            11 => typeof(Func<,,,,,,,,,,>).MakeGenericType(allTypes),
            12 => typeof(Func<,,,,,,,,,,,>).MakeGenericType(allTypes),
            13 => typeof(Func<,,,,,,,,,,,,>).MakeGenericType(allTypes),
            14 => typeof(Func<,,,,,,,,,,,,,>).MakeGenericType(allTypes),
            15 => typeof(Func<,,,,,,,,,,,,,,>).MakeGenericType(allTypes),
            16 => typeof(Func<,,,,,,,,,,,,,,,>).MakeGenericType(allTypes),
            17 => typeof(Func<,,,,,,,,,,,,,,,,>).MakeGenericType(allTypes),
            _ => typeof(Delegate) // Fallback for many parameters
        };
    }

    /// <summary>
    /// Maps a type parameter to its .NET representation.
    /// </summary>
    private Type MapTypeParameterType(TypeParameterType typeParamType)
    {
        var parameter = typeParamType.Parameter;
        
        // Check if we have a registered generic type parameter
        if (parameter != null && _typeParameterMap.TryGetValue(parameter, out var genericParam))
        {
            return genericParam;
        }
        
        // Fall back to the bound or object
        if (parameter?.Bound != null)
        {
            return MapType(parameter.Bound);
        }
        
        return typeof(object);
    }

    /// <summary>
    /// Maps a typedef type to its underlying .NET type.
    /// </summary>
    private Type MapTypedefType(TypedefType typedefType)
    {
        var typedef = typedefType.Typedef;
        if (typedef?.Type != null)
        {
            return MapType(typedef.Type);
        }
        return typeof(object);
    }

    /// <summary>
    /// Maps a record type to a .NET type.
    /// Records map to ValueTuple in .NET.
    /// </summary>
    private Type MapRecordType(RecordType recordType)
    {
        var fieldTypes = recordType.Positional.Select(MapType).ToList();
        fieldTypes.AddRange(recordType.Named.Select(n => MapType(n.Type)));
        
        return fieldTypes.Count switch
        {
            0 => typeof(ValueTuple),
            1 => typeof(ValueTuple<>).MakeGenericType(fieldTypes.ToArray()),
            2 => typeof(ValueTuple<,>).MakeGenericType(fieldTypes.ToArray()),
            3 => typeof(ValueTuple<,,>).MakeGenericType(fieldTypes.ToArray()),
            4 => typeof(ValueTuple<,,,>).MakeGenericType(fieldTypes.ToArray()),
            5 => typeof(ValueTuple<,,,,>).MakeGenericType(fieldTypes.ToArray()),
            6 => typeof(ValueTuple<,,,,,>).MakeGenericType(fieldTypes.ToArray()),
            7 => typeof(ValueTuple<,,,,,,>).MakeGenericType(fieldTypes.ToArray()),
            _ => typeof(object) // Large tuples would need nesting
        };
    }

    /// <summary>
    /// Maps a FutureOr type to .NET.
    /// FutureOr&lt;T&gt; can be either T or Future&lt;T&gt;, so we use object.
    /// </summary>
    private Type MapFutureOrType(FutureOrType futureOrType)
    {
        // FutureOr<T> is a union type - T | Future<T>
        // In .NET, we represent this as object since it can be either
        // A better approach would be Task<T> with immediate values boxed
        var innerType = MapType(futureOrType.TypeArgument);
        return typeof(object); // Could also return Task<innerType>
    }

    /// <summary>
    /// Maps an extension type to its representation type.
    /// </summary>
    private Type MapExtensionType(ExtensionType extensionType)
    {
        var extension = extensionType.Extension;
        if (extension?.OnType != null)
        {
            return MapType(extension.OnType);
        }
        return typeof(object);
    }

    #endregion

    #region Registration Methods

    /// <summary>
    /// Builds a canonical name for a class.
    /// </summary>
    public static string BuildCanonicalName(Class dartClass)
    {
        var library = dartClass.Parent as Library;
        var libraryUri = library?.ImportUri?.ToString() ?? "unknown";
        return $"{libraryUri}::{dartClass.Name}";
    }

    /// <summary>
    /// Builds a canonical name for a class by library and name.
    /// </summary>
    public static string BuildCanonicalName(string libraryUri, string className)
    {
        return $"{libraryUri}::{className}";
    }

    /// <summary>
    /// Registers a type builder for a Dart class.
    /// </summary>
    public void RegisterTypeBuilder(Class dartClass, TypeBuilder typeBuilder)
    {
        _pendingTypes[dartClass] = typeBuilder;
        var canonicalName = BuildCanonicalName(dartClass);
        _typeCache[canonicalName] = typeBuilder;
    }

    /// <summary>
    /// Registers a completed type.
    /// </summary>
    public void RegisterType(string canonicalName, Type type)
    {
        _typeCache[canonicalName] = type;
    }

    /// <summary>
    /// Registers a type parameter mapping.
    /// </summary>
    public void RegisterTypeParameter(TypeParameter dartParam, GenericTypeParameterBuilder netParam)
    {
        _typeParameterMap[dartParam] = netParam;
    }

    /// <summary>
    /// Clears type parameter mappings (call after method/class completion).
    /// </summary>
    public void ClearTypeParameters()
    {
        _typeParameterMap.Clear();
    }

    /// <summary>
    /// Tries to get a cached type by canonical name.
    /// </summary>
    public bool TryGetType(string canonicalName, out Type type)
    {
        return _typeCache.TryGetValue(canonicalName, out type!);
    }

    #endregion

    #region Attribute Helpers

    /// <summary>
    /// Gets the .NET method attributes for a Dart procedure.
    /// </summary>
    public static MethodAttributes GetMethodAttributes(Procedure procedure)
    {
        var attributes = MethodAttributes.HideBySig;

        if (procedure.IsStatic)
            attributes |= MethodAttributes.Static;
        
        // Visibility
        if (procedure.Name?.StartsWith('_') == true)
            attributes |= MethodAttributes.Private;
        else
            attributes |= MethodAttributes.Public;

        // Virtual/Abstract
        if (procedure.IsAbstract)
            attributes |= MethodAttributes.Abstract | MethodAttributes.Virtual;
        else if (!procedure.IsStatic)
            attributes |= MethodAttributes.Virtual; // Dart methods are virtual by default

        return attributes;
    }

    /// <summary>
    /// Gets the .NET field attributes for a Dart field.
    /// </summary>
    public static FieldAttributes GetFieldAttributes(Field field)
    {
        var attributes = FieldAttributes.PrivateScope;

        // In .NET, fields should generally be private with properties
        // But for simplicity, we'll make them match Dart visibility
        if (field.Name?.StartsWith('_') == true)
            attributes |= FieldAttributes.Private;
        else
            attributes |= FieldAttributes.Public;

        if (field.IsStatic)
            attributes |= FieldAttributes.Static;

        if (field.IsFinal && !field.IsLate)
            attributes |= FieldAttributes.InitOnly;

        return attributes;
    }

    /// <summary>
    /// Gets the .NET type attributes for a Dart class.
    /// </summary>
    public static TypeAttributes GetTypeAttributes(Class dartClass)
    {
        var attributes = TypeAttributes.Class;
        
        // Visibility
        if (dartClass.Name?.StartsWith('_') == true)
            attributes |= TypeAttributes.NotPublic;
        else
            attributes |= TypeAttributes.Public;
        
        // Abstract
        if (dartClass.IsAbstract)
            attributes |= TypeAttributes.Abstract;
        
        // Sealed (final classes in Dart 3.0+)
        // Note: In Dart, classes are not sealed by default, but we could check for 'final' modifier
        
        return attributes;
    }

    /// <summary>
    /// Gets the calling convention for a procedure.
    /// </summary>
    public static CallingConventions GetCallingConventions(Procedure procedure)
    {
        return procedure.IsStatic 
            ? CallingConventions.Standard 
            : CallingConventions.HasThis;
    }

    #endregion

    #region Type Checking Helpers

    /// <summary>
    /// Checks if a Dart type maps to a .NET value type.
    /// </summary>
    public bool IsValueType(DartType dartType)
    {
        var netType = MapType(dartType);
        return netType.IsValueType;
    }

    /// <summary>
    /// Checks if a Dart type maps to a .NET reference type.
    /// </summary>
    public bool IsReferenceType(DartType dartType)
    {
        var netType = MapType(dartType);
        return !netType.IsValueType;
    }

    /// <summary>
    /// Checks if a Dart type is a primitive (int, double, bool, String).
    /// </summary>
    public static bool IsPrimitive(DartType dartType)
    {
        if (dartType is not InterfaceType interfaceType)
            return dartType is DynamicType or VoidType or NullType or NeverType;
        
        var name = interfaceType.Class?.Name;
        return name is "int" or "double" or "num" or "bool" or "String";
    }

    /// <summary>
    /// Checks if a Dart type is numeric (int, double, num).
    /// </summary>
    public static bool IsNumeric(DartType dartType)
    {
        if (dartType is not InterfaceType interfaceType)
            return false;
        
        var name = interfaceType.Class?.Name;
        return name is "int" or "double" or "num";
    }

    /// <summary>
    /// Gets the default value for a Dart type in .NET.
    /// </summary>
    public object? GetDefaultValue(DartType dartType)
    {
        var netType = MapType(dartType);
        
        if (netType == typeof(void))
            return null;
        
        if (netType.IsValueType)
            return Activator.CreateInstance(netType);
        
        return null;
    }

    #endregion
}
