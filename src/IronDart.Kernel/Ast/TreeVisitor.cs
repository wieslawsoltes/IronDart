// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Visitor base class for traversing Kernel AST.
/// </summary>
public abstract class TreeVisitor
{
    public virtual void DefaultNode(Node node) { }
    public virtual void DefaultComponent(Component node) { }

    // Component and Library
    public virtual void VisitComponent(Component node) => DefaultComponent(node);
    public virtual void VisitLibrary(Library node) => DefaultNode(node);

    // Class and Members
    public virtual void VisitClass(Class node) => DefaultNode(node);
    public virtual void VisitMixin(Mixin node) => DefaultNode(node);
    public virtual void VisitExtension(Extension node) => DefaultNode(node);
    public virtual void VisitField(Field node) => DefaultNode(node);
    public virtual void VisitProcedure(Procedure node) => DefaultNode(node);
    public virtual void VisitConstructor(Constructor node) => DefaultNode(node);
    public virtual void VisitRedirectingFactory(RedirectingFactory node) => DefaultNode(node);
    public virtual void VisitTypedef(Typedef node) => DefaultNode(node);
    public virtual void VisitFunctionNode(FunctionNode node) => DefaultNode(node);
    public virtual void VisitTypeParameter(TypeParameter node) => DefaultNode(node);

    // Initializers
    public virtual void VisitFieldInitializer(FieldInitializer node) => DefaultNode(node);
    public virtual void VisitSuperInitializer(SuperInitializer node) => DefaultNode(node);
    public virtual void VisitRedirectingInitializer(RedirectingInitializer node) => DefaultNode(node);
    public virtual void VisitLocalInitializer(LocalInitializer node) => DefaultNode(node);
    public virtual void VisitAssertInitializer(AssertInitializer node) => DefaultNode(node);

    // Expressions - Literals
    public virtual void VisitIntLiteral(IntLiteral node) => DefaultNode(node);
    public virtual void VisitDoubleLiteral(DoubleLiteral node) => DefaultNode(node);
    public virtual void VisitBoolLiteral(BoolLiteral node) => DefaultNode(node);
    public virtual void VisitStringLiteral(StringLiteral node) => DefaultNode(node);
    public virtual void VisitNullLiteral(NullLiteral node) => DefaultNode(node);
    public virtual void VisitSymbolLiteral(SymbolLiteral node) => DefaultNode(node);
    public virtual void VisitListLiteral(ListLiteral node) => DefaultNode(node);
    public virtual void VisitSetLiteral(SetLiteral node) => DefaultNode(node);
    public virtual void VisitMapLiteral(MapLiteral node) => DefaultNode(node);
    public virtual void VisitMapLiteralEntry(MapLiteralEntry node) => DefaultNode(node);
    public virtual void VisitRecordLiteral(RecordLiteral node) => DefaultNode(node);

    // Expressions - Variable and Member Access
    public virtual void VisitVariableGet(VariableGet node) => DefaultNode(node);
    public virtual void VisitVariableSet(VariableSet node) => DefaultNode(node);
    public virtual void VisitPropertyGet(PropertyGet node) => DefaultNode(node);
    public virtual void VisitPropertySet(PropertySet node) => DefaultNode(node);
    public virtual void VisitInstanceGet(InstanceGet node) => DefaultNode(node);
    public virtual void VisitInstanceSet(InstanceSet node) => DefaultNode(node);
    public virtual void VisitDynamicGet(DynamicGet node) => DefaultNode(node);
    public virtual void VisitDynamicSet(DynamicSet node) => DefaultNode(node);
    public virtual void VisitSuperPropertyGet(SuperPropertyGet node) => DefaultNode(node);
    public virtual void VisitSuperPropertySet(SuperPropertySet node) => DefaultNode(node);
    public virtual void VisitStaticGet(StaticGet node) => DefaultNode(node);
    public virtual void VisitStaticSet(StaticSet node) => DefaultNode(node);

