// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Base class for transforming AST nodes in-place.
/// Override specific Transform methods to modify nodes.
/// Returns the transformed node (or a replacement).
/// </summary>
public abstract class Transformer : TreeVisitor<Node>
{
    #region Helpers

    /// <summary>
    /// Transform a list of nodes in-place.
    /// </summary>
    protected void TransformList<T>(List<T> list) where T : Node
    {
        for (int i = 0; i < list.Count; i++)
        {
            var transformed = list[i].Accept(this);
            if (transformed is T typedNode)
            {
                list[i] = typedNode;
            }
        }
    }

    /// <summary>
    /// Transform a nullable node.
    /// </summary>
    protected T? TransformNullable<T>(T? node) where T : Node
    {
        if (node == null) return null;
        return node.Accept(this) as T;
    }

    /// <summary>
    /// Transform a required node.
    /// </summary>
    protected T Transform<T>(T node) where T : Node
    {
        return (T)node.Accept(this);
    }

    #endregion

    #region Component and Library

    public new virtual Component VisitComponent(Component node)
    {
        TransformList(node.Libraries);
        return node;
    }

    public override Node VisitLibrary(Library node)
    {
        TransformList(node.Annotations);
        TransformList(node.Typedefs);
        TransformList(node.Classes);
        TransformList(node.Extensions);
        TransformList(node.Procedures);
        TransformList(node.Fields);
        return node;
    }

    #endregion

    #region Class and Members

    public override Node VisitClass(Class node)
    {
        TransformList(node.Annotations);
        TransformList(node.TypeParameters);
        node.SuperType = TransformNullable(node.SuperType);
        node.MixedInType = TransformNullable(node.MixedInType);
        TransformList(node.ImplementedTypes);
        TransformList(node.Fields);
        TransformList(node.Constructors);
        TransformList(node.Procedures);
        TransformList(node.RedirectingFactories);
        return node;
    }

    public override Node VisitMixin(Mixin node)
    {
        TransformList(node.TypeParameters);
        TransformList(node.OnTypes);
        TransformList(node.ImplementedTypes);
        TransformList(node.Fields);
        TransformList(node.Procedures);
        return node;
    }

    public override Node VisitExtension(Extension node)
    {
        TransformList(node.TypeParameters);
        node.OnType = TransformNullable(node.OnType);
        // Extension members are descriptors, not transformed directly
        return node;
    }

    public override Node VisitField(Field node)
    {
        node.Type = Transform(node.Type);
        node.Initializer = TransformNullable(node.Initializer);
        return node;
    }

    public override Node VisitProcedure(Procedure node)
    {
        node.Function = TransformNullable(node.Function);
        return node;
    }

    public override Node VisitConstructor(Constructor node)
    {
        node.Function = TransformNullable(node.Function);
        TransformList(node.Initializers);
        return node;
    }

    public override Node VisitRedirectingFactory(RedirectingFactory node)
    {
        node.Function = TransformNullable(node.Function);
        return node;
    }

    public override Node VisitTypedef(Typedef node)
    {
        TransformList(node.TypeParameters);
        node.Type = TransformNullable(node.Type);
        return node;
    }

    public override Node VisitFunctionNode(FunctionNode node)
    {
        TransformList(node.TypeParameters);
        TransformList(node.PositionalParameters);
        TransformList(node.NamedParameters);
        node.ReturnType = Transform(node.ReturnType);
        node.Body = TransformNullable(node.Body);
        return node;
    }

    public override Node VisitTypeParameter(TypeParameter node)
    {
        node.Bound = TransformNullable(node.Bound);
        node.DefaultType = TransformNullable(node.DefaultType);
        return node;
    }

    #endregion

    #region Initializers

