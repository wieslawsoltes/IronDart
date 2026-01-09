// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Base class for all Dart types in the Kernel AST.
/// </summary>
public abstract class DartType : Node
{
    /// <summary>
    /// Gets the dynamic type singleton.
    /// </summary>
    public static DartType Dynamic { get; } = new DynamicType();

    /// <summary>
    /// Gets the void type singleton.
    /// </summary>
    public static DartType Void { get; } = new VoidType();

    /// <summary>
    /// Gets the Never type singleton.
    /// </summary>
    public static DartType Never { get; } = new NeverType();

    /// <summary>
    /// Gets the Null type singleton.
    /// </summary>
    public static DartType Null { get; } = new NullType();

    /// <summary>
    /// Gets the nullability of this type.
    /// </summary>
    public virtual Nullability Nullability => Nullability.Legacy;

    /// <summary>
    /// Creates a nullable version of this type.
    /// </summary>
    public abstract DartType WithNullability(Nullability nullability);
}

/// <summary>
/// Represents nullability of a type.
/// </summary>
public enum Nullability
{
    /// <summary>Non-nullable type (T).</summary>
    NonNullable,
    /// <summary>Nullable type (T?).</summary>
    Nullable,
    /// <summary>Legacy type (before null safety).</summary>
    Legacy,
    /// <summary>Undetermined nullability.</summary>
    Undetermined,
}

/// <summary>
/// The dynamic type.
/// </summary>
public sealed class DynamicType : DartType
{
    internal DynamicType() { }

    public override Nullability Nullability => Nullability.Nullable;
    public override DartType WithNullability(Nullability nullability) => this;
    public override void Accept(TreeVisitor visitor) => visitor.VisitDynamicType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitDynamicType(this);
    public override string ToString() => "dynamic";
}

/// <summary>
/// The void type.
/// </summary>
public sealed class VoidType : DartType
{
    internal VoidType() { }

    public override Nullability Nullability => Nullability.Nullable;
    public override DartType WithNullability(Nullability nullability) => this;
    public override void Accept(TreeVisitor visitor) => visitor.VisitVoidType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitVoidType(this);
    public override string ToString() => "void";
}

/// <summary>
/// The Never type (bottom type).
/// </summary>
public sealed class NeverType : DartType
{
    internal NeverType() { }

    public override Nullability Nullability => Nullability.NonNullable;
    public override DartType WithNullability(Nullability nullability) => this;
    public override void Accept(TreeVisitor visitor) => visitor.VisitNeverType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitNeverType(this);
    public override string ToString() => "Never";
}

/// <summary>
/// The Null type.
/// </summary>
public sealed class NullType : DartType
{
    internal NullType() { }

    public override Nullability Nullability => Nullability.Nullable;
    public override DartType WithNullability(Nullability nullability) => this;
    public override void Accept(TreeVisitor visitor) => visitor.VisitNullType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitNullType(this);
    public override string ToString() => "Null";
}

/// <summary>
/// An interface type (class, enum, mixin).
/// </summary>
public sealed class InterfaceType : DartType
{
    /// <summary>
    /// Gets the referenced class.
    /// </summary>
    public Class Class { get; }

    /// <summary>
    /// Gets the type arguments.
    /// </summary>
    public List<DartType> TypeArguments { get; } = new();

    private readonly Nullability _nullability;
    public override Nullability Nullability => _nullability;

    public InterfaceType(Class classRef, Nullability nullability = Nullability.Legacy)
    {
        Class = classRef;
        _nullability = nullability;
    }

    public InterfaceType(Class classRef, IEnumerable<DartType> typeArguments, Nullability nullability = Nullability.Legacy)
        : this(classRef, nullability)
    {
        TypeArguments.AddRange(typeArguments);
    }

    public override DartType WithNullability(Nullability nullability)
        => new InterfaceType(Class, TypeArguments, nullability);

    public override void Accept(TreeVisitor visitor) => visitor.VisitInterfaceType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInterfaceType(this);