    // Expressions - Invocations
    public virtual void VisitMethodInvocation(MethodInvocation node) => DefaultNode(node);
    public virtual void VisitInstanceInvocation(InstanceInvocation node) => DefaultNode(node);
    public virtual void VisitDynamicInvocation(DynamicInvocation node) => DefaultNode(node);
    public virtual void VisitFunctionInvocation(FunctionInvocation node) => DefaultNode(node);
    public virtual void VisitLocalFunctionInvocation(LocalFunctionInvocation node) => DefaultNode(node);
    public virtual void VisitSuperMethodInvocation(SuperMethodInvocation node) => DefaultNode(node);
    public virtual void VisitStaticInvocation(StaticInvocation node) => DefaultNode(node);
    public virtual void VisitConstructorInvocation(ConstructorInvocation node) => DefaultNode(node);
    public virtual void VisitArguments(Arguments node) => DefaultNode(node);
    public virtual void VisitNamedExpression(NamedExpression node) => DefaultNode(node);

    // Expressions - Other
    public virtual void VisitConditionalExpression(ConditionalExpression node) => DefaultNode(node);
    public virtual void VisitLogicalExpression(LogicalExpression node) => DefaultNode(node);
    public virtual void VisitNot(Not node) => DefaultNode(node);
    public virtual void VisitStringConcatenation(StringConcatenation node) => DefaultNode(node);
    public virtual void VisitIsExpression(IsExpression node) => DefaultNode(node);
    public virtual void VisitAsExpression(AsExpression node) => DefaultNode(node);
    public virtual void VisitThrow(Throw node) => DefaultNode(node);
    public virtual void VisitThisExpression(ThisExpression node) => DefaultNode(node);
    public virtual void VisitRethrow(Rethrow node) => DefaultNode(node);
    public virtual void VisitAwaitExpression(AwaitExpression node) => DefaultNode(node);
    public virtual void VisitTypeLiteral(TypeLiteral node) => DefaultNode(node);
    public virtual void VisitFunctionExpression(FunctionExpression node) => DefaultNode(node);
    public virtual void VisitConstantExpression(ConstantExpression node) => DefaultNode(node);
    public virtual void VisitLet(Let node) => DefaultNode(node);
    public virtual void VisitBlockExpression(BlockExpression node) => DefaultNode(node);
    public virtual void VisitInstantiation(Instantiation node) => DefaultNode(node);
    public virtual void VisitNullCheck(NullCheck node) => DefaultNode(node);
    public virtual void VisitFileUriExpression(FileUriExpression node) => DefaultNode(node);
    public virtual void VisitCheckLibraryIsLoaded(CheckLibraryIsLoaded node) => DefaultNode(node);
    public virtual void VisitLoadLibrary(LoadLibrary node) => DefaultNode(node);
    public virtual void VisitEqualsNull(EqualsNull node) => DefaultNode(node);
    public virtual void VisitEqualsCall(EqualsCall node) => DefaultNode(node);

