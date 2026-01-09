// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// A visitor that recursively visits all nodes in the tree.
/// Override specific Visit methods to handle nodes of interest.
/// </summary>
public class RecursiveVisitor : TreeVisitor
{
    #region Component and Library

    public override void VisitComponent(Component node)
    {
        foreach (var library in node.Libraries)
            library.Accept(this);
    }

    public override void VisitLibrary(Library node)
    {
        foreach (var annotation in node.Annotations)
            annotation.Accept(this);
        foreach (var typedef in node.Typedefs)
            typedef.Accept(this);
        foreach (var cls in node.Classes)
            cls.Accept(this);
        foreach (var extension in node.Extensions)
            extension.Accept(this);
        foreach (var procedure in node.Procedures)
            procedure.Accept(this);
        foreach (var field in node.Fields)
            field.Accept(this);
    }

    #endregion

    #region Class and Members

    public override void VisitClass(Class node)
    {
        foreach (var annotation in node.Annotations)
            annotation.Accept(this);
        foreach (var typeParam in node.TypeParameters)
            typeParam.Accept(this);
        node.SuperType?.Accept(this);
        node.MixedInType?.Accept(this);
        foreach (var impl in node.ImplementedTypes)
            impl.Accept(this);
        foreach (var field in node.Fields)
            field.Accept(this);
        foreach (var constructor in node.Constructors)
            constructor.Accept(this);
        foreach (var procedure in node.Procedures)
            procedure.Accept(this);
        foreach (var factory in node.RedirectingFactories)
            factory.Accept(this);
    }

    public override void VisitMixin(Mixin node)
    {
        foreach (var typeParam in node.TypeParameters)
            typeParam.Accept(this);
        foreach (var constraint in node.OnTypes)
            constraint.Accept(this);
        foreach (var impl in node.ImplementedTypes)
            impl.Accept(this);
        foreach (var field in node.Fields)
            field.Accept(this);
        foreach (var procedure in node.Procedures)
            procedure.Accept(this);
    }

    public override void VisitExtension(Extension node)
    {
        foreach (var typeParam in node.TypeParameters)
            typeParam.Accept(this);
        node.OnType?.Accept(this);
        // Extension members are descriptors, not visited directly
    }

    public override void VisitField(Field node)
    {
        node.Type.Accept(this);
        node.Initializer?.Accept(this);
    }

    public override void VisitProcedure(Procedure node)
    {
        node.Function?.Accept(this);
    }

    public override void VisitConstructor(Constructor node)
    {
        node.Function?.Accept(this);
        foreach (var initializer in node.Initializers)
            initializer.Accept(this);
    }

    public override void VisitRedirectingFactory(RedirectingFactory node)
    {
        node.Function?.Accept(this);
    }

    public override void VisitTypedef(Typedef node)
    {
        foreach (var typeParam in node.TypeParameters)
            typeParam.Accept(this);
        node.Type?.Accept(this);
    }

    public override void VisitFunctionNode(FunctionNode node)
    {
        foreach (var typeParam in node.TypeParameters)
            typeParam.Accept(this);
        foreach (var param in node.PositionalParameters)
            param.Accept(this);
        foreach (var param in node.NamedParameters)
            param.Accept(this);
        node.ReturnType.Accept(this);
        node.Body?.Accept(this);
    }

    public override void VisitTypeParameter(TypeParameter node)
    {
        node.Bound?.Accept(this);
        node.DefaultType?.Accept(this);
    }

    #endregion

    #region Initializers

    public override void VisitFieldInitializer(FieldInitializer node)
    {
        node.Value.Accept(this);
    }

    public override void VisitSuperInitializer(SuperInitializer node)
    {
        node.Arguments.Accept(this);
    }

    public override void VisitRedirectingInitializer(RedirectingInitializer node)
    {
        node.Arguments.Accept(this);
    }

    public override void VisitLocalInitializer(LocalInitializer node)
    {
        node.Variable.Accept(this);
    }

    public override void VisitAssertInitializer(AssertInitializer node)
    {
        node.Statement.Accept(this);
    }

