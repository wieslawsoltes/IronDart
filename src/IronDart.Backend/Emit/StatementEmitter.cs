// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Reflection.Emit;
using IronDart.Kernel;

namespace IronDart.Backend.Emit;

/// <summary>
/// Emits IL code for Dart statements.
/// </summary>
public class StatementEmitter
{
    private readonly MethodCompiler _methodCompiler;
    
    public StatementEmitter(MethodCompiler methodCompiler)
    {
        _methodCompiler = methodCompiler;
    }

    /// <summary>
    /// Emits IL for a statement.
    /// </summary>
    public void Visit(Statement? statement, ILGenerator il)
    {
        if (statement == null)
            return;

        switch (statement)
        {
            case Block block:
                EmitBlock(block, il);
                break;
            case ExpressionStatement exprStmt:
                _methodCompiler.ExpressionEmitter.Visit(exprStmt.Expression, il);
                il.Emit(OpCodes.Pop);
                break;
            case ReturnStatement returnStmt:
                EmitReturnStatement(returnStmt, il);
                break;
            case VariableDeclaration varDecl:
                EmitVariableDeclaration(varDecl, il);
                break;
            case IfStatement ifStmt:
                EmitIfStatement(ifStmt, il);
                break;
            case WhileStatement whileStmt:
                EmitWhileStatement(whileStmt, il);
                break;
            case DoStatement doStmt:
                EmitDoStatement(doStmt, il);
                break;
            case ForStatement forStmt:
                EmitForStatement(forStmt, il);
                break;
            case ForInStatement forInStmt:
                EmitForInStatement(forInStmt, il);
                break;
            case BreakStatement:
                EmitBreakStatement(il);
                break;
            case ContinueStatement:
                EmitContinueStatement(il);
                break;
            case SwitchStatement switchStmt:
                EmitSwitchStatement(switchStmt, il);
                break;
            case TryCatch tryCatch:
                EmitTryCatch(tryCatch, il);
                break;
            case TryFinally tryFinally:
                EmitTryFinally(tryFinally, il);
                break;
            case EmptyStatement:
                il.Emit(OpCodes.Nop);
                break;
            case AssertStatement assertStmt:
                EmitAssertStatement(assertStmt, il);
                break;
            case LabeledStatement labeledStmt:
                EmitLabeledStatement(labeledStmt, il);
                break;
            case YieldStatement yieldStmt:
                _methodCompiler.ExpressionEmitter.Visit(yieldStmt.Expression, il);
                il.Emit(OpCodes.Pop);
                break;
            default:
                // Unknown statement type - emit nop
                il.Emit(OpCodes.Nop);
                break;
        }
    }

    private void EmitBlock(Block block, ILGenerator il)
    {
        foreach (var statement in block.Statements)
        {
            Visit(statement, il);
        }
    }

    private void EmitReturnStatement(ReturnStatement stmt, ILGenerator il)
    {
        if (stmt.Expression != null)
        {
            _methodCompiler.ExpressionEmitter.Visit(stmt.Expression, il);
        }
        il.Emit(OpCodes.Ret);
    }

    private void EmitVariableDeclaration(VariableDeclaration varDecl, ILGenerator il)
    {
        var local = _methodCompiler.DeclareLocal(varDecl);
        
        if (varDecl.Initializer != null)
        {
            _methodCompiler.ExpressionEmitter.Visit(varDecl.Initializer, il);
            il.Emit(OpCodes.Stloc, local);
        }
    }

    private void EmitIfStatement(IfStatement stmt, ILGenerator il)
    {
        var elseLabel = il.DefineLabel();
        var endLabel = il.DefineLabel();
        
        _methodCompiler.ExpressionEmitter.Visit(stmt.Condition, il);
        il.Emit(OpCodes.Brfalse, elseLabel);
        
        Visit(stmt.Then, il);
        il.Emit(OpCodes.Br, endLabel);
        
        il.MarkLabel(elseLabel);
        if (stmt.Otherwise != null)
        {
            Visit(stmt.Otherwise, il);
        }
        
        il.MarkLabel(endLabel);
    }

    private void EmitWhileStatement(WhileStatement stmt, ILGenerator il)
    {
        var startLabel = il.DefineLabel();
        var endLabel = il.DefineLabel();
        
        _methodCompiler.PushLoop(startLabel, endLabel);
        
        il.MarkLabel(startLabel);
        
        _methodCompiler.ExpressionEmitter.Visit(stmt.Condition, il);
        il.Emit(OpCodes.Brfalse, endLabel);
        
        Visit(stmt.Body, il);
        il.Emit(OpCodes.Br, startLabel);
        
        il.MarkLabel(endLabel);
        
        _methodCompiler.PopLoop();
    }

