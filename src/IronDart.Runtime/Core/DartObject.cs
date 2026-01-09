// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Runtime;

/// <summary>
/// Base class for all Dart objects in the runtime.
/// Provides the foundation for Dart's object model on .NET.
/// </summary>
public class DartObject
{
    /// <summary>
    /// The Dart runtime type of this object.
    /// </summary>
    public virtual Type RuntimeType => GetType();

    /// <summary>
    /// Implements Dart's == operator.
    /// By default uses reference equality.
    /// </summary>
    public virtual bool DartEquals(object? other)
    {
        return ReferenceEquals(this, other);
    }

    /// <summary>
    /// Gets the hash code for this object.
    /// </summary>
    public override int GetHashCode()
    {
        return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    /// <summary>
    /// Returns a string representation of this object.
    /// </summary>
    public override string ToString()
    {
        return $"Instance of '{RuntimeType.Name}'";
    }

    /// <summary>
    /// Implements the == operator for Dart semantics.
    /// </summary>
    public static bool operator ==(DartObject? left, DartObject? right)
    {
        if (ReferenceEquals(left, null))
            return ReferenceEquals(right, null);
        return left.DartEquals(right);
    }

    /// <summary>
    /// Implements the != operator for Dart semantics.
    /// </summary>
    public static bool operator !=(DartObject? left, DartObject? right)
    {
        return !(left == right);
    }

    /// <summary>
    /// Override Equals for .NET compatibility.
    /// </summary>
    public override bool Equals(object? obj)
    {
        return DartEquals(obj);
    }

    /// <summary>
    /// Called when a method is not found (noSuchMethod).
    /// </summary>
    public virtual object? NoSuchMethod(Invocation invocation)
    {
        throw new NoSuchMethodException(
            $"Class '{RuntimeType.Name}' has no instance method '{invocation.MemberName}'");
    }
}

/// <summary>
/// Represents a method/getter/setter invocation for noSuchMethod.
/// </summary>
public class Invocation
{
    public string MemberName { get; }
    public InvocationKind Kind { get; }
    public IReadOnlyList<object?> PositionalArguments { get; }
    public IReadOnlyDictionary<string, object?> NamedArguments { get; }
    public IReadOnlyList<Type> TypeArguments { get; }

    public Invocation(
        string memberName,
        InvocationKind kind,
        IReadOnlyList<object?>? positionalArguments = null,
        IReadOnlyDictionary<string, object?>? namedArguments = null,
        IReadOnlyList<Type>? typeArguments = null)
    {
        MemberName = memberName;
        Kind = kind;
        PositionalArguments = positionalArguments ?? Array.Empty<object?>();
        NamedArguments = namedArguments ?? new Dictionary<string, object?>();
        TypeArguments = typeArguments ?? Array.Empty<Type>();
    }

    public bool IsMethod => Kind == InvocationKind.Method;
    public bool IsGetter => Kind == InvocationKind.Getter;
    public bool IsSetter => Kind == InvocationKind.Setter;
}

/// <summary>
/// Kind of invocation.
/// </summary>
public enum InvocationKind
{
    Method,
    Getter,
    Setter,
}

/// <summary>
/// Exception thrown when a method is not found.
/// </summary>
public class NoSuchMethodException : Exception
{
    public NoSuchMethodException(string message) : base(message) { }
}
