// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System.Text;

namespace IronDart.Kernel;

/// <summary>
/// A visitor that produces a textual representation of the AST for debugging.
/// </summary>
public class AstPrinter : RecursiveVisitor
{
    private readonly StringBuilder _builder = new();
    private int _indent;
    private readonly string _indentStr;

    public AstPrinter(string indentStr = "  ") => _indentStr = indentStr;

    public static string Print(Node node, string indentStr = "  ")
    {
        var printer = new AstPrinter(indentStr);
        node.Accept(printer);
        return printer.ToString();
    }

    public override string ToString() => _builder.ToString();

    private void Write(string s) => _builder.Append(s);
    private void WriteLine(string s = "") => _builder.AppendLine(s);
    private void WriteIndent() { for (int i = 0; i < _indent; i++) _builder.Append(_indentStr); }
    private void Line(string s) { WriteIndent(); WriteLine(s); }
    private void Indent() => _indent++;
    private void Dedent() => _indent--;

    // Component (not a Node, handle separately)
    public void PrintComponent(Component node)
    {
        Line($"Component (libraries: {node.Libraries.Count})");
        Indent();
        foreach (var lib in node.Libraries)
            lib.Accept(this);
        Dedent();
    }

    public override void VisitLibrary(Library node)
    {
        Line($"Library: {node.ImportUri}");
        Indent();
        if (node.Classes.Count > 0)
        {
            Line($"Classes ({node.Classes.Count}):");
            Indent();
            foreach (var cls in node.Classes) cls.Accept(this);
            Dedent();
        }
        if (node.Procedures.Count > 0)
        {
            Line($"Procedures ({node.Procedures.Count}):");
            Indent();
            foreach (var proc in node.Procedures) proc.Accept(this);
            Dedent();
        }
        if (node.Fields.Count > 0)
        {
            Line($"Fields ({node.Fields.Count}):");
            Indent();
            foreach (var f in node.Fields) f.Accept(this);
            Dedent();
        }
        Dedent();
    }

    public override void VisitClass(Class node)
    {
        var mods = new List<string>();
        if (node.IsAbstract) mods.Add("abstract");
        if (node.IsSealed) mods.Add("sealed");
        if (node.IsEnum) mods.Add("enum");
        var modStr = mods.Count > 0 ? string.Join(" ", mods) + " " : "";

        Line($"{modStr}class {node.Name}");
        Indent();
        if (node.SuperType != null) Line($"extends: {node.SuperType}");
        if (node.Fields.Count > 0)
        {
            Line($"Fields ({node.Fields.Count}):");
            Indent();
            foreach (var f in node.Fields) f.Accept(this);
            Dedent();
        }
        if (node.Constructors.Count > 0)
        {
            Line($"Constructors ({node.Constructors.Count}):");
            Indent();
            foreach (var c in node.Constructors) c.Accept(this);
            Dedent();
        }
        if (node.Procedures.Count > 0)
        {
            Line($"Procedures ({node.Procedures.Count}):");
            Indent();
            foreach (var p in node.Procedures) p.Accept(this);
            Dedent();
        }
        Dedent();
    }

    public override void VisitField(Field node)
    {
        var mods = new List<string>();
        if (node.IsStatic) mods.Add("static");
        if (node.IsFinal) mods.Add("final");
        if (node.IsConst) mods.Add("const");
        var modStr = mods.Count > 0 ? string.Join(" ", mods) + " " : "";
        Line($"{modStr}{node.Name}: {node.Type}");
    }

    public override void VisitProcedure(Procedure node)
    {
        var mods = new List<string>();
        if (node.IsStatic) mods.Add("static");
        if (node.IsAbstract) mods.Add("abstract");
        if (node.IsExternal) mods.Add("external");
        var modStr = mods.Count > 0 ? string.Join(" ", mods) + " " : "";
        var kind = node.Kind.ToString().ToLowerInvariant();
        Line($"{modStr}{kind} {node.Name}");
        if (node.Function != null)
        {
            Indent();
            node.Function.Accept(this);
            Dedent();
        }
    }

    public override void VisitConstructor(Constructor node)
    {
        var mods = new List<string>();
        if (node.IsConst) mods.Add("const");
        if (node.IsSynthetic) mods.Add("synthetic");
        var modStr = mods.Count > 0 ? string.Join(" ", mods) + " " : "";
        Line($"{modStr}constructor {node.Name}");
    }

