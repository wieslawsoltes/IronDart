// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;

namespace IronDart.Runtime.Interop;

/// <summary>
/// Native bridges for dart:clr interop operations.
/// Provides .NET CLR interoperability for loading assemblies,
/// instantiating types, and invoking methods.
/// </summary>
public static class ClrBridge
{
    private static readonly ConcurrentDictionary<string, Assembly> _loadedAssemblies = new();
    private static readonly ConcurrentDictionary<string, Type> _typeCache = new();

    #region Assembly Loading

    /// <summary>
    /// Loads an assembly by name.
    /// </summary>
    public static Assembly LoadAssembly(string assemblyName)
    {
        return _loadedAssemblies.GetOrAdd(assemblyName, name =>
        {
            try
            {
                return Assembly.Load(name);
            }
            catch
            {
                // Try loading as a file path
                return Assembly.LoadFrom(name);
            }
        });
    }

    /// <summary>
    /// Loads an assembly from a file path.
    /// </summary>
    public static Assembly LoadAssemblyFrom(string path)
    {
        return _loadedAssemblies.GetOrAdd(path, p => Assembly.LoadFrom(p));
    }

    /// <summary>
    /// Loads an assembly from bytes.
    /// </summary>
    public static Assembly LoadAssemblyFromBytes(byte[] assemblyBytes, byte[]? symbolBytes = null)
    {
        return symbolBytes != null
            ? Assembly.Load(assemblyBytes, symbolBytes)
            : Assembly.Load(assemblyBytes);
    }

    /// <summary>
    /// Gets all loaded assemblies.
    /// </summary>
    public static IEnumerable<Assembly> GetLoadedAssemblies()
    {
        return AppDomain.CurrentDomain.GetAssemblies();
    }