    #endregion

    #region Expressions - Literals

    public override void VisitListLiteral(ListLiteral node)
    {
        node.TypeArgument.Accept(this);
        foreach (var expr in node.Expressions)
            expr.Accept(this);
    }

    public override void VisitSetLiteral(SetLiteral node)
    {
        node.TypeArgument.Accept(this);
        foreach (var expr in node.Expressions)
            expr.Accept(this);
    }

    public override void VisitMapLiteral(MapLiteral node)
    {
        node.KeyType.Accept(this);
        node.ValueType.Accept(this);
        foreach (var entry in node.Entries)
            entry.Accept(this);
    }

    public override void VisitMapLiteralEntry(MapLiteralEntry node)
    {
        node.Key.Accept(this);
        node.Value.Accept(this);
    }

    public override void VisitRecordLiteral(RecordLiteral node)
    {
        foreach (var expr in node.Positional)
            expr.Accept(this);
        foreach (var named in node.Named)
            named.Accept(this);
        node.RecordType?.Accept(this);
    }

    #endregion

    #region Expressions - Variable and Member Access

    public override void VisitVariableGet(VariableGet node)
    {
        node.PromotedType?.Accept(this);
    }

    public override void VisitVariableSet(VariableSet node)
    {
        node.Value.Accept(this);
    }

    public override void VisitPropertyGet(PropertyGet node)
    {
        node.Receiver.Accept(this);
    }

    public override void VisitPropertySet(PropertySet node)
    {
        node.Receiver.Accept(this);
        node.Value.Accept(this);
    }

    public override void VisitInstanceGet(InstanceGet node)
    {
        node.Receiver.Accept(this);
        node.ResultType.Accept(this);
    }

    public override void VisitInstanceSet(InstanceSet node)
    {
        node.Receiver.Accept(this);
        node.Value.Accept(this);
    }

    public override void VisitDynamicGet(DynamicGet node)
    {
        node.Receiver.Accept(this);
    }

    public override void VisitDynamicSet(DynamicSet node)
    {
        node.Receiver.Accept(this);
        node.Value.Accept(this);
    }

    public override void VisitSuperPropertySet(SuperPropertySet node)
    {
        node.Value.Accept(this);
    }

    public override void VisitStaticSet(StaticSet node)
    {
        node.Value.Accept(this);
    }

    #endregion

    #region Expressions - Invocations

    public override void VisitMethodInvocation(MethodInvocation node)
    {
        node.Receiver.Accept(this);
        node.Arguments.Accept(this);
    }

    public override void VisitInstanceInvocation(InstanceInvocation node)
    {
        node.Receiver.Accept(this);
        node.Arguments.Accept(this);
        node.FunctionType.Accept(this);
    }

    public override void VisitDynamicInvocation(DynamicInvocation node)
    {
        node.Receiver.Accept(this);
        node.Arguments.Accept(this);
    }

    public override void VisitFunctionInvocation(FunctionInvocation node)
    {
        node.Receiver.Accept(this);
        node.Arguments.Accept(this);
        node.FunctionType?.Accept(this);
    }

    public override void VisitLocalFunctionInvocation(LocalFunctionInvocation node)
    {
        node.Arguments.Accept(this);
        node.FunctionType.Accept(this);
    }

    public override void VisitSuperMethodInvocation(SuperMethodInvocation node)
    {
        node.Arguments.Accept(this);
    }

    public override void VisitStaticInvocation(StaticInvocation node)
    {
        node.Arguments.Accept(this);
    }

    public override void VisitConstructorInvocation(ConstructorInvocation node)
    {
        node.Arguments.Accept(this);
    }

    public override void VisitArguments(Arguments node)
    {
        foreach (var type in node.Types)
            type.Accept(this);
        foreach (var arg in node.Positional)
            arg.Accept(this);
        foreach (var named in node.Named)
            named.Accept(this);
    }

    public override void VisitNamedExpression(NamedExpression node)
    {
        node.Value.Accept(this);
    }

    #endregion

    #region Expressions - Other