    // Statements
    public virtual void VisitExpressionStatement(ExpressionStatement node) => DefaultNode(node);
    public virtual void VisitBlock(Block node) => DefaultNode(node);
    public virtual void VisitEmptyStatement(EmptyStatement node) => DefaultNode(node);
    public virtual void VisitAssertStatement(AssertStatement node) => DefaultNode(node);
    public virtual void VisitLabeledStatement(LabeledStatement node) => DefaultNode(node);
    public virtual void VisitBreakStatement(BreakStatement node) => DefaultNode(node);
    public virtual void VisitContinueStatement(ContinueStatement node) => DefaultNode(node);
    public virtual void VisitContinueSwitchStatement(ContinueSwitchStatement node) => DefaultNode(node);
    public virtual void VisitWhileStatement(WhileStatement node) => DefaultNode(node);
    public virtual void VisitDoStatement(DoStatement node) => DefaultNode(node);
    public virtual void VisitForStatement(ForStatement node) => DefaultNode(node);
    public virtual void VisitForInStatement(ForInStatement node) => DefaultNode(node);
    public virtual void VisitSwitchStatement(SwitchStatement node) => DefaultNode(node);
    public virtual void VisitSwitchCase(SwitchCase node) => DefaultNode(node);
    public virtual void VisitIfStatement(IfStatement node) => DefaultNode(node);
    public virtual void VisitReturnStatement(ReturnStatement node) => DefaultNode(node);
    public virtual void VisitTryCatch(TryCatch node) => DefaultNode(node);
    public virtual void VisitTryFinally(TryFinally node) => DefaultNode(node);
    public virtual void VisitCatch(Catch node) => DefaultNode(node);
    public virtual void VisitYieldStatement(YieldStatement node) => DefaultNode(node);
    public virtual void VisitVariableDeclaration(VariableDeclaration node) => DefaultNode(node);
    public virtual void VisitFunctionDeclaration(FunctionDeclaration node) => DefaultNode(node);
    public virtual void VisitAssertBlock(AssertBlock node) => DefaultNode(node);

    // Types
    public virtual void VisitDynamicType(DynamicType node) => DefaultNode(node);
    public virtual void VisitVoidType(VoidType node) => DefaultNode(node);
    public virtual void VisitNeverType(NeverType node) => DefaultNode(node);
    public virtual void VisitNullType(NullType node) => DefaultNode(node);
    public virtual void VisitInterfaceType(InterfaceType node) => DefaultNode(node);
    public virtual void VisitFunctionType(FunctionType node) => DefaultNode(node);
    public virtual void VisitTypeParameterType(TypeParameterType node) => DefaultNode(node);
    public virtual void VisitTypedefType(TypedefType node) => DefaultNode(node);
    public virtual void VisitRecordType(RecordType node) => DefaultNode(node);
    public virtual void VisitFutureOrType(FutureOrType node) => DefaultNode(node);
    public virtual void VisitExtensionType(ExtensionType node) => DefaultNode(node);
    public virtual void VisitInvalidType(InvalidType node) => DefaultNode(node);

    // Constants
    public virtual void VisitNullConstant(NullConstant node) => DefaultNode(node);
    public virtual void VisitBoolConstant(BoolConstant node) => DefaultNode(node);
    public virtual void VisitIntConstant(IntConstant node) => DefaultNode(node);
    public virtual void VisitDoubleConstant(DoubleConstant node) => DefaultNode(node);
    public virtual void VisitStringConstant(StringConstant node) => DefaultNode(node);
    public virtual void VisitSymbolConstant(SymbolConstant node) => DefaultNode(node);
    public virtual void VisitListConstant(ListConstant node) => DefaultNode(node);
    public virtual void VisitSetConstant(SetConstant node) => DefaultNode(node);
    public virtual void VisitMapConstant(MapConstant node) => DefaultNode(node);
    public virtual void VisitRecordConstant(RecordConstant node) => DefaultNode(node);
    public virtual void VisitInstanceConstant(InstanceConstant node) => DefaultNode(node);
    public virtual void VisitTearOffConstant(TearOffConstant node) => DefaultNode(node);
    public virtual void VisitStaticTearOffConstant(StaticTearOffConstant node) => DefaultNode(node);
    public virtual void VisitConstructorTearOffConstant(ConstructorTearOffConstant node) => DefaultNode(node);
    public virtual void VisitRedirectingFactoryTearOffConstant(RedirectingFactoryTearOffConstant node) => DefaultNode(node);
    public virtual void VisitInstantiationConstant(InstantiationConstant node) => DefaultNode(node);
    public virtual void VisitTypeLiteralConstant(TypeLiteralConstant node) => DefaultNode(node);
    public virtual void VisitUnevaluatedConstant(UnevaluatedConstant node) => DefaultNode(node);
}

