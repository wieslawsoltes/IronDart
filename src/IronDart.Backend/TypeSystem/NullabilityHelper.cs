// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System.Reflection;
using System.Reflection.Emit;
using IronDart.Kernel;

namespace IronDart.Backend.TypeSystem;

/// <summary>
/// Handles nullability mapping between Dart and .NET type systems.
/// </summary>
public static class NullabilityHelper
{
    /// <summary>
    /// Maps Dart nullability to .NET type representation.
    /// </summary>
    /// <remarks>
    /// Dart nullable types (T?) map to:
    /// - For reference types: Same type (reference types are inherently nullable in .NET)
    /// - For value types: Nullable&lt;T&gt;
    /// </remarks>
    public static Type ApplyNullability(Type netType, Nullability nullability)
    {
        if (nullability != Nullability.Nullable)
            return netType;

        // Reference types are already nullable in .NET
        if (!netType.IsValueType)
            return netType;

        // Value types need to be wrapped in Nullable<T>
        if (netType.IsValueType && !IsNullableValueType(netType))
        {
            return typeof(Nullable<>).MakeGenericType(netType);
        }

        return netType;
    }

    /// <summary>
    /// Checks if a .NET type is Nullable&lt;T&gt;.
    /// </summary>
    public static bool IsNullableValueType(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>);
    }

    /// <summary>
    /// Gets the underlying type from Nullable&lt;T&gt;.
    /// </summary>
    public static Type GetUnderlyingType(Type type)
    {
        if (IsNullableValueType(type))
            return Nullable.GetUnderlyingType(type)!;
        return type;
    }

    /// <summary>
    /// Determines if a Dart type is effectively nullable in .NET.
    /// </summary>
    public static bool IsEffectivelyNullable(DartType dartType, Type netType)
    {
        // Reference types are always nullable in .NET runtime
        if (!netType.IsValueType)
            return true;

        // Check Dart nullability
        return dartType.Nullability == Nullability.Nullable ||
               dartType.Nullability == Nullability.Legacy ||
               dartType is DynamicType ||
               dartType is NullType;
    }

    /// <summary>
    /// Emits null check IL for a nullable type.
    /// </summary>
    public static void EmitNullCheck(ILGenerator il, Type type, Label nullLabel)
    {
        if (type.IsValueType)
        {
            if (IsNullableValueType(type))
            {
                // For Nullable<T>, check HasValue
                var local = il.DeclareLocal(type);
                il.Emit(OpCodes.Stloc, local);
                il.Emit(OpCodes.Ldloca, local);
                var hasValue = type.GetProperty("HasValue")!.GetGetMethod()!;
                il.Emit(OpCodes.Call, hasValue);
                il.Emit(OpCodes.Brfalse, nullLabel);
                il.Emit(OpCodes.Ldloca, local);
                var getValue = type.GetProperty("Value")!.GetGetMethod()!;
                il.Emit(OpCodes.Call, getValue);
            }
            // Non-nullable value types can't be null
        }
        else
        {
            // Reference type null check
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Brfalse, nullLabel);
        }
    }

    /// <summary>
    /// Emits boxing IL for a nullable value type.
    /// </summary>
    public static void EmitBox(ILGenerator il, Type type)
    {
        if (type.IsValueType)
        {
            il.Emit(OpCodes.Box, type);
        }
    }

    /// <summary>
    /// Emits unboxing IL for a nullable value type.
    /// </summary>
    public static void EmitUnbox(ILGenerator il, Type type, bool throwOnNull = true)
    {
        if (type.IsValueType)
        {
            if (throwOnNull)
            {
                il.Emit(OpCodes.Unbox_Any, type);
            }
            else
            {
                // Safe unbox for nullable
                var nullableType = typeof(Nullable<>).MakeGenericType(type);
                il.Emit(OpCodes.Unbox_Any, nullableType);
            }
        }
        else
        {
            il.Emit(OpCodes.Castclass, type);
        }
    }

    /// <summary>
    /// Emits IL to convert between nullable and non-nullable types.
    /// </summary>
    public static void EmitNullabilityConversion(ILGenerator il, Type sourceType, Type targetType)
    {
        var sourceIsNullable = !sourceType.IsValueType || IsNullableValueType(sourceType);
        var targetIsNullable = !targetType.IsValueType || IsNullableValueType(targetType);

        if (sourceIsNullable == targetIsNullable && sourceType == targetType)
            return; // No conversion needed

        // Non-nullable value type to nullable
        if (sourceType.IsValueType && !IsNullableValueType(sourceType) && IsNullableValueType(targetType))
        {
            var underlyingTarget = GetUnderlyingType(targetType);
            if (sourceType == underlyingTarget)
            {
                // Implicit conversion T -> T?
                var ctor = targetType.GetConstructor(new[] { sourceType })!;
                il.Emit(OpCodes.Newobj, ctor);
                return;
            }
        }

        // Nullable value type to non-nullable
        if (IsNullableValueType(sourceType) && targetType.IsValueType && !IsNullableValueType(targetType))
        {
            var underlyingSource = GetUnderlyingType(sourceType);
            if (underlyingSource == targetType)
            {
                // Get Value property (throws if null)
                var getValue = sourceType.GetProperty("Value")!.GetGetMethod()!;
                var local = il.DeclareLocal(sourceType);
                il.Emit(OpCodes.Stloc, local);
                il.Emit(OpCodes.Ldloca, local);
                il.Emit(OpCodes.Call, getValue);
                return;
            }
        }

        // Reference type to nullable value type
        if (!sourceType.IsValueType && IsNullableValueType(targetType))
        {
            var underlyingTarget = GetUnderlyingType(targetType);
            il.Emit(OpCodes.Unbox_Any, targetType);
            return;
        }

        // Nullable value type to reference type (box)
        if (IsNullableValueType(sourceType) && !targetType.IsValueType)
        {
            il.Emit(OpCodes.Box, sourceType);
            return;
        }

        // Value type to reference type (box)
        if (sourceType.IsValueType && !targetType.IsValueType)
        {
            il.Emit(OpCodes.Box, sourceType);
            return;
        }

        // Reference type to value type (unbox)
        if (!sourceType.IsValueType && targetType.IsValueType)
        {
            il.Emit(OpCodes.Unbox_Any, targetType);
            return;
        }
    }

    /// <summary>
    /// Gets the default value expression type for a Dart nullable type.
    /// </summary>
    public static object? GetDefaultValue(Type type)
    {
        if (!type.IsValueType)
            return null;

        if (IsNullableValueType(type))
            return null;

        return Activator.CreateInstance(type);
    }

    /// <summary>
    /// Emits IL to load the default value for a type.
    /// </summary>
    public static void EmitDefaultValue(ILGenerator il, Type type)
    {
        if (!type.IsValueType || IsNullableValueType(type))
        {
            il.Emit(OpCodes.Ldnull);
            return;
        }

        // For value types, use default(T)
        var local = il.DeclareLocal(type);
        il.Emit(OpCodes.Ldloca, local);
        il.Emit(OpCodes.Initobj, type);
        il.Emit(OpCodes.Ldloc, local);
    }

    /// <summary>
    /// Checks if two types are compatible considering nullability.
    /// </summary>
    public static bool AreNullabilityCompatible(Type sourceType, Type targetType)
    {
        var sourceIsNullable = !sourceType.IsValueType || IsNullableValueType(sourceType);
        var targetIsNullable = !targetType.IsValueType || IsNullableValueType(targetType);

        // Can always assign non-nullable to nullable
        if (!sourceIsNullable && targetIsNullable)
            return true;

        // Can assign nullable to non-nullable (may throw at runtime)
        if (sourceIsNullable && !targetIsNullable)
            return true; // Warning would be issued by compiler

        // Same nullability - check base type compatibility
        var sourceBase = sourceIsNullable && IsNullableValueType(sourceType) 
            ? GetUnderlyingType(sourceType) 
            : sourceType;
        var targetBase = targetIsNullable && IsNullableValueType(targetType) 
            ? GetUnderlyingType(targetType) 
            : targetType;

        return targetBase.IsAssignableFrom(sourceBase);
    }

    /// <summary>
    /// Maps Dart nullability annotation to NullableContextAttribute value.
    /// </summary>
    public static byte GetNullableAnnotationValue(Nullability nullability)
    {
        return nullability switch
        {
            Nullability.NonNullable => 1, // Not nullable
            Nullability.Nullable => 2,    // Nullable
            Nullability.Legacy => 0,      // Oblivious
            Nullability.Undetermined => 0,
            _ => 0
        };
    }

    /// <summary>
    /// Creates nullable context attribute data for metadata.
    /// </summary>
    public static byte[] CreateNullableContextAttribute(Nullability defaultNullability)
    {
        // Simplified: return single-byte array for context
        return new[] { GetNullableAnnotationValue(defaultNullability) };
    }
}

/// <summary>
/// Provides extension methods for nullability operations.
/// </summary>
public static class NullabilityExtensions
{
    /// <summary>
    /// Checks if the Dart type is nullable.
    /// </summary>
    public static bool IsNullable(this DartType type)
    {
        return type.Nullability == Nullability.Nullable ||
               type is NullType ||
               type is DynamicType;
    }

    /// <summary>
    /// Checks if the Dart type is non-nullable.
    /// </summary>
    public static bool IsNonNullable(this DartType type)
    {
        return type.Nullability == Nullability.NonNullable &&
               type is not NullType &&
               type is not DynamicType;
    }

    /// <summary>
    /// Gets a nullable version of the type.
    /// </summary>
    public static DartType ToNullable(this DartType type)
    {
        if (type.IsNullable())
            return type;
        return type.WithNullability(Nullability.Nullable);
    }

    /// <summary>
    /// Gets a non-nullable version of the type.
    /// </summary>
    public static DartType ToNonNullable(this DartType type)
    {
        if (type.IsNonNullable())
            return type;
        return type.WithNullability(Nullability.NonNullable);
    }
}
