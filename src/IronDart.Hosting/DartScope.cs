using System.Dynamic;
using System.Reflection;

namespace IronDart.Hosting;

/// <summary>
/// Represents a scope for sharing variables between .NET and Dart code.
/// Similar to IronPython's ScriptScope.
/// </summary>
public class DartScope : DynamicObject
{
    private readonly DartEngine _engine;
    private readonly Dictionary<string, object?> _variables = new();
    private Assembly? _currentAssembly;

    internal DartScope(DartEngine engine)
    {
        _engine = engine;
    }

    /// <summary>
    /// Sets a variable in this scope.
    /// </summary>
    public void SetVariable(string name, object? value)
    {
        _variables[name] = value;
    }

    /// <summary>
    /// Gets a variable from this scope.
    /// </summary>
    public object? GetVariable(string name)
    {
        return _variables.TryGetValue(name, out var value) ? value : null;
    }

    /// <summary>
    /// Gets a variable with type conversion.
    /// </summary>
    public T? GetVariable<T>(string name)
    {
        var value = GetVariable(name);
        if (value == null) return default;
        return (T)Convert.ChangeType(value, typeof(T));
    }

    /// <summary>
    /// Checks if a variable exists in this scope.
    /// </summary>
    public bool ContainsVariable(string name)
    {
        return _variables.ContainsKey(name);
    }

    /// <summary>
    /// Removes a variable from this scope.
    /// </summary>
    public bool RemoveVariable(string name)
    {
        return _variables.Remove(name);
    }

    /// <summary>
    /// Gets all variable names in this scope.
    /// </summary>
    public IEnumerable<string> GetVariableNames()
    {
        return _variables.Keys;
    }

    /// <summary>
    /// Executes Dart code in this scope.
    /// </summary>
    public object? Execute(string dartSource)
    {
        _currentAssembly = _engine.CompileSource(dartSource);
        return _engine.ExecuteMain(_currentAssembly);
    }

    /// <summary>
    /// Gets a type from the current scope's assembly.
    /// </summary>
    public Type? GetType(string typeName)
    {
        return _currentAssembly?.GetType(typeName);
    }

    /// <summary>
    /// Creates an instance of a Dart class in this scope.
    /// </summary>
    public object? CreateInstance(string className, params object?[] args)
    {
        if (_currentAssembly == null)
        {
            throw new InvalidOperationException("No code has been executed in this scope yet.");
        }
        return _engine.CreateInstance(_currentAssembly, className, args);
    }

    /// <summary>
    /// Invokes a function in this scope.
    /// </summary>
    public object? InvokeFunction(string functionName, params object?[] args)
    {
        if (_currentAssembly == null)
        {
            throw new InvalidOperationException("No code has been executed in this scope yet.");
        }
        return _engine.InvokeFunction(_currentAssembly, functionName, args);
    }

    // DynamicObject overrides for dynamic variable access
    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        if (_variables.TryGetValue(binder.Name, out result))
        {
            return true;
        }

        // Try to get a type with this name
        if (_currentAssembly != null)
        {
            var type = _currentAssembly.GetType(binder.Name);
            if (type != null)
            {
                result = new DartTypeProxy(type);
                return true;
            }
        }

        result = null;
        return false;
    }

    public override bool TrySetMember(SetMemberBinder binder, object? value)
    {
        _variables[binder.Name] = value;
        return true;
    }

    public override bool TryInvokeMember(InvokeMemberBinder binder, object?[]? args, out object? result)
    {
        if (_currentAssembly != null)
        {
            foreach (var type in _currentAssembly.GetTypes())
            {
                var method = type.GetMethod(binder.Name, BindingFlags.Public | BindingFlags.Static);
                if (method != null)
                {
                    result = method.Invoke(null, args);
                    return true;
                }
            }
        }

        result = null;
        return false;
    }
}

/// <summary>
/// Proxy for accessing Dart types dynamically.
/// </summary>
public class DartTypeProxy : DynamicObject
{
    private readonly Type _type;

    internal DartTypeProxy(Type type)
    {
        _type = type;
    }

    /// <summary>
    /// Gets the underlying .NET type.
    /// </summary>
    public Type UnderlyingType => _type;

    /// <summary>
    /// Creates an instance of this type.
    /// </summary>
    public object? CreateInstance(params object?[] args)
    {
        return Activator.CreateInstance(_type, args);
    }

    public override bool TryInvokeMember(InvokeMemberBinder binder, object?[]? args, out object? result)
    {
        // Try static method
        var method = _type.GetMethod(binder.Name, BindingFlags.Public | BindingFlags.Static);
        if (method != null)
        {
            result = method.Invoke(null, args);
            return true;
        }

        result = null;
        return false;
    }

    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        // Try static property
        var prop = _type.GetProperty(binder.Name, BindingFlags.Public | BindingFlags.Static);
        if (prop != null)
        {
            result = prop.GetValue(null);
            return true;
        }

        // Try static field
        var field = _type.GetField(binder.Name, BindingFlags.Public | BindingFlags.Static);
        if (field != null)
        {
            result = field.GetValue(null);
            return true;
        }

        result = null;
        return false;
    }

    public override bool TryInvoke(InvokeBinder binder, object?[]? args, out object? result)
    {
        // Calling the type proxy like a function creates an instance
        result = Activator.CreateInstance(_type, args);
        return true;
    }
}

/// <summary>
/// Proxy for wrapping Dart objects for dynamic access.
/// </summary>
public class DartObjectProxy : DynamicObject
{
    private readonly object _instance;
    private readonly Type _type;

    public DartObjectProxy(object instance)
    {
        _instance = instance;
        _type = instance.GetType();
    }

    /// <summary>
    /// Gets the underlying object.
    /// </summary>
    public object UnderlyingObject => _instance;

    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        var prop = _type.GetProperty(binder.Name, BindingFlags.Public | BindingFlags.Instance);
        if (prop != null)
        {
            result = prop.GetValue(_instance);
            return true;
        }

        var field = _type.GetField(binder.Name, BindingFlags.Public | BindingFlags.Instance);
        if (field != null)
        {
            result = field.GetValue(_instance);
            return true;
        }

        result = null;
        return false;
    }

    public override bool TrySetMember(SetMemberBinder binder, object? value)
    {
        var prop = _type.GetProperty(binder.Name, BindingFlags.Public | BindingFlags.Instance);
        if (prop != null)
        {
            prop.SetValue(_instance, value);
            return true;
        }

        var field = _type.GetField(binder.Name, BindingFlags.Public | BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(_instance, value);
            return true;
        }

        return false;
    }

    public override bool TryInvokeMember(InvokeMemberBinder binder, object?[]? args, out object? result)
    {
        var method = _type.GetMethod(binder.Name, BindingFlags.Public | BindingFlags.Instance);
        if (method != null)
        {
            result = method.Invoke(_instance, args);
            return true;
        }

        result = null;
        return false;
    }
}
