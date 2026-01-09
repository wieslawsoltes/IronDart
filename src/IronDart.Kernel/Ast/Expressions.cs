// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Base class for all Dart expressions.
/// </summary>
public abstract class Expression : Node
{
    /// <summary>
    /// Gets the static type of this expression, if computed.
    /// </summary>
    public DartType? StaticType { get; internal set; }
}

#region Literals

/// <summary>
/// Integer literal expression.
/// </summary>
public sealed class IntLiteral : Expression
{
    public long Value { get; }

    public IntLiteral(long value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitIntLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitIntLiteral(this);
}

/// <summary>
/// Double literal expression.
/// </summary>
public sealed class DoubleLiteral : Expression
{
    public double Value { get; }

    public DoubleLiteral(double value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitDoubleLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitDoubleLiteral(this);
}

/// <summary>
/// Boolean literal expression.
/// </summary>
public sealed class BoolLiteral : Expression
{
    public bool Value { get; }

    public BoolLiteral(bool value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitBoolLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitBoolLiteral(this);
}

/// <summary>
/// String literal expression.
/// </summary>
public sealed class StringLiteral : Expression
{
    public string Value { get; }

    public StringLiteral(string value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitStringLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitStringLiteral(this);
}

/// <summary>
/// Null literal expression.
/// </summary>
public sealed class NullLiteral : Expression
{
    public static NullLiteral Instance { get; } = new();

    private NullLiteral() { }

    public override void Accept(TreeVisitor visitor) => visitor.VisitNullLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitNullLiteral(this);
}

/// <summary>
/// Symbol literal expression.
/// </summary>
public sealed class SymbolLiteral : Expression
{
    public string Value { get; }

