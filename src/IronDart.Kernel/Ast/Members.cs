// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Represents a Dart field.
/// </summary>
public sealed class Field : Member
{
    /// <summary>
    /// Gets the declared type of this field.
    /// </summary>
    public DartType Type { get; internal set; } = DartType.Dynamic;

    /// <summary>
    /// Gets the initializer expression, if any.
    /// </summary>
    public Expression? Initializer { get; internal set; }

    /// <summary>
    /// Gets whether this field is final.
    /// </summary>
    public bool IsFinal { get; internal set; }

    /// <summary>
    /// Gets whether this field is const.
    /// </summary>
    public bool IsConst { get; internal set; }

    /// <summary>
    /// Gets whether this field is late.
    /// </summary>
    public bool IsLate { get; internal set; }

    /// <summary>
    /// Gets whether this field is covariant.
    /// </summary>
    public bool IsCovariant { get; internal set; }

    /// <summary>
    /// Gets whether this field has an implicit getter.
    /// </summary>
    public bool HasImplicitGetter { get; internal set; } = true;

    /// <summary>
    /// Gets whether this field has an implicit setter.
    /// </summary>
    public bool HasImplicitSetter { get; internal set; }

    public Field(string name) : base(name)
    {
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitField(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitField(this);
}

/// <summary>
/// Represents a Dart procedure (method, getter, setter, or function).
/// </summary>
public sealed class Procedure : Member
{
    /// <summary>
    /// Gets the kind of this procedure.
    /// </summary>
    public ProcedureKind Kind { get; internal set; }

    /// <summary>
    /// Gets the function node containing signature and body.
    /// </summary>
    public FunctionNode? Function { get; internal set; }

    /// <summary>
    /// Gets the forwarding stub target, if this is a forwarding stub.
    /// </summary>
    public Procedure? ForwardingStubTarget { get; internal set; }

    /// <summary>
    /// Gets the forwarding stub super target.
    /// </summary>
    public Procedure? ForwardingStubSuperTarget { get; internal set; }

    /// <summary>
    /// Gets whether this is a const constructor factory.
    /// </summary>
    public bool IsConst { get; internal set; }

    public Procedure(string? name = null, ProcedureKind kind = ProcedureKind.Method) : base(name)
    {
        Kind = kind;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitProcedure(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitProcedure(this);
}

/// <summary>
/// Kind of procedure.
/// </summary>
public enum ProcedureKind
{
    Method,
    Getter,
    Setter,
    Operator,
    Factory,
}

/// <summary>
/// Represents a Dart constructor.
/// </summary>
public sealed class Constructor : Member
{
    /// <summary>
    /// Gets the function node containing signature.
    /// </summary>
    public FunctionNode? Function { get; internal set; }

    /// <summary>
    /// Gets the initializers for this constructor.
    /// </summary>
    public List<Initializer> Initializers { get; } = new();

    /// <summary>
    /// Gets whether this is a const constructor.
    /// </summary>
    public bool IsConst { get; internal set; }

    /// <summary>
    /// Gets whether this is a synthetic constructor.
    /// </summary>
    public bool IsSynthetic { get; internal set; }

    public Constructor(string name = "") : base(name)
    {
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitConstructor(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitConstructor(this);
}

/// <summary>
/// Represents a redirecting factory constructor.
/// </summary>
public sealed class RedirectingFactory : Member
{
    /// <summary>
    /// Gets the function node containing signature.
    /// </summary>
    public FunctionNode? Function { get; internal set; }

    /// <summary>
    /// Gets the target constructor reference.
    /// </summary>
    public Constructor? TargetConstructor { get; internal set; }

    /// <summary>
    /// Gets the type arguments for the target.
    /// </summary>
    public List<DartType> TypeArguments { get; } = new();

    /// <summary>
    /// Gets whether this is a const redirecting factory.
    /// </summary>
    public bool IsConst { get; internal set; }

    public RedirectingFactory(string name = "") : base(name)
    {
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitRedirectingFactory(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitRedirectingFactory(this);
}

/// <summary>
/// Represents a typedef.
/// </summary>
public sealed class Typedef : NamedNode
{
    /// <summary>
    /// Gets the containing library.
    /// </summary>
    public Library? EnclosingLibrary { get; internal set; }

    /// <summary>
    /// Gets the file URI where this typedef is defined.
    /// </summary>
    public Uri? FileUri { get; internal set; }

    /// <summary>
    /// Gets the type parameters of this typedef.
    /// </summary>
    public List<TypeParameter> TypeParameters { get; } = new();

    /// <summary>
    /// Gets the type that this typedef aliases.
    /// </summary>
    public DartType? Type { get; internal set; }

    /// <summary>
    /// Gets the annotations on this typedef.
    /// </summary>
    public List<Expression> Annotations { get; } = new();

    public Typedef(string name) : base(name)
    {
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitTypedef(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTypedef(this);
}

/// <summary>
/// Represents a function node containing a function signature and body.
/// </summary>
public sealed class FunctionNode : Node
{
    /// <summary>
    /// Gets the type parameters of this function.
    /// </summary>
    public List<TypeParameter> TypeParameters { get; } = new();

    /// <summary>
    /// Gets the required positional parameters.
    /// </summary>
    public List<VariableDeclaration> PositionalParameters { get; } = new();

    /// <summary>
    /// Gets the named parameters.
    /// </summary>
    public List<VariableDeclaration> NamedParameters { get; } = new();

    /// <summary>
    /// Gets the count of required positional parameters.
    /// </summary>
    public int RequiredParameterCount { get; internal set; }

    /// <summary>
    /// Gets the return type.
    /// </summary>
    public DartType ReturnType { get; internal set; } = DartType.Dynamic;

    /// <summary>
    /// Gets the async marker (none, async, async*, sync*).
    /// </summary>
    public AsyncMarker AsyncMarker { get; internal set; } = AsyncMarker.Sync;

    /// <summary>
    /// Gets the body statement.
    /// </summary>
    public Statement? Body { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitFunctionNode(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFunctionNode(this);
}

/// <summary>
/// Async marker for functions.
/// </summary>
public enum AsyncMarker
{
    Sync,
    SyncStar,
    Async,
    AsyncStar,
}

/// <summary>
/// Base class for constructor initializers.
/// </summary>
public abstract class Initializer : Node
{
    /// <summary>
    /// Gets whether this initializer is synthetic.
    /// </summary>
    public bool IsSynthetic { get; internal set; }
}

/// <summary>
/// Field initializer in a constructor.
/// </summary>
public sealed class FieldInitializer : Initializer
{
    /// <summary>
    /// Gets the field being initialized.
    /// </summary>
    public Field? Field { get; internal set; }

    /// <summary>
    /// Gets the initializer value.
    /// </summary>
    public Expression Value { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitFieldInitializer(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFieldInitializer(this);
}

/// <summary>
/// Super constructor invocation.
/// </summary>
public sealed class SuperInitializer : Initializer
{
    /// <summary>
    /// Gets the target constructor.
    /// </summary>
    public Constructor? Target { get; internal set; }

    /// <summary>
    /// Gets the arguments.
    /// </summary>
    public Arguments Arguments { get; internal set; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitSuperInitializer(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSuperInitializer(this);
}

/// <summary>
/// Redirecting constructor invocation.
/// </summary>
public sealed class RedirectingInitializer : Initializer
{
    /// <summary>
    /// Gets the target constructor.
    /// </summary>
    public Constructor? Target { get; internal set; }

    /// <summary>
    /// Gets the arguments.
    /// </summary>
    public Arguments Arguments { get; internal set; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitRedirectingInitializer(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitRedirectingInitializer(this);
}

/// <summary>
/// Local variable declaration statement.
/// </summary>
public sealed class LocalInitializer : Initializer
{
    /// <summary>
    /// Gets the variable declaration.
    /// </summary>
    public VariableDeclaration Variable { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitLocalInitializer(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitLocalInitializer(this);
}

/// <summary>
/// Assert initializer in a constructor.
/// </summary>
public sealed class AssertInitializer : Initializer
{
    /// <summary>
    /// Gets the assert statement.
    /// </summary>
    public AssertStatement Statement { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitAssertInitializer(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitAssertInitializer(this);
}
