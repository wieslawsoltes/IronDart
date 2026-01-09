// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace IronDart.Backend;

/// <summary>
/// Provides runtime support for dynamic operations in Dart.
/// These methods are called from generated IL for dynamic-typed expressions.
/// Uses call site caching for improved performance.
/// </summary>
public static class DynamicOperations
{
    #region Call Site Caches

    // Cache for member getters: (Type, MemberName) -> MemberInfo
    private static readonly ConcurrentDictionary<(Type, string), MemberAccessor> s_getterCache = new();
    
    // Cache for member setters: (Type, MemberName) -> MemberInfo
    private static readonly ConcurrentDictionary<(Type, string), MemberAccessor> s_setterCache = new();
    
    // Cache for method invocations: (Type, MethodName, ArgCount) -> MethodInfo[]
    private static readonly ConcurrentDictionary<(Type, string, int), MethodInfo[]> s_methodCache = new();
    
    // Cache for constructors: (Type, ArgCount) -> ConstructorInfo[]
    private static readonly ConcurrentDictionary<(Type, int), ConstructorInfo[]> s_ctorCache = new();

    /// <summary>
    /// Clears all caches. Useful for testing or when types are dynamically reloaded.
    /// </summary>
    public static void ClearCaches()
    {
        s_getterCache.Clear();
        s_setterCache.Clear();
        s_methodCache.Clear();
        s_ctorCache.Clear();
    }

    #endregion

    #region Member Accessor Helper

    private readonly struct MemberAccessor
    {
        public readonly MemberInfo? Member;
        public readonly MemberKind Kind;

        public MemberAccessor(PropertyInfo property)
        {
            Member = property;
            Kind = MemberKind.Property;
        }

        public MemberAccessor(FieldInfo field)
        {
            Member = field;
            Kind = MemberKind.Field;
        }

        public MemberAccessor(MethodInfo method, bool isGetter)
        {
            Member = method;
            Kind = isGetter ? MemberKind.GetterMethod : MemberKind.SetterMethod;
        }

        public static MemberAccessor NotFound => default;
        public bool IsValid => Member != null;
    }

    private enum MemberKind
    {
        None,
        Property,
        Field,
        GetterMethod,
        SetterMethod
    }

    #endregion

    /// <summary>
    /// Gets a member (property or field) from an object dynamically.
    /// Uses cached member lookups for improved performance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static object? GetMember(object? target, string memberName)
    {
        if (target == null)
        {
            throw new NullReferenceException($"Cannot read property '{memberName}' on null.");
        }

        var type = target.GetType();
        var cacheKey = (type, memberName);
        
        var accessor = s_getterCache.GetOrAdd(cacheKey, key => FindGetter(key.Item1, key.Item2));
        
        if (!accessor.IsValid)
        {
            throw new MissingMemberException(type.Name, memberName);
        }

        return accessor.Kind switch
        {
            MemberKind.Property => ((PropertyInfo)accessor.Member!).GetValue(target),
            MemberKind.Field => ((FieldInfo)accessor.Member!).GetValue(target),
            MemberKind.GetterMethod => ((MethodInfo)accessor.Member!).Invoke(target, null),
            _ => throw new MissingMemberException(type.Name, memberName)
        };
    }