    public SymbolLiteral(string value)
    {
        Value = value;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitSymbolLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSymbolLiteral(this);
}

/// <summary>
/// List literal expression.
/// </summary>
public sealed class ListLiteral : Expression
{
    public bool IsConst { get; internal set; }
    public DartType TypeArgument { get; internal set; } = DartType.Dynamic;
    public List<Expression> Expressions { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitListLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitListLiteral(this);
}

/// <summary>
/// Set literal expression.
/// </summary>
public sealed class SetLiteral : Expression
{
    public bool IsConst { get; internal set; }
    public DartType TypeArgument { get; internal set; } = DartType.Dynamic;
    public List<Expression> Expressions { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitSetLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSetLiteral(this);
}

/// <summary>
/// Map literal expression.
/// </summary>
public sealed class MapLiteral : Expression
{
    public bool IsConst { get; internal set; }
    public DartType KeyType { get; internal set; } = DartType.Dynamic;
    public DartType ValueType { get; internal set; } = DartType.Dynamic;
    public List<MapLiteralEntry> Entries { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitMapLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitMapLiteral(this);
}

/// <summary>
/// Entry in a map literal.
/// </summary>
public sealed class MapLiteralEntry : Node
{
    public Expression Key { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitMapLiteralEntry(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitMapLiteralEntry(this);
}

/// <summary>
/// Record literal expression.
/// </summary>
public sealed class RecordLiteral : Expression
{
    public bool IsConst { get; internal set; }
    public List<Expression> Positional { get; } = new();
    public List<NamedExpression> Named { get; } = new();
    public RecordType? RecordType { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitRecordLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitRecordLiteral(this);
}

#endregion

#region Variable and Member Access

/// <summary>
/// Variable read expression.
/// </summary>
public sealed class VariableGet : Expression
{
    public VariableDeclaration Variable { get; internal set; } = null!;
    public DartType? PromotedType { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitVariableGet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitVariableGet(this);
}

/// <summary>
/// Variable write expression.
/// </summary>
public sealed class VariableSet : Expression
{
    public VariableDeclaration Variable { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitVariableSet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitVariableSet(this);
}

/// <summary>
/// Property get expression.
/// </summary>
public sealed class PropertyGet : Expression
{
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Member? InterfaceTarget { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitPropertyGet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitPropertyGet(this);
}

/// <summary>
/// Property set expression.
/// </summary>
public sealed class PropertySet : Expression
{
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;
    public Member? InterfaceTarget { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitPropertySet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitPropertySet(this);
}

/// <summary>
/// Instance member (field) get expression.
/// </summary>
public sealed class InstanceGet : Expression
{
    public InstanceAccessKind Kind { get; internal set; }
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Member InterfaceTarget { get; internal set; } = null!;
    public DartType ResultType { get; internal set; } = DartType.Dynamic;

    public override void Accept(TreeVisitor visitor) => visitor.VisitInstanceGet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInstanceGet(this);
}

/// <summary>
/// Instance member (field) set expression.
/// </summary>
public sealed class InstanceSet : Expression
{
    public InstanceAccessKind Kind { get; internal set; }
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;
    public Member InterfaceTarget { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitInstanceSet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInstanceSet(this);
}

/// <summary>
/// Dynamic property get expression.
/// </summary>
public sealed class DynamicGet : Expression
{
    public DynamicAccessKind Kind { get; internal set; }
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitDynamicGet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitDynamicGet(this);
}

/// <summary>
/// Dynamic property set expression.
/// </summary>
public sealed class DynamicSet : Expression
{
    public DynamicAccessKind Kind { get; internal set; }
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitDynamicSet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitDynamicSet(this);
}

/// <summary>
/// Super property get expression.
/// </summary>
public sealed class SuperPropertyGet : Expression
{
    public string Name { get; internal set; } = null!;
    public Member? InterfaceTarget { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitSuperPropertyGet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSuperPropertyGet(this);
}

/// <summary>
/// Super property set expression.
/// </summary>
public sealed class SuperPropertySet : Expression
{
    public string Name { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;
    public Member? InterfaceTarget { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitSuperPropertySet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSuperPropertySet(this);
}

/// <summary>
/// Static get expression.
/// </summary>
public sealed class StaticGet : Expression
{
    public Member Target { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitStaticGet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitStaticGet(this);
}

/// <summary>
/// Static set expression.
/// </summary>
public sealed class StaticSet : Expression
{
    public Member Target { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitStaticSet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitStaticSet(this);
}

public enum InstanceAccessKind
{
    Instance,
    Object,
    Inapplicable,
    Nullable,
}

public enum DynamicAccessKind
{
    Dynamic,
    Never,
    Invalid,
    Unresolved,
}

#endregion

#region Invocations

/// <summary>
/// Method invocation expression.
/// </summary>
public sealed class MethodInvocation : Expression
{
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();
    public Procedure? InterfaceTarget { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitMethodInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitMethodInvocation(this);
}

/// <summary>
/// Instance method invocation expression.
/// </summary>
public sealed class InstanceInvocation : Expression
{
    public InstanceAccessKind Kind { get; internal set; }
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();
    public Procedure InterfaceTarget { get; internal set; } = null!;
    public FunctionType FunctionType { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitInstanceInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInstanceInvocation(this);
}

/// <summary>
/// Dynamic invocation expression.
/// </summary>
public sealed class DynamicInvocation : Expression
{
    public DynamicAccessKind Kind { get; internal set; }
    public Expression Receiver { get; internal set; } = null!;
    public string Name { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitDynamicInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitDynamicInvocation(this);
}

/// <summary>
/// Function invocation expression.
/// </summary>
public sealed class FunctionInvocation : Expression
{
    public FunctionAccessKind Kind { get; internal set; }
    public Expression Receiver { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();
    public FunctionType? FunctionType { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitFunctionInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFunctionInvocation(this);
}

/// <summary>
/// Local function invocation expression.
/// </summary>
public sealed class LocalFunctionInvocation : Expression
{
    public VariableDeclaration Variable { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();
    public FunctionType FunctionType { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitLocalFunctionInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitLocalFunctionInvocation(this);
}

/// <summary>
/// Super method invocation expression.
/// </summary>
public sealed class SuperMethodInvocation : Expression
{
    public string Name { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();
    public Procedure? InterfaceTarget { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitSuperMethodInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSuperMethodInvocation(this);
}

/// <summary>
/// Static method invocation expression.
/// </summary>
public sealed class StaticInvocation : Expression
{
    public Procedure Target { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();
    public bool IsConst { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitStaticInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitStaticInvocation(this);
}

/// <summary>
/// Constructor invocation expression.
/// </summary>
public sealed class ConstructorInvocation : Expression
{
    public Constructor Target { get; internal set; } = null!;
    public Arguments Arguments { get; internal set; } = new();
    public bool IsConst { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitConstructorInvocation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitConstructorInvocation(this);
}

public enum FunctionAccessKind
{
    Function,
    FunctionType,
    Inapplicable,
    Nullable,
}

/// <summary>
/// Represents invocation arguments.
/// </summary>
public sealed class Arguments : Node
{
    public List<DartType> Types { get; } = new();
    public List<Expression> Positional { get; } = new();
    public List<NamedExpression> Named { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitArguments(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitArguments(this);
}

/// <summary>
/// Named argument in an invocation.
/// </summary>
public sealed class NamedExpression : Node
{
    public string Name { get; internal set; } = null!;
    public Expression Value { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitNamedExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitNamedExpression(this);
}

#endregion

#region Other Expressions

/// <summary>
/// Conditional expression (a ? b : c).
/// </summary>
public sealed class ConditionalExpression : Expression
{
    public Expression Condition { get; internal set; } = null!;
    public Expression Then { get; internal set; } = null!;
    public Expression Otherwise { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitConditionalExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitConditionalExpression(this);
}

/// <summary>
/// Logical AND/OR expression.
/// </summary>
public sealed class LogicalExpression : Expression
{
    public Expression Left { get; internal set; } = null!;
    public LogicalOperator Operator { get; internal set; }
    public Expression Right { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitLogicalExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitLogicalExpression(this);
}

public enum LogicalOperator
{
    And,
    Or,
}

/// <summary>
/// Not expression (!a).
/// </summary>
public sealed class Not : Expression
{
    public Expression Operand { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitNot(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitNot(this);
}

/// <summary>
/// String concatenation expression.
/// </summary>
public sealed class StringConcatenation : Expression
{
    public List<Expression> Expressions { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitStringConcatenation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitStringConcatenation(this);
}

/// <summary>
/// Is expression (a is T).
/// </summary>
public sealed class IsExpression : Expression
{
    public Expression Operand { get; internal set; } = null!;
    public DartType Type { get; internal set; } = null!;
    public bool IsNot { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitIsExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitIsExpression(this);
}

/// <summary>
/// As expression (a as T).
/// </summary>
public sealed class AsExpression : Expression
{
    public Expression Operand { get; internal set; } = null!;
    public DartType Type { get; internal set; } = null!;
    public bool IsTypeError { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitAsExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitAsExpression(this);
}

/// <summary>
/// Throw expression.
/// </summary>
public sealed class Throw : Expression
{
    public Expression Expression { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitThrow(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitThrow(this);
}

/// <summary>
/// This expression.
/// </summary>
public sealed class ThisExpression : Expression
{
    public static ThisExpression Instance { get; } = new();

    private ThisExpression() { }

    public override void Accept(TreeVisitor visitor) => visitor.VisitThisExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitThisExpression(this);
}

/// <summary>
/// Rethrow expression.
/// </summary>
public sealed class Rethrow : Expression
{
    public override void Accept(TreeVisitor visitor) => visitor.VisitRethrow(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitRethrow(this);
}

/// <summary>
/// Await expression.
/// </summary>
public sealed class AwaitExpression : Expression
{
    public Expression Operand { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitAwaitExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitAwaitExpression(this);
}

/// <summary>
/// Type literal expression (referring to a type as a value).
/// </summary>
public sealed class TypeLiteral : Expression
{
    public DartType Type { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitTypeLiteral(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTypeLiteral(this);
}

/// <summary>
/// Function expression (lambda / closure).
/// </summary>
public sealed class FunctionExpression : Expression
{
    public FunctionNode Function { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitFunctionExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFunctionExpression(this);
}

/// <summary>
/// Constant expression wrapping a constant value.
/// </summary>
public sealed class ConstantExpression : Expression
{
    public Constant Constant { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitConstantExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitConstantExpression(this);
}

/// <summary>
/// Let expression (temporary variable binding).
/// </summary>
public sealed class Let : Expression
{
    public VariableDeclaration Variable { get; internal set; } = null!;
    public Expression Body { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitLet(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitLet(this);
}

/// <summary>
/// Block expression (executes statements and yields a value).
/// </summary>
public sealed class BlockExpression : Expression
{
    public List<Statement> Body { get; } = new();
    public Expression Value { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitBlockExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitBlockExpression(this);
}

/// <summary>
/// Instantiation of a generic function.
/// </summary>
public sealed class Instantiation : Expression
{
    public Expression Expression { get; internal set; } = null!;
    public List<DartType> TypeArguments { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitInstantiation(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitInstantiation(this);
}

/// <summary>
/// Null check expression (a!).
/// </summary>
public sealed class NullCheck : Expression
{
    public Expression Operand { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitNullCheck(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitNullCheck(this);
}

/// <summary>
/// File URI expression (resolved at compile time).
/// </summary>
public sealed class FileUriExpression : Expression
{
    public Uri FileUri { get; internal set; } = null!;
    public Expression Expression { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitFileUriExpression(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFileUriExpression(this);
}

/// <summary>
/// Check library is loaded expression.
/// </summary>
public sealed class CheckLibraryIsLoaded : Expression
{
    public LibraryDependency Import { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitCheckLibraryIsLoaded(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitCheckLibraryIsLoaded(this);
}

/// <summary>
/// Load library expression.
/// </summary>
public sealed class LoadLibrary : Expression
{
    public LibraryDependency Import { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitLoadLibrary(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitLoadLibrary(this);
}

/// <summary>
/// Equals null expression (a == null).
/// </summary>
public sealed class EqualsNull : Expression
{
    public Expression Expression { get; internal set; } = null!;
    public bool IsNot { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitEqualsNull(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitEqualsNull(this);
}

/// <summary>
/// Equals call expression (a == b using operator==).
/// </summary>
public sealed class EqualsCall : Expression
{
    public Expression Left { get; internal set; } = null!;
    public Expression Right { get; internal set; } = null!;
    public Procedure? InterfaceTarget { get; internal set; }
    public FunctionType? FunctionType { get; internal set; }
    public bool IsNot { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitEqualsCall(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitEqualsCall(this);
}

#endregion