    public override void VisitConditionalExpression(ConditionalExpression node)
    {
        node.Condition.Accept(this);
        node.Then.Accept(this);
        node.Otherwise.Accept(this);
    }

    public override void VisitLogicalExpression(LogicalExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
    }

    public override void VisitNot(Not node)
    {
        node.Operand.Accept(this);
    }

    public override void VisitStringConcatenation(StringConcatenation node)
    {
        foreach (var expr in node.Expressions)
            expr.Accept(this);
    }

    public override void VisitIsExpression(IsExpression node)
    {
        node.Operand.Accept(this);
        node.Type.Accept(this);
    }

    public override void VisitAsExpression(AsExpression node)
    {
        node.Operand.Accept(this);
        node.Type.Accept(this);
    }

    public override void VisitThrow(Throw node)
    {
        node.Expression.Accept(this);
    }

    public override void VisitAwaitExpression(AwaitExpression node)
    {
        node.Operand.Accept(this);
    }

    public override void VisitTypeLiteral(TypeLiteral node)
    {
        node.Type.Accept(this);
    }

    public override void VisitFunctionExpression(FunctionExpression node)
    {
        node.Function.Accept(this);
    }

    public override void VisitConstantExpression(ConstantExpression node)
    {
        node.Constant.Accept(this);
    }

    public override void VisitLet(Let node)
    {
        node.Variable.Accept(this);
        node.Body.Accept(this);
    }

    public override void VisitBlockExpression(BlockExpression node)
    {
        foreach (var stmt in node.Body)
            stmt.Accept(this);
        node.Value.Accept(this);
    }

    public override void VisitInstantiation(Instantiation node)
    {
        node.Expression.Accept(this);
        foreach (var typeArg in node.TypeArguments)
            typeArg.Accept(this);
    }

    public override void VisitNullCheck(NullCheck node)
    {
        node.Operand.Accept(this);
    }

    public override void VisitFileUriExpression(FileUriExpression node)
    {
        node.Expression.Accept(this);
    }

    public override void VisitEqualsNull(EqualsNull node)
    {
        node.Expression.Accept(this);
    }

    public override void VisitEqualsCall(EqualsCall node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
        node.FunctionType?.Accept(this);
    }

    #endregion

    #region Statements

    public override void VisitExpressionStatement(ExpressionStatement node)
    {
        node.Expression.Accept(this);
    }

    public override void VisitBlock(Block node)
    {
        foreach (var stmt in node.Statements)
            stmt.Accept(this);
    }

    public override void VisitAssertStatement(AssertStatement node)
    {
        node.Condition.Accept(this);
        node.Message?.Accept(this);
    }

    public override void VisitLabeledStatement(LabeledStatement node)
    {
        node.Body.Accept(this);
    }

    public override void VisitWhileStatement(WhileStatement node)
    {
        node.Condition.Accept(this);
        node.Body.Accept(this);
    }

    public override void VisitDoStatement(DoStatement node)
    {
        node.Body.Accept(this);
        node.Condition.Accept(this);
    }

    public override void VisitForStatement(ForStatement node)
    {
        foreach (var variable in node.Variables)
            variable.Accept(this);
        node.Condition?.Accept(this);
        foreach (var update in node.Updates)
            update.Accept(this);
        node.Body.Accept(this);
    }

    public override void VisitForInStatement(ForInStatement node)
    {
        node.Variable.Accept(this);
        node.Iterable.Accept(this);
        node.Body.Accept(this);
    }

    public override void VisitSwitchStatement(SwitchStatement node)
    {
        node.Expression.Accept(this);
        foreach (var switchCase in node.Cases)
            switchCase.Accept(this);
    }

    public override void VisitSwitchCase(SwitchCase node)
    {
        foreach (var expr in node.Expressions)
            expr.Accept(this);
        node.Body.Accept(this);
    }

    public override void VisitIfStatement(IfStatement node)
    {
        node.Condition.Accept(this);
        node.Then.Accept(this);
        node.Otherwise?.Accept(this);
    }

    public override void VisitReturnStatement(ReturnStatement node)
    {
        node.Expression?.Accept(this);
    }

