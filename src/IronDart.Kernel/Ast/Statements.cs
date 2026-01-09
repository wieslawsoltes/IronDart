// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Base class for all Dart statements.
/// </summary>
public abstract class Statement : Node
{
}

/// <summary>
/// Expression statement.
/// </summary>
public sealed class ExpressionStatement : Statement
{
    public Expression Expression { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitExpressionStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitExpressionStatement(this);
}

/// <summary>
/// Block statement.
/// </summary>
public sealed class Block : Statement
{
    public List<Statement> Statements { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitBlock(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitBlock(this);
}

/// <summary>
/// Empty statement.
/// </summary>
public sealed class EmptyStatement : Statement
{
    public static EmptyStatement Instance { get; } = new();

    private EmptyStatement() { }

    public override void Accept(TreeVisitor visitor) => visitor.VisitEmptyStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitEmptyStatement(this);
}

/// <summary>
/// Assert statement.
/// </summary>
public sealed class AssertStatement : Statement
{
    public Expression Condition { get; internal set; } = null!;
    public Expression? Message { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitAssertStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitAssertStatement(this);
}

/// <summary>
/// Labeled statement.
/// </summary>
public sealed class LabeledStatement : Statement
{
    public string? Label { get; internal set; }
    public Statement Body { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitLabeledStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitLabeledStatement(this);
}

/// <summary>
/// Break statement.
/// </summary>
public sealed class BreakStatement : Statement
{
    public LabeledStatement? Target { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitBreakStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitBreakStatement(this);
}

/// <summary>
/// Continue statement.
/// </summary>
public sealed class ContinueStatement : Statement
{
    public LabeledStatement? Target { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitContinueStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitContinueStatement(this);
}

/// <summary>
/// Continue switch statement.
/// </summary>
public sealed class ContinueSwitchStatement : Statement
{
    public SwitchCase? Target { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitContinueSwitchStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitContinueSwitchStatement(this);
}

/// <summary>
/// While statement.
/// </summary>
public sealed class WhileStatement : Statement
{
    public Expression Condition { get; internal set; } = null!;
    public Statement Body { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitWhileStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitWhileStatement(this);
}

/// <summary>
/// Do-while statement.
/// </summary>
public sealed class DoStatement : Statement
{
    public Statement Body { get; internal set; } = null!;
    public Expression Condition { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitDoStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitDoStatement(this);
}

/// <summary>
/// For statement.
/// </summary>
public sealed class ForStatement : Statement
{
    public List<VariableDeclaration> Variables { get; } = new();
    public Expression? Condition { get; internal set; }
    public List<Expression> Updates { get; } = new();
    public Statement Body { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitForStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitForStatement(this);
}

/// <summary>
/// For-in statement.
/// </summary>
public sealed class ForInStatement : Statement
{
    public VariableDeclaration Variable { get; internal set; } = null!;
    public Expression Iterable { get; internal set; } = null!;
    public Statement Body { get; internal set; } = null!;
    public bool IsAsync { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitForInStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitForInStatement(this);
}

/// <summary>
/// Switch statement.
/// </summary>
public sealed class SwitchStatement : Statement
{
    public Expression Expression { get; internal set; } = null!;
    public List<SwitchCase> Cases { get; } = new();
    public bool IsExhaustive { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitSwitchStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSwitchStatement(this);
}

/// <summary>
/// Switch case.
/// </summary>
public sealed class SwitchCase : Node
{
    public List<Expression> Expressions { get; } = new();
    public bool IsDefault { get; internal set; }
    public Statement Body { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitSwitchCase(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitSwitchCase(this);
}

/// <summary>
/// If statement.
/// </summary>
public sealed class IfStatement : Statement
{
    public Expression Condition { get; internal set; } = null!;
    public Statement Then { get; internal set; } = null!;
    public Statement? Otherwise { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitIfStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitIfStatement(this);
}

/// <summary>
/// Return statement.
/// </summary>
public sealed class ReturnStatement : Statement
{
    public Expression? Expression { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitReturnStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitReturnStatement(this);
}

/// <summary>
/// Try-catch-finally statement.
/// </summary>
public sealed class TryCatch : Statement
{
    public Statement Body { get; internal set; } = null!;
    public List<Catch> Catches { get; } = new();
    public bool IsSynthetic { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitTryCatch(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTryCatch(this);
}

/// <summary>
/// Try-finally statement.
/// </summary>
public sealed class TryFinally : Statement
{
    public Statement Body { get; internal set; } = null!;
    public Statement Finalizer { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitTryFinally(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitTryFinally(this);
}

/// <summary>
/// Catch clause.
/// </summary>
public sealed class Catch : Node
{
    public DartType Guard { get; internal set; } = null!;
    public VariableDeclaration? Exception { get; internal set; }
    public VariableDeclaration? StackTrace { get; internal set; }
    public Statement Body { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitCatch(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitCatch(this);
}

/// <summary>
/// Yield statement (in sync*/async* functions).
/// </summary>
public sealed class YieldStatement : Statement
{
    public Expression Expression { get; internal set; } = null!;
    public bool IsYieldStar { get; internal set; }

    public override void Accept(TreeVisitor visitor) => visitor.VisitYieldStatement(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitYieldStatement(this);
}

/// <summary>
/// Variable declaration statement.
/// </summary>
public sealed class VariableDeclaration : Statement
{
    /// <summary>
    /// Gets or sets the variable name.
    /// </summary>
    public string? Name { get; internal set; }

    /// <summary>
    /// Gets or sets the declared type.
    /// </summary>
    public DartType Type { get; internal set; } = DartType.Dynamic;

    /// <summary>
    /// Gets or sets the initializer expression.
    /// </summary>
    public Expression? Initializer { get; internal set; }

    /// <summary>
    /// Gets whether this variable is final.
    /// </summary>
    public bool IsFinal { get; internal set; }

    /// <summary>
    /// Gets whether this variable is const.
    /// </summary>
    public bool IsConst { get; internal set; }

    /// <summary>
    /// Gets whether this variable is late.
    /// </summary>
    public bool IsLate { get; internal set; }

    /// <summary>
    /// Gets whether this variable is required (for parameters).
    /// </summary>
    public bool IsRequired { get; internal set; }

    /// <summary>
    /// Gets whether this variable is covariant.
    /// </summary>
    public bool IsCovariant { get; internal set; }

    /// <summary>
    /// Gets whether this variable is a field formal parameter.
    /// </summary>
    public bool IsFieldFormal { get; internal set; }

    /// <summary>
    /// Gets whether this variable is lowered.
    /// </summary>
    public bool IsLowered { get; internal set; }

    /// <summary>
    /// Gets whether this variable is synthesized.
    /// </summary>
    public bool IsSynthesized { get; internal set; }

    /// <summary>
    /// Gets the annotations on this variable.
    /// </summary>
    public List<Expression> Annotations { get; } = new();

    public VariableDeclaration(string? name = null)
    {
        Name = name;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitVariableDeclaration(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitVariableDeclaration(this);
}

/// <summary>
/// Function declaration statement.
/// </summary>
public sealed class FunctionDeclaration : Statement
{
    public VariableDeclaration Variable { get; internal set; } = null!;
    public FunctionNode Function { get; internal set; } = null!;

    public override void Accept(TreeVisitor visitor) => visitor.VisitFunctionDeclaration(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitFunctionDeclaration(this);
}

/// <summary>
/// Assert block for assertion-only code.
/// </summary>
public sealed class AssertBlock : Statement
{
    public List<Statement> Statements { get; } = new();

    public override void Accept(TreeVisitor visitor) => visitor.VisitAssertBlock(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitAssertBlock(this);
}