/// <summary>
/// Visitor base class that returns a result.
/// </summary>
public abstract class TreeVisitor<T>
{
    public virtual T DefaultNode(Node node) => default!;
    public virtual T DefaultComponent(Component node) => default!;

    // Component and Library
    public virtual T VisitComponent(Component node) => DefaultComponent(node);
    public virtual T VisitLibrary(Library node) => DefaultNode(node);

    // Class and Members
    public virtual T VisitClass(Class node) => DefaultNode(node);
    public virtual T VisitMixin(Mixin node) => DefaultNode(node);
    public virtual T VisitExtension(Extension node) => DefaultNode(node);
    public virtual T VisitField(Field node) => DefaultNode(node);
    public virtual T VisitProcedure(Procedure node) => DefaultNode(node);
    public virtual T VisitConstructor(Constructor node) => DefaultNode(node);
    public virtual T VisitRedirectingFactory(RedirectingFactory node) => DefaultNode(node);
    public virtual T VisitTypedef(Typedef node) => DefaultNode(node);
    public virtual T VisitFunctionNode(FunctionNode node) => DefaultNode(node);
    public virtual T VisitTypeParameter(TypeParameter node) => DefaultNode(node);

    // Initializers
    public virtual T VisitFieldInitializer(FieldInitializer node) => DefaultNode(node);
    public virtual T VisitSuperInitializer(SuperInitializer node) => DefaultNode(node);
    public virtual T VisitRedirectingInitializer(RedirectingInitializer node) => DefaultNode(node);
    public virtual T VisitLocalInitializer(LocalInitializer node) => DefaultNode(node);
    public virtual T VisitAssertInitializer(AssertInitializer node) => DefaultNode(node);

    // Expressions - Literals
    public virtual T VisitIntLiteral(IntLiteral node) => DefaultNode(node);
    public virtual T VisitDoubleLiteral(DoubleLiteral node) => DefaultNode(node);
    public virtual T VisitBoolLiteral(BoolLiteral node) => DefaultNode(node);
    public virtual T VisitStringLiteral(StringLiteral node) => DefaultNode(node);
    public virtual T VisitNullLiteral(NullLiteral node) => DefaultNode(node);
    public virtual T VisitSymbolLiteral(SymbolLiteral node) => DefaultNode(node);
    public virtual T VisitListLiteral(ListLiteral node) => DefaultNode(node);
    public virtual T VisitSetLiteral(SetLiteral node) => DefaultNode(node);
    public virtual T VisitMapLiteral(MapLiteral node) => DefaultNode(node);
    public virtual T VisitMapLiteralEntry(MapLiteralEntry node) => DefaultNode(node);
    public virtual T VisitRecordLiteral(RecordLiteral node) => DefaultNode(node);

    // Expressions - Variable and Member Access
    public virtual T VisitVariableGet(VariableGet node) => DefaultNode(node);
    public virtual T VisitVariableSet(VariableSet node) => DefaultNode(node);
    public virtual T VisitPropertyGet(PropertyGet node) => DefaultNode(node);
    public virtual T VisitPropertySet(PropertySet node) => DefaultNode(node);
    public virtual T VisitInstanceGet(InstanceGet node) => DefaultNode(node);
    public virtual T VisitInstanceSet(InstanceSet node) => DefaultNode(node);
    public virtual T VisitDynamicGet(DynamicGet node) => DefaultNode(node);
    public virtual T VisitDynamicSet(DynamicSet node) => DefaultNode(node);
    public virtual T VisitSuperPropertyGet(SuperPropertyGet node) => DefaultNode(node);
    public virtual T VisitSuperPropertySet(SuperPropertySet node) => DefaultNode(node);
    public virtual T VisitStaticGet(StaticGet node) => DefaultNode(node);
    public virtual T VisitStaticSet(StaticSet node) => DefaultNode(node);