    /// <summary>
    /// Gets an assembly by name from loaded assemblies.
    /// </summary>
    public static Assembly? GetAssembly(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => a.GetName().Name == name || a.FullName == name);
    }

    #endregion

    #region Type Resolution

    /// <summary>
    /// Gets a type by name.
    /// </summary>
    public static Type? GetType(string typeName)
    {
        return _typeCache.GetOrAdd(typeName, name =>
        {
            // Try direct lookup
            var type = Type.GetType(name);
            if (type != null) return type;

            // Search all assemblies
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(name);
                if (type != null) return type;
            }

            return null!;
        });
    }

    /// <summary>
    /// Gets a type from a specific assembly.
    /// </summary>
    public static Type? GetType(Assembly assembly, string typeName)
    {
        return assembly.GetType(typeName);
    }

    /// <summary>
    /// Gets all types from an assembly.
    /// </summary>
    public static IEnumerable<Type> GetTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t != null).Cast<Type>();
        }
    }

    /// <summary>
    /// Gets types matching a predicate.
    /// </summary>
    public static IEnumerable<Type> FindTypes(Func<Type, bool> predicate)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t != null).Cast<Type>().ToArray();
            }

            foreach (var type in types.Where(predicate))
            {
                yield return type;
            }
        }
    }

    #endregion

    #region Object Creation

    /// <summary>
    /// Creates an instance of a type.
    /// </summary>
    public static object? CreateInstance(Type type, params object?[]? args)
    {
        return Activator.CreateInstance(type, args);
    }

    /// <summary>
    /// Creates an instance of a type by name.
    /// </summary>
    public static object? CreateInstance(string typeName, params object?[]? args)
    {
        var type = GetType(typeName);
        if (type == null)
        {
            throw new TypeLoadException($"Type not found: {typeName}");
        }
        return CreateInstance(type, args);
    }

    /// <summary>
    /// Creates a generic type instance.
    /// </summary>
    public static object? CreateGenericInstance(Type genericType, Type[] typeArguments, params object?[]? args)
    {
        var constructedType = genericType.MakeGenericType(typeArguments);
        return CreateInstance(constructedType, args);
    }

    #endregion

    #region Method Invocation

    /// <summary>
    /// Invokes a static method.
    /// </summary>
    public static object? InvokeStatic(Type type, string methodName, params object?[]? args)
    {
        var method = FindMethod(type, methodName, args, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (method == null)
        {
            throw new MissingMethodException(type.FullName, methodName);
        }
        return method.Invoke(null, args);
    }

    /// <summary>
    /// Invokes an instance method.
    /// </summary>
    public static object? InvokeMethod(object instance, string methodName, params object?[]? args)
    {
        var type = instance.GetType();
        var method = FindMethod(type, methodName, args, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (method == null)
        {
            throw new MissingMethodException(type.FullName, methodName);
        }
        return method.Invoke(instance, args);
    }

    /// <summary>
    /// Invokes a generic method.
    /// </summary>
    public static object? InvokeGenericMethod(object instance, string methodName, Type[] typeArguments, params object?[]? args)
    {
        var type = instance.GetType();
        var method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (method == null)
        {
            throw new MissingMethodException(type.FullName, methodName);
        }
        var genericMethod = method.MakeGenericMethod(typeArguments);
        return genericMethod.Invoke(instance, args);
    }

    private static MethodInfo? FindMethod(Type type, string name, object?[]? args, BindingFlags flags)
    {
        // Try exact match first
        var methods = type.GetMethods(flags).Where(m => m.Name == name).ToList();
        
        if (methods.Count == 0) return null;
        if (methods.Count == 1) return methods[0];

        // Find best match based on argument count and types
        var argCount = args?.Length ?? 0;
        foreach (var method in methods)
        {
            var parameters = method.GetParameters();
            if (parameters.Length == argCount)
            {
                bool match = true;
                for (int i = 0; i < argCount && match; i++)
                {
                    if (args![i] != null)
                    {
                        var argType = args[i]!.GetType();
                        if (!parameters[i].ParameterType.IsAssignableFrom(argType))
                        {
                            match = false;
                        }
                    }
                }
                if (match) return method;
            }
        }

        // Fall back to first method with matching arg count
        return methods.FirstOrDefault(m => m.GetParameters().Length == argCount) ?? methods[0];
    }

    #endregion

    #region Property Access

    /// <summary>
    /// Gets a static property value.
    /// </summary>
    public static object? GetStaticProperty(Type type, string propertyName)
    {
        var property = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (property == null)
        {
            throw new MissingMemberException(type.FullName, propertyName);
        }
        return property.GetValue(null);
    }

    /// <summary>
    /// Sets a static property value.
    /// </summary>
    public static void SetStaticProperty(Type type, string propertyName, object? value)
    {
        var property = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (property == null)
        {
            throw new MissingMemberException(type.FullName, propertyName);
        }
        property.SetValue(null, value);
    }

    /// <summary>
    /// Gets an instance property value.
    /// </summary>
    public static object? GetProperty(object instance, string propertyName)
    {
        var type = instance.GetType();
        var property = type.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (property == null)
        {
            throw new MissingMemberException(type.FullName, propertyName);
        }
        return property.GetValue(instance);
    }

    /// <summary>
    /// Sets an instance property value.
    /// </summary>
    public static void SetProperty(object instance, string propertyName, object? value)
    {
        var type = instance.GetType();
        var property = type.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (property == null)
        {
            throw new MissingMemberException(type.FullName, propertyName);
        }
        property.SetValue(instance, value);
    }

    #endregion

    #region Field Access

    /// <summary>
    /// Gets a static field value.
    /// </summary>
    public static object? GetStaticField(Type type, string fieldName)
    {
        var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new MissingFieldException(type.FullName, fieldName);
        }
        return field.GetValue(null);
    }

    /// <summary>
    /// Sets a static field value.
    /// </summary>
    public static void SetStaticField(Type type, string fieldName, object? value)
    {
        var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new MissingFieldException(type.FullName, fieldName);
        }
        field.SetValue(null, value);
    }

    /// <summary>
    /// Gets an instance field value.
    /// </summary>
    public static object? GetField(object instance, string fieldName)
    {
        var type = instance.GetType();
        var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new MissingFieldException(type.FullName, fieldName);
        }
        return field.GetValue(instance);
    }

    /// <summary>
    /// Sets an instance field value.
    /// </summary>
    public static void SetField(object instance, string fieldName, object? value)
    {
        var type = instance.GetType();
        var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new MissingFieldException(type.FullName, fieldName);
        }
        field.SetValue(instance, value);
    }

    #endregion

    #region Type Information

    /// <summary>
    /// Checks if a type is assignable to another type.
    /// </summary>
    public static bool IsAssignableTo(Type source, Type target)
    {
        return target.IsAssignableFrom(source);
    }

    /// <summary>
    /// Checks if an object is an instance of a type.
    /// </summary>
    public static bool IsInstance(object obj, Type type)
    {
        return type.IsInstanceOfType(obj);
    }

    /// <summary>
    /// Gets the base types of a type.
    /// </summary>
    public static IEnumerable<Type> GetBaseTypes(Type type)
    {
        var current = type.BaseType;
        while (current != null)
        {
            yield return current;
            current = current.BaseType;
        }
    }

    /// <summary>
    /// Gets the interfaces implemented by a type.
    /// </summary>
    public static IEnumerable<Type> GetInterfaces(Type type)
    {
        return type.GetInterfaces();
    }

    /// <summary>
    /// Gets constructors of a type.
    /// </summary>
    public static IEnumerable<ConstructorInfo> GetConstructors(Type type)
    {
        return type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    }

    /// <summary>
    /// Gets methods of a type.
    /// </summary>
    public static IEnumerable<MethodInfo> GetMethods(Type type, bool includeNonPublic = false)
    {
        var flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
        if (includeNonPublic) flags |= BindingFlags.NonPublic;
        return type.GetMethods(flags);
    }

    /// <summary>
    /// Gets properties of a type.
    /// </summary>
    public static IEnumerable<PropertyInfo> GetProperties(Type type, bool includeNonPublic = false)
    {
        var flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
        if (includeNonPublic) flags |= BindingFlags.NonPublic;
        return type.GetProperties(flags);
    }

    /// <summary>
    /// Gets fields of a type.
    /// </summary>
    public static IEnumerable<FieldInfo> GetFields(Type type, bool includeNonPublic = false)
    {
        var flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
        if (includeNonPublic) flags |= BindingFlags.NonPublic;
        return type.GetFields(flags);
    }

    #endregion

    #region Event Handling

    /// <summary>
    /// Subscribes to an event.
    /// </summary>
    public static void AddEventHandler(object instance, string eventName, Delegate handler)
    {
        var type = instance.GetType();
        var eventInfo = type.GetEvent(eventName);
        if (eventInfo == null)
        {
            throw new MissingMemberException(type.FullName, eventName);
        }
        eventInfo.AddEventHandler(instance, handler);
    }

    /// <summary>
    /// Unsubscribes from an event.
    /// </summary>
    public static void RemoveEventHandler(object instance, string eventName, Delegate handler)
    {
        var type = instance.GetType();
        var eventInfo = type.GetEvent(eventName);
        if (eventInfo == null)
        {
            throw new MissingMemberException(type.FullName, eventName);
        }
        eventInfo.RemoveEventHandler(instance, handler);
    }

    /// <summary>
    /// Creates a delegate for an event handler.
    /// </summary>
    public static Delegate CreateEventDelegate(Type eventHandlerType, Action<object?, object?> handler)
    {
        var invokeMethod = eventHandlerType.GetMethod("Invoke");
        if (invokeMethod == null)
        {
            throw new InvalidOperationException($"Type {eventHandlerType} is not a delegate type");
        }

        // For EventHandler and EventHandler<T>, create compatible delegate
        return Delegate.CreateDelegate(eventHandlerType, handler.Target, handler.Method);
    }

    #endregion

    #region Array Operations

    /// <summary>
    /// Creates an array of the specified type.
    /// </summary>
    public static Array CreateArray(Type elementType, int length)
    {
        return Array.CreateInstance(elementType, length);
    }

    /// <summary>
    /// Creates a multi-dimensional array.
    /// </summary>
    public static Array CreateArray(Type elementType, params int[] lengths)
    {
        return Array.CreateInstance(elementType, lengths);
    }

    #endregion

    #region Conversion

    /// <summary>
    /// Converts an object to the specified type.
    /// </summary>
    public static object? Convert(object? value, Type targetType)
    {
        if (value == null) return null;
        if (targetType.IsInstanceOfType(value)) return value;
        
        return System.Convert.ChangeType(value, targetType);
    }

    /// <summary>
    /// Casts an object to the specified type.
    /// </summary>
    public static T? Cast<T>(object? value)
    {
        if (value == null) return default;
        return (T)value;
    }

    #endregion
}

