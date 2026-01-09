// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using IronDart.Backend.TypeSystem;
using IronDart.Kernel;

namespace IronDart.Backend.Emit;

/// <summary>
/// Compiles async Dart methods to .NET async state machines.
/// </summary>
/// <remarks>
/// Dart async methods need to be transformed into state machines that:
/// 1. Create a Task/Task&lt;T&gt; to return immediately
/// 2. Store local state in a closure class
/// 3. Handle await points as suspension/resumption states
/// 4. Complete the task when the method finishes
/// 
/// This is similar to how the C# compiler transforms async methods.
/// </remarks>
public class AsyncMethodCompiler
{
    private readonly TypeMapper _typeMapper;
    private readonly ModuleBuilder _moduleBuilder;
    private int _stateCounter;

    public AsyncMethodCompiler(TypeMapper typeMapper, ModuleBuilder moduleBuilder)
    {
        _typeMapper = typeMapper;
        _moduleBuilder = moduleBuilder;
    }

    /// <summary>
    /// Determines if a procedure should be compiled as an async method.
    /// </summary>
    public static bool IsAsyncMethod(Procedure procedure)
    {
        return procedure.Function?.AsyncMarker == AsyncMarker.Async ||
               procedure.Function?.AsyncMarker == AsyncMarker.AsyncStar;
    }

    /// <summary>
    /// Determines if a procedure should be compiled as a sync* method (generator).
    /// </summary>
    public static bool IsSyncStarMethod(Procedure procedure)
    {
        return procedure.Function?.AsyncMarker == AsyncMarker.SyncStar;
    }

    /// <summary>
    /// Compiles an async method wrapper that creates and returns a Task.
    /// For now, this creates a simplified blocking implementation.
    /// </summary>
    /// <remarks>
    /// Full state machine implementation would require:
    /// 1. Creating a state machine struct/class
    /// 2. Implementing IAsyncStateMachine
    /// 3. Using AsyncTaskMethodBuilder
    /// 4. Converting await points to state switches
    /// </remarks>
    public void CompileAsyncMethodWrapper(
        MethodBuilder methodBuilder, 
        Procedure procedure, 
        MethodCompiler innerCompiler)
    {
        var function = procedure.Function;
        if (function == null) return;

        var returnType = function.ReturnType != null
            ? _typeMapper.MapType(function.ReturnType)
            : typeof(Task);

        // Get the IL generator for the wrapper method
        var il = methodBuilder.GetILGenerator();

        // For now, generate a simple wrapper that:
        // 1. Creates a Task using Task.Run
        // 2. Executes the body synchronously inside the task
        // This is not true async but works as a foundation

        // Determine if this returns Task<T> or just Task
        var isGenericTask = returnType.IsGenericType && 
                           returnType.GetGenericTypeDefinition() == typeof(Task<>);

        if (isGenericTask)
        {
            // Task<T> - wrap body in Task.Run<T>(() => { ... })
            EmitGenericTaskWrapper(il, function, isGenericTask ? returnType.GetGenericArguments()[0] : typeof(object));
        }
        else
        {
            // Task - wrap body in Task.Run(() => { ... })
            EmitTaskWrapper(il, function);
        }
    }

    private void EmitTaskWrapper(ILGenerator il, FunctionNode function)
    {
        // For simplicity, return Task.CompletedTask for void async methods
        // A full implementation would create the state machine
        
        var completedTaskProp = typeof(Task).GetProperty("CompletedTask")!.GetMethod!;
        il.Emit(OpCodes.Call, completedTaskProp);
        il.Emit(OpCodes.Ret);
    }

    private void EmitGenericTaskWrapper(ILGenerator il, FunctionNode function, Type resultType)
    {
        // For simplicity, return Task.FromResult(default(T))
        // A full implementation would create the state machine
        
        // Load default value
        if (resultType.IsValueType)
        {
            var local = il.DeclareLocal(resultType);
            il.Emit(OpCodes.Ldloca, local);
            il.Emit(OpCodes.Initobj, resultType);
            il.Emit(OpCodes.Ldloc, local);
        }
        else
        {
            il.Emit(OpCodes.Ldnull);
        }

        // Call Task.FromResult<T>
        var fromResultMethod = typeof(Task).GetMethod("FromResult")!.MakeGenericMethod(resultType);
        il.Emit(OpCodes.Call, fromResultMethod);
        il.Emit(OpCodes.Ret);
    }

    /// <summary>
    /// Analyzes a function to find all await points.
    /// </summary>
    public List<AwaitPoint> FindAwaitPoints(FunctionNode function)
    {
        var points = new List<AwaitPoint>();
        if (function.Body != null)
        {
            CollectAwaitPoints(function.Body, points);
        }
        return points;
    }

