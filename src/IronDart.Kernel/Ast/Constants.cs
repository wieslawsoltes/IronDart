// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Base class for constant values.
/// </summary>
public abstract class Constant : Node
{
    /// <summary>
    /// Gets the type of this constant.
    /// </summary>
    public abstract DartType Type { get; }
}

/// <summary>
/// Null constant.
/// </summary>
public sealed class NullConstant : Constant
{
    public static NullConstant Instance { get; } = new();

    private NullConstant() { }

    public override DartType Type => DartType.Null;
    public override void Accept(TreeVisitor visitor) => visitor.VisitNullConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitNullConstant(this);
}

/// <summary>
/// Boolean constant.
/// </summary>
public sealed class BoolConstant : Constant
{
    public static BoolConstant True { get; } = new(true);
    public static BoolConstant False { get; } = new(false);

    public bool Value { get; }
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for bool

    private BoolConstant(bool value)
    {
        Value = value;
    }

    public static BoolConstant Of(bool value) => value ? True : False;

    public override void Accept(TreeVisitor visitor) => visitor.VisitBoolConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitBoolConstant(this);
}

/// <summary>
/// Integer constant.
/// </summary>
public sealed class IntConstant : Constant
{
    public long Value { get; }
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for int

    public IntConstant(long value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitIntConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitIntConstant(this);
}

/// <summary>
/// Double constant.
/// </summary>
public sealed class DoubleConstant : Constant
{
    public double Value { get; }
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for double

    public DoubleConstant(double value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitDoubleConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitDoubleConstant(this);
}

/// <summary>
/// String constant.
/// </summary>
public sealed class StringConstant : Constant
{
    public string Value { get; }
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for String

    public StringConstant(string value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitStringConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitStringConstant(this);
}

/// <summary>
/// Symbol constant.
/// </summary>
public sealed class SymbolConstant : Constant
{
    public string Value { get; }
    public Library? Library { get; internal set; }
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for Symbol

    public SymbolConstant(string value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitSymbolConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSymbolConstant(this);
}

/// <summary>
/// List constant.
/// </summary>
public sealed class ListConstant : Constant
{
    public DartType TypeArgument { get; internal set; } = DartType.Dynamic;
    public List<Constant> Entries { get; } = new();
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for List

    public override void Accept(TreeVisitor visitor) => visitor.VisitListConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitListConstant(this);
}

/// <summary>
/// Set constant.
/// </summary>
public sealed class SetConstant : Constant
{
    public DartType TypeArgument { get; internal set; } = DartType.Dynamic;
    public List<Constant> Entries { get; } = new();
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for Set

    public override void Accept(TreeVisitor visitor) => visitor.VisitSetConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSetConstant(this);
}

/// <summary>
/// Map constant.
/// </summary>
public sealed class MapConstant : Constant
{
    public DartType KeyType { get; internal set; } = DartType.Dynamic;
    public DartType ValueType { get; internal set; } = DartType.Dynamic;
    public List<ConstantMapEntry> Entries { get; } = new();
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for Map

    public override void Accept(TreeVisitor visitor) => visitor.VisitMapConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitMapConstant(this);
}

/// <summary>
/// Entry in a map constant.
/// </summary>
public sealed class ConstantMapEntry
{
    public Constant Key { get; }
    public Constant Value { get; }

    public ConstantMapEntry(Constant key, Constant value)
    {
        Key = key;
        Value = value;
    }
}

/// <summary>
/// Record constant.
/// </summary>
public sealed class RecordConstant : Constant
{
    public List<Constant> Positional { get; } = new();
    public Dictionary<string, Constant> Named { get; } = new();
    public RecordType RecordType { get; internal set; } = null!;
    public override DartType Type => RecordType;

    public override void Accept(TreeVisitor visitor) => visitor.VisitRecordConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitRecordConstant(this);
}

/// <summary>
/// Instance constant (const constructor invocation result).
/// </summary>
public sealed class InstanceConstant : Constant
{
    public Class Class { get; }
    public List<DartType> TypeArguments { get; } = new();
    public Dictionary<Field, Constant> FieldValues { get; } = new();
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType

    public InstanceConstant(Class classRef)
    {
        Class = classRef;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitInstanceConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInstanceConstant(this);
}

/// <summary>
/// Tear-off constant (reference to a static method or constructor).
/// </summary>
public sealed class TearOffConstant : Constant
{
    public Procedure Procedure { get; }
    public override DartType Type => DartType.Dynamic; // Would be FunctionType

    public TearOffConstant(Procedure procedure)
    {
        Procedure = procedure;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitTearOffConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTearOffConstant(this);
}

/// <summary>
/// Static tear-off constant.
/// </summary>
public sealed class StaticTearOffConstant : Constant
{
    public Procedure Target { get; }
    public override DartType Type => DartType.Dynamic; // Would be FunctionType

    public StaticTearOffConstant(Procedure target)
    {
        Target = target;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitStaticTearOffConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitStaticTearOffConstant(this);
}

/// <summary>
/// Constructor tear-off constant.
/// </summary>
public sealed class ConstructorTearOffConstant : Constant
{
    public Constructor Target { get; }
    public override DartType Type => DartType.Dynamic; // Would be FunctionType

    public ConstructorTearOffConstant(Constructor target)
    {
        Target = target;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitConstructorTearOffConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitConstructorTearOffConstant(this);
}

/// <summary>
/// Redirecting factory tear-off constant.
/// </summary>
public sealed class RedirectingFactoryTearOffConstant : Constant
{
    public RedirectingFactory Target { get; }
    public override DartType Type => DartType.Dynamic; // Would be FunctionType

    public RedirectingFactoryTearOffConstant(RedirectingFactory target)
    {
        Target = target;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitRedirectingFactoryTearOffConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitRedirectingFactoryTearOffConstant(this);
}

/// <summary>
/// Instantiated generic function tear-off constant.
/// </summary>
public sealed class InstantiationConstant : Constant
{
    public Constant TearOffConstant { get; }
    public List<DartType> TypeArguments { get; } = new();
    public override DartType Type => DartType.Dynamic; // Would be FunctionType

    public InstantiationConstant(Constant tearOff)
    {
        TearOffConstant = tearOff;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitInstantiationConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInstantiationConstant(this);
}

/// <summary>
/// Type literal constant.
/// </summary>
public sealed class TypeLiteralConstant : Constant
{
    public DartType Value { get; }
    public override DartType Type => DartType.Dynamic; // Would be InterfaceType for Type

    public TypeLiteralConstant(DartType value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitTypeLiteralConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTypeLiteralConstant(this);
}

/// <summary>
/// Unevaluated constant (constant expression that couldn't be evaluated).
/// </summary>
public sealed class UnevaluatedConstant : Constant
{
    public Expression Expression { get; }
    public override DartType Type => DartType.Dynamic;

    public UnevaluatedConstant(Expression expression)
    {
        Expression = expression;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitUnevaluatedConstant(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitUnevaluatedConstant(this);
}