    public override string ToString()
    {
        var args = TypeArguments.Count > 0 ? $"<{string.Join(", ", TypeArguments)}>" : "";
        var suffix = _nullability == Nullability.Nullable ? "?" : "";
        return $"{Class.Name}{args}{suffix}";
    }
}

/// <summary>
/// A function type.
/// </summary>
public sealed class FunctionType : DartType
{
    /// <summary>
    /// Gets the type parameters.
    /// </summary>
    public List<TypeParameter> TypeParameters { get; } = new();

    /// <summary>
    /// Gets the required positional parameter count.
    /// </summary>
    public int RequiredParameterCount { get; internal set; }

    /// <summary>
    /// Gets the positional parameter types.
    /// </summary>
    public List<DartType> PositionalParameters { get; } = new();

    /// <summary>
    /// Gets the named parameters.
    /// </summary>
    public List<NamedType> NamedParameters { get; } = new();

    /// <summary>
    /// Gets the return type.
    /// </summary>
    public DartType ReturnType { get; internal set; } = DartType.Dynamic;

    private readonly Nullability _nullability;
    public override Nullability Nullability => _nullability;

    public FunctionType(Nullability nullability = Nullability.Legacy)
    {
        _nullability = nullability;
    }

    public override DartType WithNullability(Nullability nullability)
    {
        var fn = new FunctionType(nullability)
        {
            RequiredParameterCount = RequiredParameterCount,
            ReturnType = ReturnType,
        };
        fn.TypeParameters.AddRange(TypeParameters);
        fn.PositionalParameters.AddRange(PositionalParameters);
        fn.NamedParameters.AddRange(NamedParameters);
        return fn;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitFunctionType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFunctionType(this);

    public override string ToString()
    {
        var typeParams = TypeParameters.Count > 0 
            ? $"<{string.Join(", ", TypeParameters.Select(t => t.Name))}>" 
            : "";
        var positional = string.Join(", ", PositionalParameters);
        var named = NamedParameters.Count > 0 
            ? $", {{{string.Join(", ", NamedParameters)}}}" 
            : "";
        var suffix = _nullability == Nullability.Nullable ? "?" : "";
        return $"{ReturnType} Function{typeParams}({positional}{named}){suffix}";
    }
}

/// <summary>
/// Named type in a function type.
/// </summary>
public sealed class NamedType
{
    public string Name { get; }
    public DartType Type { get; }
    public bool IsRequired { get; }

    public NamedType(string name, DartType type, bool isRequired = false)
    {
        Name = name;
        Type = type;
        IsRequired = isRequired;
    }

    public override string ToString()
    {
        var required = IsRequired ? "required " : "";
        return $"{required}{Type} {Name}";
    }
}

/// <summary>
/// A type parameter type.
/// </summary>
public sealed class TypeParameterType : DartType
{
    /// <summary>
    /// Gets the type parameter reference.
    /// </summary>
    public TypeParameter Parameter { get; }

    private readonly Nullability _nullability;
    public override Nullability Nullability => _nullability;

    public TypeParameterType(TypeParameter parameter, Nullability nullability = Nullability.Legacy)
    {
        Parameter = parameter;
        _nullability = nullability;
    }

    public override DartType WithNullability(Nullability nullability)
        => new TypeParameterType(Parameter, nullability);

    public override void Accept(TreeVisitor visitor) => visitor.VisitTypeParameterType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTypeParameterType(this);

    public override string ToString()
    {
        var suffix = _nullability == Nullability.Nullable ? "?" : "";
        return $"{Parameter.Name}{suffix}";
    }
}

/// <summary>
/// A typedef type (type alias).
/// </summary>
public sealed class TypedefType : DartType
{
    /// <summary>
    /// Gets the typedef reference.
    /// </summary>
    public Typedef Typedef { get; }

    /// <summary>
    /// Gets the type arguments.
    /// </summary>
    public List<DartType> TypeArguments { get; } = new();

    private readonly Nullability _nullability;
    public override Nullability Nullability => _nullability;

