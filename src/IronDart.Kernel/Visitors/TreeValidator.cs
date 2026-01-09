// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Represents a validation error found in the AST.
/// </summary>
public record ValidationError(string Path, string Message, ValidationSeverity Severity = ValidationSeverity.Error)
{
    public override string ToString() => $"[{Severity}] {Path}: {Message}";
}

/// <summary>
/// The severity of a validation error.
/// </summary>
public enum ValidationSeverity
{
    Hint,
    Warning,
    Error
}

/// <summary>
/// The result of validating an AST.
/// </summary>
public class ValidationResult
{
    private readonly List<ValidationError> _errors = new();

    public IReadOnlyList<ValidationError> Errors => _errors;
    public bool IsValid => !_errors.Exists(e => e.Severity == ValidationSeverity.Error);
    public bool HasIssues => _errors.Count > 0;
    public int ErrorCount => _errors.Count(e => e.Severity == ValidationSeverity.Error);
    public int WarningCount => _errors.Count(e => e.Severity == ValidationSeverity.Warning);

    internal void Add(ValidationError error) => _errors.Add(error);
    internal void Error(string path, string msg) => Add(new(path, msg, ValidationSeverity.Error));
    internal void Warning(string path, string msg) => Add(new(path, msg, ValidationSeverity.Warning));

    public override string ToString() => $"Validation: {ErrorCount} errors, {WarningCount} warnings";
}

/// <summary>
/// A visitor that validates the AST structure and reports errors.
/// </summary>
public class TreeValidator : RecursiveVisitor
{
    private readonly ValidationResult _result = new();
    private readonly Stack<string> _path = new();

    public static ValidationResult Validate(Node node)
    {
        var v = new TreeValidator();
        node.Accept(v);
        return v._result;
    }

    public static ValidationResult ValidateComponent(Component component)
    {
        var v = new TreeValidator();
        v.PushPath("Component");
        foreach (var lib in component.Libraries)
        {
            if (lib == null) v.Error("Null library");
            else lib.Accept(v);
        }
        v.PopPath();
        return v._result;
    }

    public ValidationResult Result => _result;

    private string CurrentPath => string.Join("/", _path.Reverse());
    private void PushPath(string name) => _path.Push(name);
    private void PopPath() => _path.Pop();
    private void Error(string msg) => _result.Error(CurrentPath, msg);
    private void Warning(string msg) => _result.Warning(CurrentPath, msg);

    public override void VisitLibrary(Library node)
    {
        PushPath($"Library({node.ImportUri})");

        foreach (var cls in node.Classes)
        {
            if (cls == null) Error("Null class");
            else cls.Accept(this);
        }

        foreach (var proc in node.Procedures)
        {
            if (proc == null) Error("Null procedure");
            else proc.Accept(this);
        }

        foreach (var field in node.Fields)
        {
            if (field == null) Error("Null field");
            else field.Accept(this);
        }

        PopPath();
    }

    public override void VisitClass(Class node)
    {
        PushPath($"Class({node.Name})");

        if (string.IsNullOrEmpty(node.Name))
            Error("Class has no name");

        foreach (var field in node.Fields)
        {
            if (field == null) Error("Null field");
            else field.Accept(this);
        }

        foreach (var ctor in node.Constructors)
        {
            if (ctor == null) Error("Null constructor");
            else ctor.Accept(this);
        }

        foreach (var proc in node.Procedures)
        {
            if (proc == null) Error("Null procedure");
            else proc.Accept(this);
        }

        PopPath();
    }

    public override void VisitField(Field node)
    {
        PushPath($"Field({node.Name})");

        if (string.IsNullOrEmpty(node.Name))
            Error("Field has no name");

        if (node.Type == null)
            Error("Field has no type");

        if (node.IsConst && node.Initializer == null)
            Error("Const field must have initializer");

        PopPath();
    }

    public override void VisitProcedure(Procedure node)
    {
        PushPath($"Procedure({node.Name})");

        if (string.IsNullOrEmpty(node.Name))
            Error("Procedure has no name");

        if (node.IsAbstract && node.Function?.Body != null)
            Warning("Abstract procedure should not have a body");

        if (!node.IsAbstract && !node.IsExternal && node.Function?.Body == null)
            Warning("Non-abstract, non-external procedure should have a body");

        if (node.Function != null)
            node.Function.Accept(this);

        PopPath();
    }

