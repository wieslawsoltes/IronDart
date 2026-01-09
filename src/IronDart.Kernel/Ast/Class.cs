// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Represents a Dart class.
/// </summary>
public sealed class Class : NamedNode
{
    /// <summary>
    /// Gets the containing library.
    /// </summary>
    public Library? EnclosingLibrary { get; internal set; }

    /// <summary>
    /// Gets the file URI where this class is defined.
    /// </summary>
    public Uri? FileUri { get; internal set; }

    /// <summary>
    /// Gets whether this class is abstract.
    /// </summary>
    public bool IsAbstract { get; internal set; }

    /// <summary>
    /// Gets whether this class is sealed.
    /// </summary>
    public bool IsSealed { get; internal set; }

    /// <summary>
    /// Gets whether this class is an interface class.
    /// </summary>
    public bool IsInterface { get; internal set; }

    /// <summary>
    /// Gets whether this class is a base class.
    /// </summary>
    public bool IsBase { get; internal set; }

    /// <summary>
    /// Gets whether this class is a final class.
    /// </summary>
    public bool IsFinal { get; internal set; }

    /// <summary>
    /// Gets whether this class is a mixin class.
    /// </summary>
    public bool IsMixinClass { get; internal set; }

    /// <summary>
    /// Gets whether this class is an enum.
    /// </summary>
    public bool IsEnum { get; internal set; }

    /// <summary>
    /// Gets whether this class is a mixin application.
    /// </summary>
    public bool IsMixinApplication { get; internal set; }

    /// <summary>
    /// Gets the type parameters of this class.
    /// </summary>
    public List<TypeParameter> TypeParameters { get; } = new();

    /// <summary>
    /// Gets the supertype of this class.
    /// </summary>
    public DartType? SuperType { get; internal set; }

    /// <summary>
    /// Gets the mixin type, if this is a mixin application.
    /// </summary>
    public DartType? MixedInType { get; internal set; }

    /// <summary>
    /// Gets the implemented interfaces.
    /// </summary>
    public List<DartType> ImplementedTypes { get; } = new();

    /// <summary>
    /// Gets the fields defined in this class.
    /// </summary>
    public List<Field> Fields { get; } = new();

    /// <summary>
    /// Gets the constructors defined in this class.
    /// </summary>
    public List<Constructor> Constructors { get; } = new();

    /// <summary>
    /// Gets the procedures (methods, getters, setters) defined in this class.
    /// </summary>
    public List<Procedure> Procedures { get; } = new();

    /// <summary>
    /// Gets the redirecting factory constructors.
    /// </summary>
    public List<RedirectingFactory> RedirectingFactories { get; } = new();

    /// <summary>
    /// Gets the annotations on this class.
    /// </summary>
    public List<Expression> Annotations { get; } = new();

    public Class(string name) : base(name)
    {
    }

    /// <summary>
    /// Finds a field by name.
    /// </summary>
    public Field? GetField(string name)
        => Fields.FirstOrDefault(f => f.Name == name);

    /// <summary>
    /// Finds a procedure by name.
    /// </summary>
    public Procedure? GetProcedure(string name)
        => Procedures.FirstOrDefault(p => p.Name == name);

    /// <summary>
    /// Finds a constructor by name (empty string for default constructor).
    /// </summary>
    public Constructor? GetConstructor(string name = "")
        => Constructors.FirstOrDefault(c => c.Name == name);

    public override void Accept(TreeVisitor visitor) => visitor.VisitClass(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitClass(this);
}

/// <summary>
/// Represents a Dart mixin.
/// </summary>
public sealed class Mixin : NamedNode
{
    /// <summary>
    /// Gets the containing library.
    /// </summary>
    public Library? EnclosingLibrary { get; internal set; }

    /// <summary>
    /// Gets the file URI where this mixin is defined.
    /// </summary>
    public Uri? FileUri { get; internal set; }

    /// <summary>
    /// Gets the type parameters of this mixin.
    /// </summary>
    public List<TypeParameter> TypeParameters { get; } = new();

    /// <summary>
    /// Gets the 'on' types (superclass constraints).
    /// </summary>
    public List<DartType> OnTypes { get; } = new();

    /// <summary>
    /// Gets the implemented interfaces.
    /// </summary>
    public List<DartType> ImplementedTypes { get; } = new();

    /// <summary>
    /// Gets the fields defined in this mixin.
    /// </summary>
    public List<Field> Fields { get; } = new();

    /// <summary>
    /// Gets the procedures defined in this mixin.
    /// </summary>
    public List<Procedure> Procedures { get; } = new();

    /// <summary>
    /// Gets the annotations on this mixin.
    /// </summary>
    public List<Expression> Annotations { get; } = new();

    public Mixin(string name) : base(name)
    {
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitMixin(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitMixin(this);
}

/// <summary>
/// Represents a Dart extension.
/// </summary>
public sealed class Extension : NamedNode
{
    /// <summary>
    /// Gets the containing library.
    /// </summary>
    public Library? EnclosingLibrary { get; internal set; }

    /// <summary>
    /// Gets the file URI where this extension is defined.
    /// </summary>
    public Uri? FileUri { get; internal set; }

    /// <summary>
    /// Gets the type parameters of this extension.
    /// </summary>
    public List<TypeParameter> TypeParameters { get; } = new();

    /// <summary>
    /// Gets the type this extension extends.
    /// </summary>
    public DartType? OnType { get; internal set; }

    /// <summary>
    /// Gets whether this extension should show in IDE hints.
    /// </summary>
    public bool ShowHideElements { get; internal set; }

    /// <summary>
    /// Gets the member references in this extension.
    /// </summary>
    public List<ExtensionMemberDescriptor> Members { get; } = new();

    /// <summary>
    /// Gets the annotations on this extension.
    /// </summary>
    public List<Expression> Annotations { get; } = new();

    public Extension(string? name = null) : base(name)
    {
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitExtension(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitExtension(this);
}

/// <summary>
/// Describes a member in an extension.
/// </summary>
public sealed class ExtensionMemberDescriptor
{
    /// <summary>
    /// Gets the name of the member.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the kind of member.
    /// </summary>
    public ExtensionMemberKind Kind { get; }

    /// <summary>
    /// Gets the reference to the actual member.
    /// </summary>
    public Member? Member { get; internal set; }

    public ExtensionMemberDescriptor(string name, ExtensionMemberKind kind)
    {
        Name = name;
        Kind = kind;
    }
}

/// <summary>
/// Kind of extension member.
/// </summary>
public enum ExtensionMemberKind
{
    Field,
    Method,
    Getter,
    Setter,
    Operator,
}

/// <summary>
/// Represents a type parameter.
/// </summary>
public sealed class TypeParameter : NamedNode
{
    /// <summary>
    /// Gets the bound of this type parameter.
    /// </summary>
    public DartType? Bound { get; internal set; }

    /// <summary>
    /// Gets the default type for this type parameter.
    /// </summary>
    public DartType? DefaultType { get; internal set; }

    /// <summary>
    /// Gets the variance of this type parameter.
    /// </summary>
    public Variance Variance { get; internal set; } = Variance.Covariant;

    public TypeParameter(string name) : base(name)
    {
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitTypeParameter(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTypeParameter(this);
}

/// <summary>
/// Variance of a type parameter.
/// </summary>
public enum Variance
{
    Covariant,
    Contravariant,
    Invariant,
    Unrelated,
}