    public override void VisitFunctionNode(FunctionNode node)
    {
        var sb = new StringBuilder();
        sb.Append("(");
        for (int i = 0; i < node.PositionalParameters.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            var p = node.PositionalParameters[i];
            sb.Append($"{p.Type} {p.Name}");
        }
        for (int i = 0; i < node.NamedParameters.Count; i++)
        {
            if (node.PositionalParameters.Count > 0 || i > 0) sb.Append(", ");
            var p = node.NamedParameters[i];
            sb.Append($"{{{p.Type} {p.Name}}}");
        }
        sb.Append($") -> {node.ReturnType}");
        Line(sb.ToString());
    }

    public override void VisitTypedef(Typedef node)
    {
        Line($"typedef {node.Name} = {node.Type}");
    }

    public override void VisitTypeParameter(TypeParameter node)
    {
        var bound = node.Bound != null ? $" extends {node.Bound}" : "";
        Line($"TypeParameter {node.Name}{bound}");
    }

    // Types
    public override void VisitInterfaceType(InterfaceType node) => Write(node.ToString());
    public override void VisitFunctionType(FunctionType node) => Write(node.ToString());
    public override void VisitTypeParameterType(TypeParameterType node) => Write(node.ToString());
    public override void VisitDynamicType(DynamicType node) => Write("dynamic");
    public override void VisitVoidType(VoidType node) => Write("void");
    public override void VisitNeverType(NeverType node) => Write("Never");
    public override void VisitNullType(NullType node) => Write("Null");

    // Expressions
    public override void VisitIntLiteral(IntLiteral node) => Write(node.Value.ToString());
    public override void VisitDoubleLiteral(DoubleLiteral node) => Write(node.Value.ToString());
    public override void VisitBoolLiteral(BoolLiteral node) => Write(node.Value ? "true" : "false");
    public override void VisitStringLiteral(StringLiteral node) => Write($"\"{node.Value}\"");
    public override void VisitNullLiteral(NullLiteral node) => Write("null");
    public override void VisitSymbolLiteral(SymbolLiteral node) => Write($"#{node.Value}");
    public override void VisitThisExpression(ThisExpression node) => Write("this");
    public override void VisitRethrow(Rethrow node) => Write("rethrow");

    public override void VisitVariableGet(VariableGet node) => Write(node.Variable?.Name ?? "<var>");
    public override void VisitVariableSet(VariableSet node)
    {
        Write(node.Variable?.Name ?? "<var>");
        Write(" = ");
        node.Value.Accept(this);
    }

    public override void VisitPropertyGet(PropertyGet node)
    {
        node.Receiver.Accept(this);
        Write($".{node.Name}");
    }

    public override void VisitStaticGet(StaticGet node) => Write(node.Target?.Name ?? "<static>");
    public override void VisitStaticSet(StaticSet node)
    {
        Write(node.Target?.Name ?? "<static>");
        Write(" = ");
        node.Value.Accept(this);
    }

    public override void VisitStaticInvocation(StaticInvocation node)
    {
        Write(node.Target?.Name ?? "<static>");
        WriteArgs(node.Arguments);
    }

    public override void VisitConstructorInvocation(ConstructorInvocation node)
    {
        if (node.IsConst) Write("const ");
        Write(node.Target?.Name ?? "<ctor>");
        WriteArgs(node.Arguments);
    }

    public override void VisitMethodInvocation(MethodInvocation node)
    {
        node.Receiver.Accept(this);
        Write($".{node.Name}");
        WriteArgs(node.Arguments);
    }

    public override void VisitNot(Not node)
    {
        Write("!");
        node.Operand.Accept(this);
    }

    public override void VisitLogicalExpression(LogicalExpression node)
    {
        Write("(");
        node.Left.Accept(this);
        Write(node.Operator == LogicalOperator.And ? " && " : " || ");
        node.Right.Accept(this);
        Write(")");
    }

    public override void VisitConditionalExpression(ConditionalExpression node)
    {
        Write("(");
        node.Condition.Accept(this);
        Write(" ? ");
        node.Then.Accept(this);
        Write(" : ");
        node.Otherwise.Accept(this);
        Write(")");
    }

    public override void VisitIsExpression(IsExpression node)
    {
        node.Operand.Accept(this);
        Write(" is ");
        node.Type.Accept(this);
    }

    public override void VisitAsExpression(AsExpression node)
    {
        node.Operand.Accept(this);
        Write(" as ");
        node.Type.Accept(this);
    }