    public override Node VisitFieldInitializer(FieldInitializer node)
    {
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitSuperInitializer(SuperInitializer node)
    {
        node.Arguments = Transform(node.Arguments);
        return node;
    }

    public override Node VisitRedirectingInitializer(RedirectingInitializer node)
    {
        node.Arguments = Transform(node.Arguments);
        return node;
    }

    public override Node VisitLocalInitializer(LocalInitializer node)
    {
        node.Variable = Transform(node.Variable);
        return node;
    }

    public override Node VisitAssertInitializer(AssertInitializer node)
    {
        node.Statement = Transform(node.Statement) as AssertStatement ?? node.Statement;
        return node;
    }

    #endregion

    #region Expressions - Literals

    public override Node VisitIntLiteral(IntLiteral node) => node;
    public override Node VisitDoubleLiteral(DoubleLiteral node) => node;
    public override Node VisitBoolLiteral(BoolLiteral node) => node;
    public override Node VisitStringLiteral(StringLiteral node) => node;
    public override Node VisitNullLiteral(NullLiteral node) => node;
    public override Node VisitSymbolLiteral(SymbolLiteral node) => node;

    public override Node VisitListLiteral(ListLiteral node)
    {
        node.TypeArgument = Transform(node.TypeArgument);
        TransformList(node.Expressions);
        return node;
    }

    public override Node VisitSetLiteral(SetLiteral node)
    {
        node.TypeArgument = Transform(node.TypeArgument);
        TransformList(node.Expressions);
        return node;
    }

    public override Node VisitMapLiteral(MapLiteral node)
    {
        node.KeyType = Transform(node.KeyType);
        node.ValueType = Transform(node.ValueType);
        TransformList(node.Entries);
        return node;
    }

    public override Node VisitMapLiteralEntry(MapLiteralEntry node)
    {
        node.Key = Transform(node.Key);
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitRecordLiteral(RecordLiteral node)
    {
        TransformList(node.Positional);
        TransformList(node.Named);
        node.RecordType = TransformNullable(node.RecordType);
        return node;
    }

    #endregion

    #region Expressions - Variable and Member Access

    public override Node VisitVariableGet(VariableGet node)
    {
        node.PromotedType = TransformNullable(node.PromotedType);
        return node;
    }

    public override Node VisitVariableSet(VariableSet node)
    {
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitPropertyGet(PropertyGet node)
    {
        node.Receiver = Transform(node.Receiver);
        return node;
    }

    public override Node VisitPropertySet(PropertySet node)
    {
        node.Receiver = Transform(node.Receiver);
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitInstanceGet(InstanceGet node)
    {
        node.Receiver = Transform(node.Receiver);
        node.ResultType = Transform(node.ResultType);
        return node;
    }

    public override Node VisitInstanceSet(InstanceSet node)
    {
        node.Receiver = Transform(node.Receiver);
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitDynamicGet(DynamicGet node)
    {
        node.Receiver = Transform(node.Receiver);
        return node;
    }

    public override Node VisitDynamicSet(DynamicSet node)
    {
        node.Receiver = Transform(node.Receiver);
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitSuperPropertyGet(SuperPropertyGet node) => node;

    public override Node VisitSuperPropertySet(SuperPropertySet node)
    {
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitStaticGet(StaticGet node) => node;

    public override Node VisitStaticSet(StaticSet node)
    {
        node.Value = Transform(node.Value);
        return node;
    }

    #endregion

    #region Expressions - Invocations

    public override Node VisitMethodInvocation(MethodInvocation node)
    {
        node.Receiver = Transform(node.Receiver);
        node.Arguments = Transform(node.Arguments);
        return node;
    }

    public override Node VisitInstanceInvocation(InstanceInvocation node)
    {
        node.Receiver = Transform(node.Receiver);
        node.Arguments = Transform(node.Arguments);
        node.FunctionType = Transform(node.FunctionType);
        return node;
    }

    public override Node VisitDynamicInvocation(DynamicInvocation node)
    {
        node.Receiver = Transform(node.Receiver);
        node.Arguments = Transform(node.Arguments);
        return node;
    }

    public override Node VisitFunctionInvocation(FunctionInvocation node)
    {
        node.Receiver = Transform(node.Receiver);
        node.Arguments = Transform(node.Arguments);
        node.FunctionType = TransformNullable(node.FunctionType);
        return node;
    }

    public override Node VisitLocalFunctionInvocation(LocalFunctionInvocation node)
    {
        node.Arguments = Transform(node.Arguments);
        node.FunctionType = Transform(node.FunctionType);
        return node;
    }

    public override Node VisitSuperMethodInvocation(SuperMethodInvocation node)
    {
        node.Arguments = Transform(node.Arguments);
        return node;
    }

    public override Node VisitStaticInvocation(StaticInvocation node)
    {
        node.Arguments = Transform(node.Arguments);
        return node;
    }

    public override Node VisitConstructorInvocation(ConstructorInvocation node)
    {
        node.Arguments = Transform(node.Arguments);
        return node;
    }

    public override Node VisitArguments(Arguments node)
    {
        TransformList(node.Types);
        TransformList(node.Positional);
        TransformList(node.Named);
        return node;
    }

    public override Node VisitNamedExpression(NamedExpression node)
    {
        node.Value = Transform(node.Value);
        return node;
    }

    #endregion

    #region Expressions - Other

    public override Node VisitConditionalExpression(ConditionalExpression node)
    {
        node.Condition = Transform(node.Condition);
        node.Then = Transform(node.Then);
        node.Otherwise = Transform(node.Otherwise);
        return node;
    }

    public override Node VisitLogicalExpression(LogicalExpression node)
    {
        node.Left = Transform(node.Left);
        node.Right = Transform(node.Right);
        return node;
    }

    public override Node VisitNot(Not node)
    {
        node.Operand = Transform(node.Operand);
        return node;
    }

    public override Node VisitStringConcatenation(StringConcatenation node)
    {
        TransformList(node.Expressions);
        return node;
    }

    public override Node VisitIsExpression(IsExpression node)
    {
        node.Operand = Transform(node.Operand);
        node.Type = Transform(node.Type);
        return node;
    }

    public override Node VisitAsExpression(AsExpression node)
    {
        node.Operand = Transform(node.Operand);
        node.Type = Transform(node.Type);
        return node;
    }

    public override Node VisitThrow(Throw node)
    {
        node.Expression = Transform(node.Expression);
        return node;
    }

    public override Node VisitThisExpression(ThisExpression node) => node;
    public override Node VisitRethrow(Rethrow node) => node;

    public override Node VisitAwaitExpression(AwaitExpression node)
    {
        node.Operand = Transform(node.Operand);
        return node;
    }

    public override Node VisitTypeLiteral(TypeLiteral node)
    {
        node.Type = Transform(node.Type);
        return node;
    }

    public override Node VisitFunctionExpression(FunctionExpression node)
    {
        node.Function = Transform(node.Function);
        return node;
    }

    public override Node VisitConstantExpression(ConstantExpression node)
    {
        node.Constant = Transform(node.Constant);
        return node;
    }

    public override Node VisitLet(Let node)
    {
        node.Variable = Transform(node.Variable);
        node.Body = Transform(node.Body);
        return node;
    }

    public override Node VisitBlockExpression(BlockExpression node)
    {
        TransformList(node.Body);
        node.Value = Transform(node.Value);
        return node;
    }

    public override Node VisitInstantiation(Instantiation node)
    {
        node.Expression = Transform(node.Expression);
        TransformList(node.TypeArguments);
        return node;
    }

    public override Node VisitNullCheck(NullCheck node)
    {
        node.Operand = Transform(node.Operand);
        return node;
    }

    public override Node VisitFileUriExpression(FileUriExpression node)
    {
        node.Expression = Transform(node.Expression);
        return node;
    }

    public override Node VisitCheckLibraryIsLoaded(CheckLibraryIsLoaded node) => node;
    public override Node VisitLoadLibrary(LoadLibrary node) => node;

    public override Node VisitEqualsNull(EqualsNull node)
    {
        node.Expression = Transform(node.Expression);
        return node;
    }

    public override Node VisitEqualsCall(EqualsCall node)
    {
        node.Left = Transform(node.Left);
        node.Right = Transform(node.Right);
        node.FunctionType = TransformNullable(node.FunctionType);
        return node;
    }

    #endregion

    #region Statements

    public override Node VisitExpressionStatement(ExpressionStatement node)
    {
        node.Expression = Transform(node.Expression);
        return node;
    }

    public override Node VisitBlock(Block node)
    {
        TransformList(node.Statements);
        return node;
    }

    public override Node VisitEmptyStatement(EmptyStatement node) => node;

    public override Node VisitAssertStatement(AssertStatement node)
    {
        node.Condition = Transform(node.Condition);
        node.Message = TransformNullable(node.Message);
        return node;
    }

    public override Node VisitLabeledStatement(LabeledStatement node)
    {
        node.Body = Transform(node.Body);
        return node;
    }

    public override Node VisitBreakStatement(BreakStatement node) => node;
    public override Node VisitContinueStatement(ContinueStatement node) => node;
    public override Node VisitContinueSwitchStatement(ContinueSwitchStatement node) => node;

    public override Node VisitWhileStatement(WhileStatement node)
    {
        node.Condition = Transform(node.Condition);
        node.Body = Transform(node.Body);
        return node;
    }

    public override Node VisitDoStatement(DoStatement node)
    {
        node.Body = Transform(node.Body);
        node.Condition = Transform(node.Condition);
        return node;
    }

    public override Node VisitForStatement(ForStatement node)
    {
        TransformList(node.Variables);
        node.Condition = TransformNullable(node.Condition);
        TransformList(node.Updates);
        node.Body = Transform(node.Body);
        return node;
    }

    public override Node VisitForInStatement(ForInStatement node)
    {
        node.Variable = Transform(node.Variable);
        node.Iterable = Transform(node.Iterable);
        node.Body = Transform(node.Body);
        return node;
    }

    public override Node VisitSwitchStatement(SwitchStatement node)
    {
        node.Expression = Transform(node.Expression);
        TransformList(node.Cases);
        return node;
    }

    public override Node VisitSwitchCase(SwitchCase node)
    {
        TransformList(node.Expressions);
        node.Body = Transform(node.Body);
        return node;
    }

    public override Node VisitIfStatement(IfStatement node)
    {
        node.Condition = Transform(node.Condition);
        node.Then = Transform(node.Then);
        node.Otherwise = TransformNullable(node.Otherwise);
        return node;
    }

    public override Node VisitReturnStatement(ReturnStatement node)
    {
        node.Expression = TransformNullable(node.Expression);
        return node;
    }

    public override Node VisitTryCatch(TryCatch node)
    {
        node.Body = Transform(node.Body);
        TransformList(node.Catches);
        return node;
    }

    public override Node VisitTryFinally(TryFinally node)
    {
        node.Body = Transform(node.Body);
        node.Finalizer = Transform(node.Finalizer);
        return node;
    }

    public override Node VisitCatch(Catch node)
    {
        node.Guard = TransformNullable(node.Guard);
        node.Exception = TransformNullable(node.Exception);
        node.StackTrace = TransformNullable(node.StackTrace);
        node.Body = Transform(node.Body);
        return node;
    }

    public override Node VisitYieldStatement(YieldStatement node)
    {
        node.Expression = Transform(node.Expression);
        return node;
    }

    public override Node VisitVariableDeclaration(VariableDeclaration node)
    {
        node.Type = TransformNullable(node.Type);
        node.Initializer = TransformNullable(node.Initializer);
        return node;
    }

    public override Node VisitFunctionDeclaration(FunctionDeclaration node)
    {
        node.Variable = Transform(node.Variable);
        node.Function = Transform(node.Function);
        return node;
    }

    public override Node VisitAssertBlock(AssertBlock node)
    {
        TransformList(node.Statements);
        return node;
    }

    #endregion

    #region Types

    public override Node VisitDynamicType(DynamicType node) => node;
    public override Node VisitVoidType(VoidType node) => node;
    public override Node VisitNeverType(NeverType node) => node;
    public override Node VisitNullType(NullType node) => node;

    public override Node VisitInterfaceType(InterfaceType node)
    {
        TransformList(node.TypeArguments);
        return node;
    }

    public override Node VisitFunctionType(FunctionType node)
    {
        TransformList(node.TypeParameters);
        TransformList(node.PositionalParameters);
        // NamedParameters are immutable NamedType records
        node.ReturnType = Transform(node.ReturnType);
        return node;
    }

    public override Node VisitTypeParameterType(TypeParameterType node) => node;

    public override Node VisitTypedefType(TypedefType node)
    {
        TransformList(node.TypeArguments);
        return node;
    }

    public override Node VisitRecordType(RecordType node)
    {
        TransformList(node.Positional);
        // Named are immutable NamedType records
        return node;
    }

    public override Node VisitFutureOrType(FutureOrType node)
    {
        // FutureOrType is immutable
        return node;
    }

    public override Node VisitExtensionType(ExtensionType node)
    {
        TransformList(node.TypeArguments);
        return node;
    }

    public override Node VisitInvalidType(InvalidType node) => node;

    #endregion

    #region Constants

    public override Node VisitNullConstant(NullConstant node) => node;
    public override Node VisitBoolConstant(BoolConstant node) => node;
    public override Node VisitIntConstant(IntConstant node) => node;
    public override Node VisitDoubleConstant(DoubleConstant node) => node;
    public override Node VisitStringConstant(StringConstant node) => node;
    public override Node VisitSymbolConstant(SymbolConstant node) => node;

    public override Node VisitListConstant(ListConstant node)
    {
        node.TypeArgument = Transform(node.TypeArgument);
        TransformList(node.Entries);
        return node;
    }

    public override Node VisitSetConstant(SetConstant node)
    {
        node.TypeArgument = Transform(node.TypeArgument);
        TransformList(node.Entries);
        return node;
    }

    public override Node VisitMapConstant(MapConstant node)
    {
        node.KeyType = Transform(node.KeyType);
        node.ValueType = Transform(node.ValueType);
        // Map entries are immutable
        return node;
    }

    public override Node VisitRecordConstant(RecordConstant node)
    {
        TransformList(node.Positional);
        node.RecordType = Transform(node.RecordType);
        return node;
    }

    public override Node VisitInstanceConstant(InstanceConstant node)
    {
        TransformList(node.TypeArguments);
        // Field values are immutable
        return node;
    }

    public override Node VisitTearOffConstant(TearOffConstant node) => node;
    public override Node VisitStaticTearOffConstant(StaticTearOffConstant node) => node;
    public override Node VisitConstructorTearOffConstant(ConstructorTearOffConstant node) => node;
    public override Node VisitRedirectingFactoryTearOffConstant(RedirectingFactoryTearOffConstant node) => node;

    public override Node VisitInstantiationConstant(InstantiationConstant node)
    {
        // Constant is immutable
        TransformList(node.TypeArguments);
        return node;
    }

    public override Node VisitTypeLiteralConstant(TypeLiteralConstant node) => node;

    public override Node VisitUnevaluatedConstant(UnevaluatedConstant node)
    {
        // Expression is immutable in constant
        return node;
    }

    #endregion
}