    public TypedefType(Typedef typedef, Nullability nullability = Nullability.Legacy)
    {
        Typedef = typedef;
        _nullability = nullability;
    }

    public override DartType WithNullability(Nullability nullability)
    {
        var t = new TypedefType(Typedef, nullability);
        t.TypeArguments.AddRange(TypeArguments);
        return t;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitTypedefType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTypedefType(this);

    public override string ToString()
    {
        var args = TypeArguments.Count > 0 ? $"<{string.Join(", ", TypeArguments)}>" : "";
        var suffix = _nullability == Nullability.Nullable ? "?" : "";
        return $"{Typedef.Name}{args}{suffix}";
    }
}

/// <summary>
/// A record type.
/// </summary>
public sealed class RecordType : DartType
{
    /// <summary>
    /// Gets the positional field types.
    /// </summary>
    public List<DartType> Positional { get; } = new();

    /// <summary>
    /// Gets the named field types.
    /// </summary>
    public List<NamedType> Named { get; } = new();

    private readonly Nullability _nullability;
    public override Nullability Nullability => _nullability;

    public RecordType(Nullability nullability = Nullability.Legacy)
    {
        _nullability = nullability;
    }

    public override DartType WithNullability(Nullability nullability)
    {
        var r = new RecordType(nullability);
        r.Positional.AddRange(Positional);
        r.Named.AddRange(Named);
        return r;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitRecordType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitRecordType(this);

    public override string ToString()
    {
        var positional = string.Join(", ", Positional);
        var named = Named.Count > 0 ? $", {{{string.Join(", ", Named)}}}" : "";
        var suffix = _nullability == Nullability.Nullable ? "?" : "";
        return $"({positional}{named}){suffix}";
    }
}

/// <summary>
/// A FutureOr type.
/// </summary>
public sealed class FutureOrType : DartType
{
    /// <summary>
    /// Gets the type argument.
    /// </summary>
    public DartType TypeArgument { get; }

    private readonly Nullability _nullability;
    public override Nullability Nullability => _nullability;

    public FutureOrType(DartType typeArgument, Nullability nullability = Nullability.Legacy)
    {
        TypeArgument = typeArgument;
        _nullability = nullability;
    }

    public override DartType WithNullability(Nullability nullability)
        => new FutureOrType(TypeArgument, nullability);

    public override void Accept(TreeVisitor visitor) => visitor.VisitFutureOrType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFutureOrType(this);

    public override string ToString()
    {
        var suffix = _nullability == Nullability.Nullable ? "?" : "";
        return $"FutureOr<{TypeArgument}>{suffix}";
    }
}

/// <summary>
/// An extension type.
/// </summary>
public sealed class ExtensionType : DartType
{
    /// <summary>
    /// Gets the extension reference.
    /// </summary>
    public Extension Extension { get; }

    /// <summary>
    /// Gets the type arguments.
    /// </summary>
    public List<DartType> TypeArguments { get; } = new();

    private readonly Nullability _nullability;
    public override Nullability Nullability => _nullability;

    public ExtensionType(Extension extension, Nullability nullability = Nullability.Legacy)
    {
        Extension = extension;
        _nullability = nullability;
    }

    public override DartType WithNullability(Nullability nullability)
    {
        var e = new ExtensionType(Extension, nullability);
        e.TypeArguments.AddRange(TypeArguments);
        return e;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitExtensionType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitExtensionType(this);

    public override string ToString()
    {
        var args = TypeArguments.Count > 0 ? $"<{string.Join(", ", TypeArguments)}>" : "";
        var suffix = _nullability == Nullability.Nullable ? "?" : "";
        return $"{Extension.Name}{args}{suffix}";
    }
}

/// <summary>
/// Invalid type marker.
/// </summary>
public sealed class InvalidType : DartType
{
    public static InvalidType Instance { get; } = new();

    private InvalidType() { }

    public override DartType WithNullability(Nullability nullability) => this;
    public override void Accept(TreeVisitor visitor) => visitor.VisitInvalidType(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInvalidType(this);
    public override string ToString() => "<invalid>";
}