    private void EmitDoStatement(DoStatement stmt, ILGenerator il)
    {
        var startLabel = il.DefineLabel();
        var conditionLabel = il.DefineLabel();
        var endLabel = il.DefineLabel();
        
        _methodCompiler.PushLoop(conditionLabel, endLabel);
        
        il.MarkLabel(startLabel);
        
        Visit(stmt.Body, il);
        
        il.MarkLabel(conditionLabel);
        
        _methodCompiler.ExpressionEmitter.Visit(stmt.Condition, il);
        il.Emit(OpCodes.Brtrue, startLabel);
        
        il.MarkLabel(endLabel);
        
        _methodCompiler.PopLoop();
    }

    private void EmitForStatement(ForStatement stmt, ILGenerator il)
    {
        foreach (var variable in stmt.Variables)
        {
            EmitVariableDeclaration(variable, il);
        }
        
        var conditionLabel = il.DefineLabel();
        var updateLabel = il.DefineLabel();
        var endLabel = il.DefineLabel();
        
        _methodCompiler.PushLoop(updateLabel, endLabel);
        
        il.MarkLabel(conditionLabel);
        
        if (stmt.Condition != null)
        {
            _methodCompiler.ExpressionEmitter.Visit(stmt.Condition, il);
            il.Emit(OpCodes.Brfalse, endLabel);
        }
        
        Visit(stmt.Body, il);
        
        il.MarkLabel(updateLabel);
        
        foreach (var update in stmt.Updates)
        {
            _methodCompiler.ExpressionEmitter.Visit(update, il);
            il.Emit(OpCodes.Pop);
        }
        
        il.Emit(OpCodes.Br, conditionLabel);
        
        il.MarkLabel(endLabel);
        
        _methodCompiler.PopLoop();
    }

    private void EmitForInStatement(ForInStatement stmt, ILGenerator il)
    {
        _methodCompiler.ExpressionEmitter.Visit(stmt.Iterable, il);
        
        var enumeratorLocal = il.DeclareLocal(typeof(System.Collections.IEnumerator));
        
        var getEnumeratorMethod = typeof(System.Collections.IEnumerable).GetMethod("GetEnumerator")!;
        il.Emit(OpCodes.Callvirt, getEnumeratorMethod);
        il.Emit(OpCodes.Stloc, enumeratorLocal);
        
        var loopLabel = il.DefineLabel();
        var endLabel = il.DefineLabel();
        
        _methodCompiler.PushLoop(loopLabel, endLabel);
        
        il.MarkLabel(loopLabel);
        
        il.Emit(OpCodes.Ldloc, enumeratorLocal);
        var moveNextMethod = typeof(System.Collections.IEnumerator).GetMethod("MoveNext")!;
        il.Emit(OpCodes.Callvirt, moveNextMethod);
        il.Emit(OpCodes.Brfalse, endLabel);
        
        var variableLocal = _methodCompiler.DeclareLocal(stmt.Variable!);
        il.Emit(OpCodes.Ldloc, enumeratorLocal);
        var currentProperty = typeof(System.Collections.IEnumerator).GetProperty("Current")!;
        il.Emit(OpCodes.Callvirt, currentProperty.GetGetMethod()!);
        il.Emit(OpCodes.Stloc, variableLocal);
        
        Visit(stmt.Body, il);
        
        il.Emit(OpCodes.Br, loopLabel);
        
        il.MarkLabel(endLabel);
        
        _methodCompiler.PopLoop();
    }

    private void EmitBreakStatement(ILGenerator il)
    {
        if (_methodCompiler.TryGetBreakLabel(out var label))
        {
            il.Emit(OpCodes.Br, label);
        }
    }

    private void EmitContinueStatement(ILGenerator il)
    {
        if (_methodCompiler.TryGetContinueLabel(out var label))
        {
            il.Emit(OpCodes.Br, label);
        }
    }

    private void EmitSwitchStatement(SwitchStatement stmt, ILGenerator il)
    {
        // Evaluate the switch expression and store in a local
        _methodCompiler.ExpressionEmitter.Visit(stmt.Expression, il);
        
        // Determine the type for comparison
        // For now, we box to object for general comparison
        // A more optimized version would detect primitive types and use direct comparison
        var switchLocal = il.DeclareLocal(typeof(object));
        EmitBoxIfValueType(il, stmt.Expression);
        il.Emit(OpCodes.Stloc, switchLocal);
        
        var caseLabels = stmt.Cases.Select(_ => il.DefineLabel()).ToList();
        var endLabel = il.DefineLabel();
        
        // Emit case matching code
        for (int i = 0; i < stmt.Cases.Count; i++)
        {
            var switchCase = stmt.Cases[i];
            
            // Skip default case in the matching phase
            if (switchCase.IsDefault)
                continue;
            
            // Check each expression in the case (for multi-expression cases like "case 1: case 2:")
            foreach (var expr in switchCase.Expressions)
            {
                il.Emit(OpCodes.Ldloc, switchLocal);
                _methodCompiler.ExpressionEmitter.Visit(expr, il);
                EmitBoxIfValueType(il, expr);
                
                // Use Object.Equals for comparison (handles null and type differences)
                var equalsMethod = typeof(object).GetMethod("Equals", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                    null,
                    new[] { typeof(object), typeof(object) }, 
                    null)!;
                il.Emit(OpCodes.Call, equalsMethod);
                il.Emit(OpCodes.Brtrue, caseLabels[i]);
            }
        }
        
        // Jump to default case or end
        var defaultIndex = stmt.Cases.FindIndex(c => c.IsDefault);
        if (defaultIndex >= 0)
        {
            il.Emit(OpCodes.Br, caseLabels[defaultIndex]);
        }
        else
        {
            il.Emit(OpCodes.Br, endLabel);
        }
        
        // Emit case bodies
        for (int i = 0; i < stmt.Cases.Count; i++)
        {
            il.MarkLabel(caseLabels[i]);
            Visit(stmt.Cases[i].Body, il);
            
            // In Dart, fall-through is not allowed (unlike C#/C++)
            // Each case must explicitly use break/continue/return
            // We still emit Br to endLabel for safety
            il.Emit(OpCodes.Br, endLabel);
        }
        
        il.MarkLabel(endLabel);
    }