    public override void VisitTryCatch(TryCatch node)
    {
        node.Body.Accept(this);
        foreach (var catchClause in node.Catches)
            catchClause.Accept(this);
    }

    public override void VisitTryFinally(TryFinally node)
    {
        node.Body.Accept(this);
        node.Finalizer.Accept(this);
    }

    public override void VisitCatch(Catch node)
    {
        node.Guard?.Accept(this);
        node.Exception?.Accept(this);
        node.StackTrace?.Accept(this);
        node.Body.Accept(this);
    }

    public override void VisitYieldStatement(YieldStatement node)
    {
        node.Expression.Accept(this);
    }

    public override void VisitVariableDeclaration(VariableDeclaration node)
    {
        node.Type?.Accept(this);
        node.Initializer?.Accept(this);
    }

    public override void VisitFunctionDeclaration(FunctionDeclaration node)
    {
        node.Variable.Accept(this);
        node.Function.Accept(this);
    }

    public override void VisitAssertBlock(AssertBlock node)
    {
        foreach (var stmt in node.Statements)
            stmt.Accept(this);
    }

    #endregion

    #region Types

    public override void VisitInterfaceType(InterfaceType node)
    {
        foreach (var typeArg in node.TypeArguments)
            typeArg.Accept(this);
    }

    public override void VisitFunctionType(FunctionType node)
    {
        foreach (var typeParam in node.TypeParameters)
            typeParam.Accept(this);
        foreach (var param in node.PositionalParameters)
            param.Accept(this);
        foreach (var named in node.NamedParameters)
            named.Type.Accept(this);
        node.ReturnType.Accept(this);
    }

    public override void VisitTypeParameterType(TypeParameterType node)
    {
        // Parameter reference - no children to visit
    }

    public override void VisitTypedefType(TypedefType node)
    {
        foreach (var typeArg in node.TypeArguments)
            typeArg.Accept(this);
    }

    public override void VisitRecordType(RecordType node)
    {
        foreach (var positional in node.Positional)
            positional.Accept(this);
        foreach (var named in node.Named)
            named.Type.Accept(this);
    }

    public override void VisitFutureOrType(FutureOrType node)
    {
        node.TypeArgument.Accept(this);
    }

    public override void VisitExtensionType(ExtensionType node)
    {
        foreach (var typeArg in node.TypeArguments)
            typeArg.Accept(this);
    }

    #endregion

    #region Constants

    public override void VisitListConstant(ListConstant node)
    {
        node.TypeArgument.Accept(this);
        foreach (var entry in node.Entries)
            entry.Accept(this);
    }

    public override void VisitSetConstant(SetConstant node)
    {
        node.TypeArgument.Accept(this);
        foreach (var entry in node.Entries)
            entry.Accept(this);
    }

    public override void VisitMapConstant(MapConstant node)
    {
        node.KeyType.Accept(this);
        node.ValueType.Accept(this);
        foreach (var entry in node.Entries)
        {
            entry.Key.Accept(this);
            entry.Value.Accept(this);
        }
    }

    public override void VisitRecordConstant(RecordConstant node)
    {
        foreach (var positional in node.Positional)
            positional.Accept(this);
        foreach (var (_, value) in node.Named)
            value.Accept(this);
        node.RecordType.Accept(this);
    }

    public override void VisitInstanceConstant(InstanceConstant node)
    {
        foreach (var typeArg in node.TypeArguments)
            typeArg.Accept(this);
        foreach (var (_, value) in node.FieldValues)
            value.Accept(this);
    }

    public override void VisitInstantiationConstant(InstantiationConstant node)
    {
        node.TearOffConstant.Accept(this);
        foreach (var typeArg in node.TypeArguments)
            typeArg.Accept(this);
    }

    public override void VisitTypeLiteralConstant(TypeLiteralConstant node)
    {
        node.Value.Accept(this);
    }

    public override void VisitUnevaluatedConstant(UnevaluatedConstant node)
    {
        node.Expression.Accept(this);
    }

    #endregion
}