    private static MemberAccessor FindGetter(Type type, string memberName)
    {
        // Try property first
        var property = type.GetProperty(memberName, 
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (property != null && property.CanRead)
        {
            return new MemberAccessor(property);
        }

        // Try field
        var field = type.GetField(memberName, 
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (field != null)
        {
            return new MemberAccessor(field);
        }

        // Try getter method (Dart convention: get_PropertyName)
        var getter = type.GetMethod($"get_{memberName}", 
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (getter != null && getter.GetParameters().Length == 0)
        {
            return new MemberAccessor(getter, isGetter: true);
        }

        return MemberAccessor.NotFound;
    }

    /// <summary>
    /// Sets a member (property or field) on an object dynamically.
    /// Uses cached member lookups for improved performance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static object? SetMember(object? target, string memberName, object? value)
    {
        if (target == null)
        {
            throw new NullReferenceException($"Cannot set property '{memberName}' on null.");
        }

        var type = target.GetType();
        var cacheKey = (type, memberName);
        
        var accessor = s_setterCache.GetOrAdd(cacheKey, key => FindSetter(key.Item1, key.Item2));
        
        if (!accessor.IsValid)
        {
            throw new MissingMemberException(type.Name, memberName);
        }

        switch (accessor.Kind)
        {
            case MemberKind.Property:
                var prop = (PropertyInfo)accessor.Member!;
                var propValue = ConvertValue(value, prop.PropertyType);
                prop.SetValue(target, propValue);
                break;
                
            case MemberKind.Field:
                var field = (FieldInfo)accessor.Member!;
                var fieldValue = ConvertValue(value, field.FieldType);
                field.SetValue(target, fieldValue);
                break;
                
            case MemberKind.SetterMethod:
                var method = (MethodInfo)accessor.Member!;
                var methodValue = ConvertValue(value, method.GetParameters()[0].ParameterType);
                method.Invoke(target, new[] { methodValue });
                break;
                
            default:
                throw new MissingMemberException(type.Name, memberName);
        }

        return value;
    }

    private static MemberAccessor FindSetter(Type type, string memberName)
    {
        // Try property first
        var property = type.GetProperty(memberName, 
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (property != null && property.CanWrite)
        {
            return new MemberAccessor(property);
        }

        // Try field
        var field = type.GetField(memberName, 
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (field != null && !field.IsInitOnly)
        {
            return new MemberAccessor(field);
        }

        // Try setter method (Dart convention: set_PropertyName)
        var setter = type.GetMethod($"set_{memberName}", 
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (setter != null && setter.GetParameters().Length == 1)
        {
            return new MemberAccessor(setter, isGetter: false);
        }

        return MemberAccessor.NotFound;
    }

    /// <summary>
    /// Invokes a member method on an object dynamically.
    /// Uses cached method lookups for improved performance.
    /// </summary>
    public static object? InvokeMember(object? target, string memberName, object?[] args)
    {
        if (target == null)
        {
            throw new NullReferenceException($"Cannot call method '{memberName}' on null.");
        }

        var type = target.GetType();
        var cacheKey = (type, memberName, args.Length);
        
        var methods = s_methodCache.GetOrAdd(cacheKey, key => 
            key.Item1.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
                .Where(m => m.Name.Equals(key.Item2, StringComparison.OrdinalIgnoreCase))
                .Where(m => m.GetParameters().Length >= key.Item3 - 
                    m.GetParameters().Count(p => p.HasDefaultValue) &&
                    m.GetParameters().Length <= key.Item3 + 
                    m.GetParameters().Count(p => p.HasDefaultValue))
                .ToArray());

        // Find the best matching method
        foreach (var method in methods)
        {
            var parameters = method.GetParameters();
            if (TryBindParameters(parameters, args, out var convertedArgs))
            {
                return method.Invoke(target, convertedArgs);
            }
        }

        throw new MissingMethodException(type.Name, memberName);
    }

    /// <summary>
    /// Invokes a static method dynamically.
    /// Uses cached method lookups for improved performance.
    /// </summary>
    public static object? InvokeStatic(Type type, string memberName, object?[] args)
    {
        var cacheKey = (type, memberName, args.Length);
        
        var methods = s_methodCache.GetOrAdd(cacheKey, key => 
            key.Item1.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase)
                .Where(m => m.Name.Equals(key.Item2, StringComparison.OrdinalIgnoreCase))
                .ToArray());

        foreach (var method in methods)
        {
            var parameters = method.GetParameters();
            if (TryBindParameters(parameters, args, out var convertedArgs))
            {
                return method.Invoke(null, convertedArgs);
            }
        }

        throw new MissingMethodException(type.Name, memberName);
    }

    /// <summary>
    /// Creates an instance of a type dynamically.
    /// Uses cached constructor lookups for improved performance.
    /// </summary>
    public static object? CreateInstance(Type type, object?[] args)
    {
        var cacheKey = (type, args.Length);
        
        var constructors = s_ctorCache.GetOrAdd(cacheKey, key =>
            key.Item1.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .Where(c => 
                {
                    var p = c.GetParameters();
                    var required = p.Count(x => !x.HasDefaultValue);
                    return key.Item2 >= required && key.Item2 <= p.Length;
                })
                .ToArray());

        foreach (var ctor in constructors)
        {
            var parameters = ctor.GetParameters();
            if (TryBindParameters(parameters, args, out var convertedArgs))
            {
                return ctor.Invoke(convertedArgs);
            }
        }

        // Try parameterless constructor
        if (args.Length == 0)
        {
            return Activator.CreateInstance(type);
        }

        throw new MissingMethodException(type.Name, ".ctor");
    }

    /// <summary>
    /// Performs binary operation with dynamic types.
    /// </summary>
    public static object? BinaryOperation(object? left, object? right, string operatorName)
    {
        if (left == null || right == null)
        {
            // Handle null cases
            return operatorName switch
            {
                "==" => Equals(left, right),
                "!=" => !Equals(left, right),
                _ => throw new NullReferenceException($"Cannot perform '{operatorName}' on null.")
            };
        }

        var leftType = left.GetType();
        var rightType = right.GetType();

        // Try operator method on left type
        var opMethod = leftType.GetMethod($"op_{GetOperatorMethodName(operatorName)}", 
            BindingFlags.Public | BindingFlags.Static);
        if (opMethod != null)
        {
            var parameters = opMethod.GetParameters();
            if (parameters.Length == 2)
            {
                var convertedLeft = ConvertValue(left, parameters[0].ParameterType);
                var convertedRight = ConvertValue(right, parameters[1].ParameterType);
                return opMethod.Invoke(null, new[] { convertedLeft, convertedRight });
            }
        }

        // Fall back to primitive operations
        return PerformPrimitiveOperation(left, right, operatorName);
    }

    /// <summary>
    /// Performs unary operation with dynamic types.
    /// </summary>
    public static object? UnaryOperation(object? operand, string operatorName)
    {
        if (operand == null)
        {
            throw new NullReferenceException($"Cannot perform '{operatorName}' on null.");
        }

        var type = operand.GetType();

        // Try operator method
        var opMethod = type.GetMethod($"op_{GetUnaryOperatorMethodName(operatorName)}", 
            BindingFlags.Public | BindingFlags.Static);
        if (opMethod != null)
        {
            return opMethod.Invoke(null, new[] { operand });
        }

        // Fall back to primitive operations
        return PerformUnaryPrimitiveOperation(operand, operatorName);
    }

    #region Helper Methods

    private static bool TryBindParameters(ParameterInfo[] parameters, object?[] args, out object?[] convertedArgs)
    {
        convertedArgs = new object?[parameters.Length];
        
        // Check required parameter count
        var requiredCount = parameters.Count(p => !p.HasDefaultValue);
        if (args.Length < requiredCount || args.Length > parameters.Length)
        {
            return false;
        }

        for (int i = 0; i < parameters.Length; i++)
        {
            if (i < args.Length)
            {
                try
                {
                    convertedArgs[i] = ConvertValue(args[i], parameters[i].ParameterType);
                }
                catch
                {
                    return false;
                }
            }
            else if (parameters[i].HasDefaultValue)
            {
                convertedArgs[i] = parameters[i].DefaultValue;
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    private static object? ConvertValue(object? value, Type targetType)
    {
        if (value == null)
        {
            return targetType.IsValueType 
                ? Activator.CreateInstance(targetType) 
                : null;
        }

        var valueType = value.GetType();
        
        if (targetType.IsAssignableFrom(valueType))
        {
            return value;
        }

        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(targetType);
        if (underlyingType != null)
        {
            return ConvertValue(value, underlyingType);
        }

        // Handle numeric conversions
        if (IsNumericType(valueType) && IsNumericType(targetType))
        {
            return Convert.ChangeType(value, targetType);
        }

        // String conversion
        if (targetType == typeof(string))
        {
            return value.ToString();
        }

        // Try implicit/explicit conversion operators
        var conversion = valueType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m => (m.Name == "op_Implicit" || m.Name == "op_Explicit") &&
                                 m.ReturnType == targetType);
        if (conversion != null)
        {
            return conversion.Invoke(null, new[] { value });
        }

        return Convert.ChangeType(value, targetType);
    }

    private static bool IsNumericType(Type type)
    {
        return type == typeof(byte) || type == typeof(sbyte) ||
               type == typeof(short) || type == typeof(ushort) ||
               type == typeof(int) || type == typeof(uint) ||
               type == typeof(long) || type == typeof(ulong) ||
               type == typeof(float) || type == typeof(double) ||
               type == typeof(decimal);
    }

    private static string GetOperatorMethodName(string operatorName)
    {
        return operatorName switch
        {
            "+" => "Addition",
            "-" => "Subtraction",
            "*" => "Multiply",
            "/" => "Division",
            "%" => "Modulus",
            "==" => "Equality",
            "!=" => "Inequality",
            "<" => "LessThan",
            ">" => "GreaterThan",
            "<=" => "LessThanOrEqual",
            ">=" => "GreaterThanOrEqual",
            "&" => "BitwiseAnd",
            "|" => "BitwiseOr",
            "^" => "ExclusiveOr",
            "<<" => "LeftShift",
            ">>" => "RightShift",
            ">>>" => "UnsignedRightShift",
            _ => operatorName
        };
    }

    private static string GetUnaryOperatorMethodName(string operatorName)
    {
        return operatorName switch
        {
            "-" => "UnaryNegation",
            "~" => "OnesComplement",
            "!" => "LogicalNot",
            _ => operatorName
        };
    }

    private static object? PerformPrimitiveOperation(object left, object right, string operatorName)
    {
        // Convert to common numeric type for arithmetic
        if (left is long l1 && right is long l2)
        {
            return operatorName switch
            {
                "+" => l1 + l2,
                "-" => l1 - l2,
                "*" => l1 * l2,
                "/" => l1 / l2,
                "~/" => l1 / l2,
                "%" => l1 % l2,
                "<" => l1 < l2,
                ">" => l1 > l2,
                "<=" => l1 <= l2,
                ">=" => l1 >= l2,
                "==" => l1 == l2,
                "!=" => l1 != l2,
                "&" => l1 & l2,
                "|" => l1 | l2,
                "^" => l1 ^ l2,
                "<<" => l1 << (int)l2,
                ">>" => l1 >> (int)l2,
                ">>>" => (long)((ulong)l1 >> (int)l2),
                _ => throw new InvalidOperationException($"Unknown operator: {operatorName}")
            };
        }

        if (left is double or long && right is double or long)
        {
            var d1 = Convert.ToDouble(left);
            var d2 = Convert.ToDouble(right);
            return operatorName switch
            {
                "+" => d1 + d2,
                "-" => d1 - d2,
                "*" => d1 * d2,
                "/" => d1 / d2,
                "~/" => (long)(d1 / d2),
                "%" => d1 % d2,
                "<" => d1 < d2,
                ">" => d1 > d2,
                "<=" => d1 <= d2,
                ">=" => d1 >= d2,
                "==" => d1 == d2,
                "!=" => d1 != d2,
                _ => throw new InvalidOperationException($"Unknown operator: {operatorName}")
            };
        }

        // String concatenation
        if (operatorName == "+" && (left is string || right is string))
        {
            return left.ToString() + right.ToString();
        }

        // Boolean operations
        if (left is bool b1 && right is bool b2)
        {
            return operatorName switch
            {
                "==" => b1 == b2,
                "!=" => b1 != b2,
                "&" => b1 & b2,
                "|" => b1 | b2,
                "^" => b1 ^ b2,
                _ => throw new InvalidOperationException($"Unknown boolean operator: {operatorName}")
            };
        }

        // Fallback to object equality
        if (operatorName == "==")
            return Equals(left, right);
        if (operatorName == "!=")
            return !Equals(left, right);

        throw new InvalidOperationException(
            $"Cannot perform '{operatorName}' on types {left.GetType().Name} and {right.GetType().Name}");
    }

    private static object? PerformUnaryPrimitiveOperation(object operand, string operatorName)
    {
        if (operand is long l)
        {
            return operatorName switch
            {
                "-" => -l,
                "~" => ~l,
                _ => throw new InvalidOperationException($"Unknown unary operator: {operatorName}")
            };
        }

        if (operand is double d)
        {
            return operatorName switch
            {
                "-" => -d,
                _ => throw new InvalidOperationException($"Unknown unary operator: {operatorName}")
            };
        }

        if (operand is bool b)
        {
            return operatorName switch
            {
                "!" => !b,
                _ => throw new InvalidOperationException($"Unknown unary operator: {operatorName}")
            };
        }

        throw new InvalidOperationException(
            $"Cannot perform '{operatorName}' on type {operand.GetType().Name}");
    }

    #endregion
}