    // Expressions - Invocations
    public virtual T VisitMethodInvocation(MethodInvocation node) => DefaultNode(node);
    public virtual T VisitInstanceInvocation(InstanceInvocation node) => DefaultNode(node);
    public virtual T VisitDynamicInvocation(DynamicInvocation node) => DefaultNode(node);
    public virtual T VisitFunctionInvocation(FunctionInvocation node) => DefaultNode(node);
    public virtual T VisitLocalFunctionInvocation(LocalFunctionInvocation node) => DefaultNode(node);
    public virtual T VisitSuperMethodInvocation(SuperMethodInvocation node) => DefaultNode(node);
    public virtual T VisitStaticInvocation(StaticInvocation node) => DefaultNode(node);
    public virtual T VisitConstructorInvocation(ConstructorInvocation node) => DefaultNode(node);
    public virtual T VisitArguments(Arguments node) => DefaultNode(node);
    public virtual T VisitNamedExpression(NamedExpression node) => DefaultNode(node);

    // Expressions - Other
    public virtual T VisitConditionalExpression(ConditionalExpression node) => DefaultNode(node);
    public virtual T VisitLogicalExpression(LogicalExpression node) => DefaultNode(node);
    public virtual T VisitNot(Not node) => DefaultNode(node);
    public virtual T VisitStringConcatenation(StringConcatenation node) => DefaultNode(node);
    public virtual T VisitIsExpression(IsExpression node) => DefaultNode(node);
    public virtual T VisitAsExpression(AsExpression node) => DefaultNode(node);
    public virtual T VisitThrow(Throw node) => DefaultNode(node);
    public virtual T VisitThisExpression(ThisExpression node) => DefaultNode(node);
    public virtual T VisitRethrow(Rethrow node) => DefaultNode(node);
    public virtual T VisitAwaitExpression(AwaitExpression node) => DefaultNode(node);
    public virtual T VisitTypeLiteral(TypeLiteral node) => DefaultNode(node);
    public virtual T VisitFunctionExpression(FunctionExpression node) => DefaultNode(node);
    public virtual T VisitConstantExpression(ConstantExpression node) => DefaultNode(node);
    public virtual T VisitLet(Let node) => DefaultNode(node);
    public virtual T VisitBlockExpression(BlockExpression node) => DefaultNode(node);
    public virtual T VisitInstantiation(Instantiation node) => DefaultNode(node);
    public virtual T VisitNullCheck(NullCheck node) => DefaultNode(node);
    public virtual T VisitFileUriExpression(FileUriExpression node) => DefaultNode(node);
    public virtual T VisitCheckLibraryIsLoaded(CheckLibraryIsLoaded node) => DefaultNode(node);
    public virtual T VisitLoadLibrary(LoadLibrary node) => DefaultNode(node);
    public virtual T VisitEqualsNull(EqualsNull node) => DefaultNode(node);
    public virtual T VisitEqualsCall(EqualsCall node) => DefaultNode(node);