    public override void VisitConstructor(Constructor node)
    {
        PushPath($"Constructor({node.Name})");

        if (node.Function != null)
            node.Function.Accept(this);

        foreach (var init in node.Initializers)
        {
            if (init == null) Error("Null initializer");
            else init.Accept(this);
        }

        PopPath();
    }

    public override void VisitFunctionNode(FunctionNode node)
    {
        PushPath("FunctionNode");

        if (node.ReturnType == null)
            Error("Function has no return type");

        if (node.RequiredParameterCount > node.PositionalParameters.Count)
            Error($"Required count ({node.RequiredParameterCount}) > positional count ({node.PositionalParameters.Count})");

        foreach (var param in node.PositionalParameters)
        {
            if (param == null) Error("Null positional parameter");
            else param.Accept(this);
        }

        foreach (var param in node.NamedParameters)
        {
            if (param == null) Error("Null named parameter");
            else param.Accept(this);
        }

        PopPath();
    }

    public override void VisitVariableDeclaration(VariableDeclaration node)
    {
        PushPath($"Variable({node.Name})");

        if (node.Type == null)
            Error("Variable has no type");

        if (node.IsConst && node.Initializer == null)
            Error("Const variable must have initializer");

        PopPath();
    }

    public override void VisitVariableGet(VariableGet node)
    {
        if (node.Variable == null)
            Error("VariableGet has no variable reference");
    }

    public override void VisitVariableSet(VariableSet node)
    {
        if (node.Variable == null)
            Error("VariableSet has no variable reference");
        if (node.Value == null)
            Error("VariableSet has no value");
        else
            node.Value.Accept(this);
    }

    public override void VisitStaticInvocation(StaticInvocation node)
    {
        if (node.Target == null)
            Warning("StaticInvocation has no target");
        node.Arguments.Accept(this);
    }

    public override void VisitConstructorInvocation(ConstructorInvocation node)
    {
        if (node.Target == null)
            Warning("ConstructorInvocation has no target");
        node.Arguments.Accept(this);
    }

    public override void VisitMethodInvocation(MethodInvocation node)
    {
        if (node.Receiver == null)
            Error("MethodInvocation has no receiver");
        else
            node.Receiver.Accept(this);
        node.Arguments.Accept(this);
    }

    public override void VisitNot(Not node)
    {
        if (node.Operand == null) Error("Not has no operand");
        else node.Operand.Accept(this);
    }

    public override void VisitLogicalExpression(LogicalExpression node)
    {
        if (node.Left == null) Error("LogicalExpression has no left operand");
        else node.Left.Accept(this);

        if (node.Right == null) Error("LogicalExpression has no right operand");
        else node.Right.Accept(this);
    }

    public override void VisitConditionalExpression(ConditionalExpression node)
    {
        if (node.Condition == null) Error("ConditionalExpression has no condition");
        else node.Condition.Accept(this);

        if (node.Then == null) Error("ConditionalExpression has no then branch");
        else node.Then.Accept(this);

        if (node.Otherwise == null) Error("ConditionalExpression has no else branch");
        else node.Otherwise.Accept(this);
    }

    public override void VisitIsExpression(IsExpression node)
    {
        if (node.Operand == null) Error("IsExpression has no operand");
        else node.Operand.Accept(this);

        if (node.Type == null) Error("IsExpression has no type");
    }

    public override void VisitAsExpression(AsExpression node)
    {
        if (node.Operand == null) Error("AsExpression has no operand");
        else node.Operand.Accept(this);

        if (node.Type == null) Error("AsExpression has no type");
    }

    public override void VisitThrow(Throw node)
    {
        if (node.Expression == null) Error("Throw has no expression");
        else node.Expression.Accept(this);
    }

    public override void VisitAwaitExpression(AwaitExpression node)
    {
        if (node.Operand == null) Error("AwaitExpression has no operand");
        else node.Operand.Accept(this);
    }

    public override void VisitBlock(Block node)
    {
        foreach (var stmt in node.Statements)
        {
            if (stmt == null) Error("Null statement in block");
            else stmt.Accept(this);
        }
    }

    public override void VisitExpressionStatement(ExpressionStatement node)
    {
        if (node.Expression == null) Error("ExpressionStatement has no expression");
        else node.Expression.Accept(this);
    }

    public override void VisitReturnStatement(ReturnStatement node)
    {
        node.Expression?.Accept(this);
    }