    /// <summary>
    /// Boxes the value on the stack if the expression produces a value type.
    /// </summary>
    private void EmitBoxIfValueType(ILGenerator il, Expression expr)
    {
        // Determine if the expression produces a value type that needs boxing
        var type = GetExpressionValueType(expr);
        if (type != null && type.IsValueType)
        {
            il.Emit(OpCodes.Box, type);
        }
    }

    /// <summary>
    /// Gets the .NET type produced by an expression, or null if unknown/reference type.
    /// </summary>
    private static Type? GetExpressionValueType(Expression expr)
    {
        return expr switch
        {
            IntLiteral => typeof(long),
            DoubleLiteral => typeof(double),
            BoolLiteral => typeof(bool),
            _ => null // Unknown or reference type
        };
    }

    private void EmitTryCatch(TryCatch stmt, ILGenerator il)
    {
        // In .NET, BeginExceptionBlock returns a label but we don't use it directly
        il.BeginExceptionBlock();
        
        // Emit try body
        Visit(stmt.Body, il);
        
        // Emit each catch clause
        foreach (var catchClause in stmt.Catches)
        {
            // Determine the exception type to catch
            // In Dart, Guard is the "on Type" part of the catch clause
            var exceptionType = catchClause.Guard != null && !(catchClause.Guard is DynamicType)
                ? _methodCompiler.TypeMapper.MapType(catchClause.Guard)
                : typeof(Exception);
            
            il.BeginCatchBlock(exceptionType);
            
            if (catchClause.Exception != null)
            {
                // Store the caught exception in a local variable
                var exLocal = _methodCompiler.DeclareLocal(catchClause.Exception);
                il.Emit(OpCodes.Stloc, exLocal);
                
                // Handle stack trace capture if needed
                if (catchClause.StackTrace != null)
                {
                    // Create a local for the stack trace string
                    var stackTraceLocal = _methodCompiler.DeclareLocal(catchClause.StackTrace);
                    
                    // Get the stack trace from the exception: ex.StackTrace
                    il.Emit(OpCodes.Ldloc, exLocal);
                    var stackTraceProperty = typeof(Exception).GetProperty("StackTrace")!.GetMethod!;
                    il.Emit(OpCodes.Callvirt, stackTraceProperty);
                    il.Emit(OpCodes.Stloc, stackTraceLocal);
                }
            }
            else
            {
                // No exception variable - just pop the exception from the stack
                il.Emit(OpCodes.Pop);
            }
            
            // Emit catch body
            Visit(catchClause.Body, il);
        }
        
        il.EndExceptionBlock();
    }

    private void EmitTryFinally(TryFinally stmt, ILGenerator il)
    {
        il.BeginExceptionBlock();
        
        // Emit try body
        Visit(stmt.Body, il);
        
        il.BeginFinallyBlock();
        
        // Emit finally body
        Visit(stmt.Finalizer, il);
        
        il.EndExceptionBlock();
    }

    private void EmitAssertStatement(AssertStatement stmt, ILGenerator il)
    {
        var assertMethod = typeof(System.Diagnostics.Debug).GetMethod("Assert", new[] { typeof(bool), typeof(string) })!;
        
        _methodCompiler.ExpressionEmitter.Visit(stmt.Condition, il);
        
        if (stmt.Message != null)
        {
            _methodCompiler.ExpressionEmitter.Visit(stmt.Message, il);
            var toStringMethod = typeof(object).GetMethod("ToString", Type.EmptyTypes)!;
            il.Emit(OpCodes.Callvirt, toStringMethod);
        }
        else
        {
            il.Emit(OpCodes.Ldstr, "Assertion failed");
        }
        
        il.Emit(OpCodes.Call, assertMethod);
    }

    private void EmitLabeledStatement(LabeledStatement stmt, ILGenerator il)
    {
        var label = _methodCompiler.GetOrCreateLabel(stmt.Body!);
        il.MarkLabel(label);
        Visit(stmt.Body, il);
    }
}