    // Statements
    public virtual T VisitExpressionStatement(ExpressionStatement node) => DefaultNode(node);
    public virtual T VisitBlock(Block node) => DefaultNode(node);
    public virtual T VisitEmptyStatement(EmptyStatement node) => DefaultNode(node);
    public virtual T VisitAssertStatement(AssertStatement node) => DefaultNode(node);
    public virtual T VisitLabeledStatement(LabeledStatement node) => DefaultNode(node);
    public virtual T VisitBreakStatement(BreakStatement node) => DefaultNode(node);
    public virtual T VisitContinueStatement(ContinueStatement node) => DefaultNode(node);
    public virtual T VisitContinueSwitchStatement(ContinueSwitchStatement node) => DefaultNode(node);
    public virtual T VisitWhileStatement(WhileStatement node) => DefaultNode(node);
    public virtual T VisitDoStatement(DoStatement node) => DefaultNode(node);
    public virtual T VisitForStatement(ForStatement node) => DefaultNode(node);
    public virtual T VisitForInStatement(ForInStatement node) => DefaultNode(node);
    public virtual T VisitSwitchStatement(SwitchStatement node) => DefaultNode(node);
    public virtual T VisitSwitchCase(SwitchCase node) => DefaultNode(node);
    public virtual T VisitIfStatement(IfStatement node) => DefaultNode(node);
    public virtual T VisitReturnStatement(ReturnStatement node) => DefaultNode(node);
    public virtual T VisitTryCatch(TryCatch node) => DefaultNode(node);
    public virtual T VisitTryFinally(TryFinally node) => DefaultNode(node);
    public virtual T VisitCatch(Catch node) => DefaultNode(node);
    public virtual T VisitYieldStatement(YieldStatement node) => DefaultNode(node);
    public virtual T VisitVariableDeclaration(VariableDeclaration node) => DefaultNode(node);
    public virtual T VisitFunctionDeclaration(FunctionDeclaration node) => DefaultNode(node);
    public virtual T VisitAssertBlock(AssertBlock node) => DefaultNode(node);

    // Types
    public virtual T VisitDynamicType(DynamicType node) => DefaultNode(node);
    public virtual T VisitVoidType(VoidType node) => DefaultNode(node);
    public virtual T VisitNeverType(NeverType node) => DefaultNode(node);
    public virtual T VisitNullType(NullType node) => DefaultNode(node);
    public virtual T VisitInterfaceType(InterfaceType node) => DefaultNode(node);
    public virtual T VisitFunctionType(FunctionType node) => DefaultNode(node);
    public virtual T VisitTypeParameterType(TypeParameterType node) => DefaultNode(node);
    public virtual T VisitTypedefType(TypedefType node) => DefaultNode(node);
    public virtual T VisitRecordType(RecordType node) => DefaultNode(node);
    public virtual T VisitFutureOrType(FutureOrType node) => DefaultNode(node);
    public virtual T VisitExtensionType(ExtensionType node) => DefaultNode(node);
    public virtual T VisitInvalidType(InvalidType node) => DefaultNode(node);

    // Constants
    public virtual T VisitNullConstant(NullConstant node) => DefaultNode(node);
    public virtual T VisitBoolConstant(BoolConstant node) => DefaultNode(node);
    public virtual T VisitIntConstant(IntConstant node) => DefaultNode(node);
    public virtual T VisitDoubleConstant(DoubleConstant node) => DefaultNode(node);
    public virtual T VisitStringConstant(StringConstant node) => DefaultNode(node);
    public virtual T VisitSymbolConstant(SymbolConstant node) => DefaultNode(node);
    public virtual T VisitListConstant(ListConstant node) => DefaultNode(node);
    public virtual T VisitSetConstant(SetConstant node) => DefaultNode(node);
    public virtual T VisitMapConstant(MapConstant node) => DefaultNode(node);
    public virtual T VisitRecordConstant(RecordConstant node) => DefaultNode(node);
    public virtual T VisitInstanceConstant(InstanceConstant node) => DefaultNode(node);
    public virtual T VisitTearOffConstant(TearOffConstant node) => DefaultNode(node);
    public virtual T VisitStaticTearOffConstant(StaticTearOffConstant node) => DefaultNode(node);
    public virtual T VisitConstructorTearOffConstant(ConstructorTearOffConstant node) => DefaultNode(node);
    public virtual T VisitRedirectingFactoryTearOffConstant(RedirectingFactoryTearOffConstant node) => DefaultNode(node);
    public virtual T VisitInstantiationConstant(InstantiationConstant node) => DefaultNode(node);
    public virtual T VisitTypeLiteralConstant(TypeLiteralConstant node) => DefaultNode(node);
    public virtual T VisitUnevaluatedConstant(UnevaluatedConstant node) => DefaultNode(node);
}