    public override void VisitIfStatement(IfStatement node)
    {
        if (node.Condition == null) Error("IfStatement has no condition");
        else node.Condition.Accept(this);

        if (node.Then == null) Error("IfStatement has no then branch");
        else node.Then.Accept(this);

        node.Otherwise?.Accept(this);
    }

    public override void VisitWhileStatement(WhileStatement node)
    {
        if (node.Condition == null) Error("WhileStatement has no condition");
        else node.Condition.Accept(this);

        if (node.Body == null) Error("WhileStatement has no body");
        else node.Body.Accept(this);
    }

    public override void VisitForStatement(ForStatement node)
    {
        foreach (var v in node.Variables)
        {
            if (v == null) Error("Null variable in for");
            else v.Accept(this);
        }

        node.Condition?.Accept(this);

        foreach (var u in node.Updates)
        {
            if (u == null) Error("Null update in for");
            else u.Accept(this);
        }

        if (node.Body == null) Error("ForStatement has no body");
        else node.Body.Accept(this);
    }

    public override void VisitTryCatch(TryCatch node)
    {
        if (node.Body == null) Error("TryCatch has no body");
        else node.Body.Accept(this);

        foreach (var c in node.Catches)
        {
            if (c == null) Error("Null catch");
            else c.Accept(this);
        }
    }

    public override void VisitCatch(Catch node)
    {
        if (node.Body == null) Error("Catch has no body");
        else node.Body.Accept(this);
    }

    public override void VisitTryFinally(TryFinally node)
    {
        if (node.Body == null) Error("TryFinally has no body");
        else node.Body.Accept(this);

        if (node.Finalizer == null) Error("TryFinally has no finalizer");
        else node.Finalizer.Accept(this);
    }

    public override void VisitSwitchStatement(SwitchStatement node)
    {
        if (node.Expression == null) Error("SwitchStatement has no expression");
        else node.Expression.Accept(this);

        foreach (var c in node.Cases)
        {
            if (c == null) Error("Null switch case");
            else c.Accept(this);
        }
    }

    public override void VisitSwitchCase(SwitchCase node)
    {
        if (node.Body == null) Error("SwitchCase has no body");
        else node.Body.Accept(this);
    }

    public override void VisitListLiteral(ListLiteral node)
    {
        foreach (var expr in node.Expressions)
        {
            if (expr == null) Error("Null expression in list literal");
            else expr.Accept(this);
        }
    }

    public override void VisitSetLiteral(SetLiteral node)
    {
        foreach (var expr in node.Expressions)
        {
            if (expr == null) Error("Null expression in set literal");
            else expr.Accept(this);
        }
    }

    public override void VisitMapLiteral(MapLiteral node)
    {
        foreach (var entry in node.Entries)
        {
            if (entry.Key == null) Error("Null key in map literal");
            else entry.Key.Accept(this);
            if (entry.Value == null) Error("Null value in map literal");
            else entry.Value.Accept(this);
        }
    }

    public override void VisitInterfaceType(InterfaceType node)
    {
        if (node.Class == null)
            Error("InterfaceType has no class");

        foreach (var arg in node.TypeArguments)
        {
            if (arg == null) Error("Null type argument");
            else arg.Accept(this);
        }
    }

    public override void VisitFunctionType(FunctionType node)
    {
        if (node.ReturnType == null)
            Error("FunctionType has no return type");

        foreach (var param in node.PositionalParameters)
        {
            if (param == null) Error("Null positional parameter type");
            else param.Accept(this);
        }
    }

    public override void VisitFutureOrType(FutureOrType node)
    {
        if (node.TypeArgument == null)
            Error("FutureOrType has no type argument");
    }

    public override void VisitFieldInitializer(FieldInitializer node)
    {
        if (node.Value == null) Error("FieldInitializer has no value");
        else node.Value.Accept(this);
    }

    public override void VisitSuperInitializer(SuperInitializer node)
    {
        node.Arguments.Accept(this);
    }

    public override void VisitRedirectingInitializer(RedirectingInitializer node)
    {
        node.Arguments.Accept(this);
    }

    public override void VisitArguments(Arguments node)
    {
        foreach (var expr in node.Positional)
        {
            if (expr == null) Error("Null positional argument");
            else expr.Accept(this);
        }

        foreach (var named in node.Named)
        {
            if (named.Value == null) Error("Null named argument value");
            else named.Value.Accept(this);
        }
    }
}