/// <summary>
/// Wrapper for a .NET object that provides dynamic-like access.
/// </summary>
public sealed class ClrObject
{
    private readonly object _instance;

    public ClrObject(object instance)
    {
        _instance = instance ?? throw new ArgumentNullException(nameof(instance));
    }

    public object Instance => _instance;
    public Type Type => _instance.GetType();

    public object? this[string member]
    {
        get => Get(member);
        set => Set(member, value);
    }

    public object? Get(string member)
    {
        var type = _instance.GetType();
        
        // Try property first
        var property = type.GetProperty(member);
        if (property != null)
        {
            return property.GetValue(_instance);
        }

        // Try field
        var field = type.GetField(member);
        if (field != null)
        {
            return field.GetValue(_instance);
        }

        throw new MissingMemberException(type.FullName, member);
    }

    public void Set(string member, object? value)
    {
        var type = _instance.GetType();
        
        // Try property first
        var property = type.GetProperty(member);
        if (property != null)
        {
            property.SetValue(_instance, value);
            return;
        }

        // Try field
        var field = type.GetField(member);
        if (field != null)
        {
            field.SetValue(_instance, value);
            return;
        }

        throw new MissingMemberException(type.FullName, member);
    }

    public object? Invoke(string method, params object?[]? args)
    {
        return ClrBridge.InvokeMethod(_instance, method, args);
    }

    public override string ToString() => _instance.ToString() ?? "";
    public override int GetHashCode() => _instance.GetHashCode();
    public override bool Equals(object? obj) => obj is ClrObject other && _instance.Equals(other._instance);
}