    public override void VisitThrow(Throw node)
    {
        Write("throw ");
        node.Expression.Accept(this);
    }

    public override void VisitAwaitExpression(AwaitExpression node)
    {
        Write("await ");
        node.Operand.Accept(this);
    }

    public override void VisitListLiteral(ListLiteral node)
    {
        if (node.IsConst) Write("const ");
        Write("[");
        for (int i = 0; i < node.Expressions.Count; i++)
        {
            if (i > 0) Write(", ");
            node.Expressions[i].Accept(this);
        }
        Write("]");
    }

    // Statements
    public override void VisitExpressionStatement(ExpressionStatement node)
    {
        WriteIndent();
        node.Expression.Accept(this);
        WriteLine(";");
    }

    public override void VisitBlock(Block node)
    {
        Line("{");
        Indent();
        foreach (var s in node.Statements) s.Accept(this);
        Dedent();
        Line("}");
    }

    public override void VisitReturnStatement(ReturnStatement node)
    {
        WriteIndent();
        Write("return");
        if (node.Expression != null)
        {
            Write(" ");
            node.Expression.Accept(this);
        }
        WriteLine(";");
    }

    public override void VisitIfStatement(IfStatement node)
    {
        WriteIndent();
        Write("if (");
        node.Condition.Accept(this);
        WriteLine(")");
        Indent();
        node.Then.Accept(this);
        Dedent();
        if (node.Otherwise != null)
        {
            Line("else");
            Indent();
            node.Otherwise.Accept(this);
            Dedent();
        }
    }

    public override void VisitWhileStatement(WhileStatement node)
    {
        WriteIndent();
        Write("while (");
        node.Condition.Accept(this);
        WriteLine(")");
        Indent();
        node.Body.Accept(this);
        Dedent();
    }

    public override void VisitForStatement(ForStatement node)
    {
        WriteIndent();
        Write("for (...) ");
        WriteLine();
        Indent();
        node.Body.Accept(this);
        Dedent();
    }

    public override void VisitTryCatch(TryCatch node)
    {
        Line("try");
        Indent();
        node.Body.Accept(this);
        Dedent();
        foreach (var c in node.Catches)
            c.Accept(this);
    }

    public override void VisitCatch(Catch node)
    {
        Line("catch");
        Indent();
        node.Body.Accept(this);
        Dedent();
    }

    public override void VisitVariableDeclaration(VariableDeclaration node)
    {
        var mods = new List<string>();
        if (node.IsFinal) mods.Add("final");
        if (node.IsConst) mods.Add("const");
        var modStr = mods.Count > 0 ? string.Join(" ", mods) + " " : "";
        Line($"{modStr}var {node.Name}: {node.Type}");
    }

    // Constants
    public override void VisitNullConstant(NullConstant node) => Write("null");
    public override void VisitBoolConstant(BoolConstant node) => Write(node.Value ? "true" : "false");
    public override void VisitIntConstant(IntConstant node) => Write(node.Value.ToString());
    public override void VisitDoubleConstant(DoubleConstant node) => Write(node.Value.ToString());
    public override void VisitStringConstant(StringConstant node) => Write($"\"{node.Value}\"");
    public override void VisitSymbolConstant(SymbolConstant node) => Write($"#{node.Value}");

    public override void VisitInstanceConstant(InstanceConstant node)
        => Write($"const {node.Class?.Name ?? "<class>"}(...)");

    public override void VisitListConstant(ListConstant node)
    {
        Write("const [");
        for (int i = 0; i < node.Entries.Count; i++)
        {
            if (i > 0) Write(", ");
            node.Entries[i].Accept(this);
        }
        Write("]");
    }

    // Initializers
    public override void VisitFieldInitializer(FieldInitializer node)
    {
        WriteIndent();
        Write(node.Field?.Name ?? "<field>");
        Write(" = ");
        node.Value.Accept(this);
        WriteLine();
    }

    public override void VisitSuperInitializer(SuperInitializer node)
    {
        WriteIndent();
        Write("super");
        WriteArgs(node.Arguments);
        WriteLine();
    }

    private void WriteArgs(Arguments args)
    {
        Write("(");
        var first = true;
        foreach (var p in args.Positional)
        {
            if (!first) Write(", ");
            first = false;
            p.Accept(this);
        }
        foreach (var n in args.Named)
        {
            if (!first) Write(", ");
            first = false;
            Write($"{n.Name}: ");
            n.Value.Accept(this);
        }
        Write(")");
    }
}