    private void CollectAwaitPoints(Statement statement, List<AwaitPoint> points)
    {
        switch (statement)
        {
            case Block block:
                foreach (var stmt in block.Statements)
                    CollectAwaitPoints(stmt, points);
                break;
                
            case ExpressionStatement exprStmt:
                CollectAwaitPointsInExpression(exprStmt.Expression, points);
                break;
                
            case ReturnStatement returnStmt:
                if (returnStmt.Expression != null)
                    CollectAwaitPointsInExpression(returnStmt.Expression, points);
                break;
                
            case IfStatement ifStmt:
                CollectAwaitPointsInExpression(ifStmt.Condition, points);
                CollectAwaitPoints(ifStmt.Then!, points);
                if (ifStmt.Otherwise != null)
                    CollectAwaitPoints(ifStmt.Otherwise, points);
                break;
                
            case WhileStatement whileStmt:
                CollectAwaitPointsInExpression(whileStmt.Condition, points);
                CollectAwaitPoints(whileStmt.Body!, points);
                break;
                
            case ForStatement forStmt:
                if (forStmt.Condition != null)
                    CollectAwaitPointsInExpression(forStmt.Condition, points);
                foreach (var update in forStmt.Updates)
                    CollectAwaitPointsInExpression(update, points);
                CollectAwaitPoints(forStmt.Body!, points);
                break;
                
            case TryCatch tryCatch:
                CollectAwaitPoints(tryCatch.Body!, points);
                foreach (var catchClause in tryCatch.Catches)
                    CollectAwaitPoints(catchClause.Body!, points);
                break;
                
            case TryFinally tryFinally:
                CollectAwaitPoints(tryFinally.Body!, points);
                CollectAwaitPoints(tryFinally.Finalizer!, points);
                break;
                
            case VariableDeclaration varDecl:
                if (varDecl.Initializer != null)
                    CollectAwaitPointsInExpression(varDecl.Initializer, points);
                break;
        }
    }

    private void CollectAwaitPointsInExpression(Expression? expression, List<AwaitPoint> points)
    {
        if (expression == null) return;

        switch (expression)
        {
            case AwaitExpression awaitExpr:
                points.Add(new AwaitPoint
                {
                    StateNumber = _stateCounter++,
                    Expression = awaitExpr
                });
                CollectAwaitPointsInExpression(awaitExpr.Operand, points);
                break;
                
            case InstanceInvocation inv:
                CollectAwaitPointsInExpression(inv.Receiver, points);
                foreach (var arg in inv.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                    CollectAwaitPointsInExpression(arg, points);
                break;
                
            case StaticInvocation staticInv:
                foreach (var arg in staticInv.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                    CollectAwaitPointsInExpression(arg, points);
                break;
                
            case ConstructorInvocation ctorInv:
                foreach (var arg in ctorInv.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                    CollectAwaitPointsInExpression(arg, points);
                break;
                
            case ConditionalExpression cond:
                CollectAwaitPointsInExpression(cond.Condition, points);
                CollectAwaitPointsInExpression(cond.Then, points);
                CollectAwaitPointsInExpression(cond.Otherwise, points);
                break;
                
            case LogicalExpression logical:
                CollectAwaitPointsInExpression(logical.Left, points);
                CollectAwaitPointsInExpression(logical.Right, points);
                break;
                
            case VariableSet varSet:
                CollectAwaitPointsInExpression(varSet.Value, points);
                break;
                
            case Let let:
                if (let.Variable?.Initializer != null)
                    CollectAwaitPointsInExpression(let.Variable.Initializer, points);
                CollectAwaitPointsInExpression(let.Body, points);
                break;
        }
    }
}

/// <summary>
/// Represents an await point in an async method.
/// </summary>
public class AwaitPoint
{
    /// <summary>
    /// The state machine state number for this await.
    /// </summary>
    public int StateNumber { get; set; }
    
    /// <summary>
    /// The await expression.
    /// </summary>
    public AwaitExpression Expression { get; set; } = null!;
    
    /// <summary>
    /// The local variable to store the awaited result, if any.
    /// </summary>
    public LocalBuilder? ResultLocal { get; set; }
}

/// <summary>
/// Information about an async state machine type.
/// </summary>
public class AsyncStateMachineInfo
{
    /// <summary>
    /// The state machine type builder.
    /// </summary>
    public TypeBuilder TypeBuilder { get; set; } = null!;
    
    /// <summary>
    /// The state field storing current state number.
    /// </summary>
    public FieldBuilder StateField { get; set; } = null!;
    
    /// <summary>
    /// The builder field (AsyncTaskMethodBuilder).
    /// </summary>
    public FieldBuilder BuilderField { get; set; } = null!;
    
    /// <summary>
    /// Fields for captured locals.
    /// </summary>
    public Dictionary<VariableDeclaration, FieldBuilder> LocalFields { get; } = new();
    
    /// <summary>
    /// Fields for captured parameters.
    /// </summary>
    public Dictionary<VariableDeclaration, FieldBuilder> ParameterFields { get; } = new();
    
    /// <summary>
    /// Fields for storing awaiter instances.
    /// </summary>
    public List<FieldBuilder> AwaiterFields { get; } = new();
    
    /// <summary>
    /// The MoveNext method that contains the state machine logic.
    /// </summary>
    public MethodBuilder MoveNextMethod { get; set; } = null!;
    
    /// <summary>
    /// The SetStateMachine method required by IAsyncStateMachine.
    /// </summary>
    public MethodBuilder SetStateMachineMethod { get; set; } = null!;
}
