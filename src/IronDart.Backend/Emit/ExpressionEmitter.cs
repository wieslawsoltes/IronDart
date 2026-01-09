// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using IronDart.Kernel;

namespace IronDart.Backend.Emit;

/// <summary>
/// Emits IL code for Dart expressions.
/// </summary>
public class ExpressionEmitter
{
    private readonly MethodCompiler _methodCompiler;
    
    // Cache commonly used method infos
    private static readonly MethodInfo s_objectEquals = typeof(object).GetMethod("Equals", new[] { typeof(object) })!;
    private static readonly MethodInfo s_objectToString = typeof(object).GetMethod("ToString", Type.EmptyTypes)!;
    private static readonly MethodInfo s_stringConcat2 = typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string) })!;
    private static readonly MethodInfo s_stringConcat3 = typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string), typeof(string) })!;
    private static readonly MethodInfo s_stringConcatArray = typeof(string).GetMethod("Concat", new[] { typeof(string[]) })!;
    
    public ExpressionEmitter(MethodCompiler methodCompiler)
    {
        _methodCompiler = methodCompiler;
    }

    /// <summary>
    /// Emits IL for an expression.
    /// </summary>
    public void Visit(Expression? expression, ILGenerator il)
    {
        if (expression == null)
        {
            il.Emit(OpCodes.Ldnull);
            return;
        }

        switch (expression)
        {
            case IntLiteral intLit:
                EmitIntLiteral(intLit, il);
                break;
            case DoubleLiteral doubleLit:
                EmitDoubleLiteral(doubleLit, il);
                break;
            case BoolLiteral boolLit:
                EmitBoolLiteral(boolLit, il);
                break;
            case StringLiteral stringLit:
                EmitStringLiteral(stringLit, il);
                break;
            case NullLiteral:
                il.Emit(OpCodes.Ldnull);
                break;
            case SymbolLiteral symbolLit:
                il.Emit(OpCodes.Ldstr, symbolLit.Value ?? "");
                break;
            case TypeLiteral typeLit:
                EmitTypeLiteral(typeLit, il);
                break;
            case ThisExpression:
                il.Emit(OpCodes.Ldarg_0);
                break;
            case VariableGet varGet:
                EmitVariableGet(varGet, il);
                break;
            case VariableSet varSet:
                EmitVariableSet(varSet, il);
                break;
            case PropertyGet propGet:
                EmitPropertyGet(propGet, il);
                break;
            case PropertySet propSet:
                EmitPropertySet(propSet, il);
                break;
            case InstanceGet instanceGet:
                EmitInstanceGet(instanceGet, il);
                break;
            case InstanceSet instanceSet:
                EmitInstanceSet(instanceSet, il);
                break;
            case StaticGet staticGet:
                EmitStaticGet(staticGet, il);
                break;
            case StaticSet staticSet:
                EmitStaticSet(staticSet, il);
                break;
            case MethodInvocation methodInv:
                EmitMethodInvocation(methodInv, il);
                break;
            case InstanceInvocation instanceInv:
                EmitInstanceInvocation(instanceInv, il);
                break;
            case DynamicInvocation dynamicInv:
                EmitDynamicInvocation(dynamicInv, il);
                break;
            case DynamicGet dynamicGet:
                EmitDynamicGet(dynamicGet, il);
                break;
            case DynamicSet dynamicSet:
                EmitDynamicSet(dynamicSet, il);
                break;
            case StaticInvocation staticInv:
                EmitStaticInvocation(staticInv, il);
                break;
            case ConstructorInvocation ctorInv:
                EmitConstructorInvocation(ctorInv, il);
                break;
            case Not notExpr:
                EmitNot(notExpr, il);
                break;
            case LogicalExpression logicalExpr:
                EmitLogicalExpression(logicalExpr, il);
                break;
            case ConditionalExpression condExpr:
                EmitConditionalExpression(condExpr, il);
                break;
            case StringConcatenation stringConcat:
                EmitStringConcatenation(stringConcat, il);
                break;
            case IsExpression isExpr:
                EmitIsExpression(isExpr, il);
                break;
            case AsExpression asExpr:
                EmitAsExpression(asExpr, il);
                break;
            case NullCheck nullCheck:
                EmitNullCheck(nullCheck, il);
                break;
            case EqualsNull equalsNull:
                EmitEqualsNull(equalsNull, il);
                break;
            case EqualsCall equalsCall:
                EmitEqualsCall(equalsCall, il);
                break;
            case Throw throwExpr:
                Visit(throwExpr.Expression, il);
                il.Emit(OpCodes.Throw);
                break;
            case Rethrow:
                il.Emit(OpCodes.Rethrow);
                break;
            case AwaitExpression awaitExpr:
                EmitAwaitExpression(awaitExpr, il);
                break;
            case ListLiteral listLit:
                EmitListLiteral(listLit, il);
                break;
            case MapLiteral mapLit:
                EmitMapLiteral(mapLit, il);
                break;
            case SetLiteral setLit:
                EmitSetLiteral(setLit, il);
                break;
            case RecordLiteral recordLit:
                EmitRecordLiteral(recordLit, il);
                break;
            case FunctionExpression funcExpr:
                EmitFunctionExpression(funcExpr, il);
                break;
            case Let letExpr:
                EmitLet(letExpr, il);
                break;
            case BlockExpression blockExpr:
                EmitBlockExpression(blockExpr, il);
                break;
            case ConstantExpression constExpr:
                EmitConstant(constExpr.Constant!, il);
                break;
            case Instantiation inst:
                EmitInstantiation(inst, il);
                break;
            case SuperPropertyGet superGet:
                EmitSuperPropertyGet(superGet, il);
                break;
            case SuperPropertySet superSet:
                EmitSuperPropertySet(superSet, il);
                break;
            case SuperMethodInvocation superInv:
                EmitSuperMethodInvocation(superInv, il);
                break;
            case FunctionInvocation funcInv:
                EmitFunctionInvocation(funcInv, il);
                break;
            case LocalFunctionInvocation localFuncInv:
                EmitLocalFunctionInvocation(localFuncInv, il);
                break;
            default:
                il.Emit(OpCodes.Ldnull); // Default fallback
                break;
        }
    }

    private void EmitIntLiteral(IntLiteral node, ILGenerator il)
    {
        il.Emit(OpCodes.Ldc_I8, node.Value);
    }

    private void EmitDoubleLiteral(DoubleLiteral node, ILGenerator il)
    {
        il.Emit(OpCodes.Ldc_R8, node.Value);
    }

    private void EmitBoolLiteral(BoolLiteral node, ILGenerator il)
    {
        il.Emit(node.Value ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
    }

    private void EmitStringLiteral(StringLiteral node, ILGenerator il)
    {
        il.Emit(OpCodes.Ldstr, node.Value ?? "");
    }

    private void EmitTypeLiteral(TypeLiteral node, ILGenerator il)
    {
        var type = _methodCompiler.TypeMapper.MapType(node.Type!);
        il.Emit(OpCodes.Ldtoken, type);
        var getTypeFromHandle = typeof(Type).GetMethod("GetTypeFromHandle")!;
        il.Emit(OpCodes.Call, getTypeFromHandle);
    }

    private void EmitVariableGet(VariableGet node, ILGenerator il)
    {
        if (node.Variable != null && _methodCompiler.TryGetLocal(node.Variable, out var local))
        {
            il.Emit(OpCodes.Ldloc, local);
        }
        else if (node.Variable != null && _methodCompiler.TryGetParameter(node.Variable, out var paramIndex))
        {
            il.Emit(OpCodes.Ldarg, paramIndex);
        }
        else
        {
            il.Emit(OpCodes.Ldnull);
        }
    }

    private void EmitVariableSet(VariableSet node, ILGenerator il)
    {
        Visit(node.Value, il);
        
        if (node.Variable != null && _methodCompiler.TryGetLocal(node.Variable, out var local))
        {
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Stloc, local);
        }
        else if (node.Variable != null && _methodCompiler.TryGetParameter(node.Variable, out var paramIndex))
        {
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Starg, paramIndex);
        }
    }

    private void EmitNot(Not node, ILGenerator il)
    {
        Visit(node.Operand, il);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ceq);
    }

    private void EmitNullCheck(NullCheck node, ILGenerator il)
    {
        // Emit the operand
        Visit(node.Operand, il);
        
        // Dup and check for null
        il.Emit(OpCodes.Dup);
        var notNullLabel = il.DefineLabel();
        il.Emit(OpCodes.Brtrue, notNullLabel);
        
        // Throw NullReferenceException if null
        il.Emit(OpCodes.Pop); // Remove the dup'd value
        var nullExceptionCtor = typeof(NullReferenceException).GetConstructor(new[] { typeof(string) })!;
        il.Emit(OpCodes.Ldstr, "Null check operator used on a null value");
        il.Emit(OpCodes.Newobj, nullExceptionCtor);
        il.Emit(OpCodes.Throw);
        
        il.MarkLabel(notNullLabel);
    }

    private void EmitEqualsNull(EqualsNull node, ILGenerator il)
    {
        Visit(node.Expression, il);
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Ceq);
        
        if (node.IsNot)
        {
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ceq);
        }
    }

    private void EmitEqualsCall(EqualsCall node, ILGenerator il)
    {
        Visit(node.Left, il);
        Visit(node.Right, il);
        
        // Use Object.Equals for equality comparison
        il.Emit(OpCodes.Callvirt, s_objectEquals);
        
        if (node.IsNot)
        {
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ceq);
        }
    }

    private void EmitInstanceGet(InstanceGet node, ILGenerator il)
    {
        Visit(node.Receiver, il);
        
        // Try to resolve the property/field
        if (node.InterfaceTarget is Field field)
        {
            // Emit field access - would need reflection at runtime for dynamic dispatch
            // For now, use dynamic lookup
            il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldnull);
        }
        else if (node.InterfaceTarget is Procedure proc && proc.Kind == ProcedureKind.Getter)
        {
            // Emit property getter call
            il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldnull);
        }
        else
        {
            il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldnull);
        }
    }

    private void EmitInstanceSet(InstanceSet node, ILGenerator il)
    {
        Visit(node.Receiver, il);
        Visit(node.Value, il);
        
        // Similar to InstanceGet - would need proper reflection
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitStaticGet(StaticGet node, ILGenerator il)
    {
        var target = node.Target;
        
        if (target is Field field)
        {
            // Would need to resolve to actual FieldInfo
            // For now, emit placeholder
            il.Emit(OpCodes.Ldnull);
        }
        else if (target is Procedure proc)
        {
            // Static method reference (tear-off)
            il.Emit(OpCodes.Ldnull);
        }
        else
        {
            il.Emit(OpCodes.Ldnull);
        }
    }

    private void EmitStaticSet(StaticSet node, ILGenerator il)
    {
        Visit(node.Value, il);
        // Would need to resolve to actual FieldInfo
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitDynamicGet(DynamicGet node, ILGenerator il)
    {
        // Dynamic member access using reflection
        Visit(node.Receiver, il);
        il.Emit(OpCodes.Ldstr, node.Name);
        
        // Call a runtime helper for dynamic get
        var dynamicGetMethod = typeof(DynamicOperations).GetMethod("GetMember", 
            BindingFlags.Public | BindingFlags.Static)!;
        il.Emit(OpCodes.Call, dynamicGetMethod);
    }

    private void EmitDynamicSet(DynamicSet node, ILGenerator il)
    {
        Visit(node.Receiver, il);
        il.Emit(OpCodes.Ldstr, node.Name);
        Visit(node.Value, il);
        
        var dynamicSetMethod = typeof(DynamicOperations).GetMethod("SetMember",
            BindingFlags.Public | BindingFlags.Static)!;
        il.Emit(OpCodes.Call, dynamicSetMethod);
    }

    private void EmitDynamicInvocation(DynamicInvocation node, ILGenerator il)
    {
        Visit(node.Receiver, il);
        il.Emit(OpCodes.Ldstr, node.Name);
        
        // Create args array
        var argCount = node.Arguments?.Positional?.Count ?? 0;
        il.Emit(OpCodes.Ldc_I4, argCount);
        il.Emit(OpCodes.Newarr, typeof(object));
        
        for (int i = 0; i < argCount; i++)
        {
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Ldc_I4, i);
            Visit(node.Arguments!.Positional[i], il);
            EmitBoxIfNeeded(il, node.Arguments.Positional[i]);
            il.Emit(OpCodes.Stelem_Ref);
        }
        
        var dynamicInvokeMethod = typeof(DynamicOperations).GetMethod("InvokeMember",
            BindingFlags.Public | BindingFlags.Static)!;
        il.Emit(OpCodes.Call, dynamicInvokeMethod);
    }

    private void EmitInstanceInvocation(InstanceInvocation node, ILGenerator il)
    {
        // Check for built-in operators
        if (IsBuiltInOperator(node.Name))
        {
            EmitBuiltInOperator(node, il);
            return;
        }
        
        // Regular method invocation
        Visit(node.Receiver, il);
        
        foreach (var arg in node.Arguments?.Positional ?? Enumerable.Empty<Expression>())
        {
            Visit(arg, il);
        }
        
        // For now, fall back to dynamic dispatch
        // Would need proper method resolution in a full implementation
        var argCount = (node.Arguments?.Positional?.Count ?? 0) + 1;
        for (int i = 0; i < argCount; i++)
            il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    /// <summary>
    /// Checks if a method name is a built-in operator.
    /// </summary>
    private static bool IsBuiltInOperator(string name)
    {
        return name is "+" or "-" or "*" or "/" or "~/" or "%" or 
               "<" or ">" or "<=" or ">=" or "==" or "!=" or
               "&" or "|" or "^" or "~" or "<<" or ">>" or ">>>" or
               "[]" or "[]=";
    }

    /// <summary>
    /// Emits IL for built-in operators.
    /// </summary>
    private void EmitBuiltInOperator(InstanceInvocation node, ILGenerator il)
    {
        var args = node.Arguments?.Positional ?? new List<Expression>();
        
        // Emit receiver (left operand)
        Visit(node.Receiver, il);
        
        // Most operators have one argument (right operand)
        if (args.Count > 0)
        {
            Visit(args[0], il);
        }
        
        switch (node.Name)
        {
            // Arithmetic operators
            case "+":
                il.Emit(OpCodes.Add);
                break;
            case "-" when args.Count > 0:
                il.Emit(OpCodes.Sub);
                break;
            case "*":
                il.Emit(OpCodes.Mul);
                break;
            case "/":
                il.Emit(OpCodes.Div);
                break;
            case "~/": // Integer division
                il.Emit(OpCodes.Div);
                il.Emit(OpCodes.Conv_I8); // Ensure integer result
                break;
            case "%":
                il.Emit(OpCodes.Rem);
                break;
                
            // Comparison operators
            case "<":
                il.Emit(OpCodes.Clt);
                break;
            case ">":
                il.Emit(OpCodes.Cgt);
                break;
            case "<=":
                EmitLessThanOrEqual(il);
                break;
            case ">=":
                EmitGreaterThanOrEqual(il);
                break;
            case "==":
                il.Emit(OpCodes.Ceq);
                break;
            case "!=":
                il.Emit(OpCodes.Ceq);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Ceq);
                break;
                
            // Bitwise operators
            case "&":
                il.Emit(OpCodes.And);
                break;
            case "|":
                il.Emit(OpCodes.Or);
                break;
            case "^":
                il.Emit(OpCodes.Xor);
                break;
            case "~": // Unary complement
                il.Emit(OpCodes.Not);
                break;
            case "<<":
                il.Emit(OpCodes.Shl);
                break;
            case ">>":
                il.Emit(OpCodes.Shr);
                break;
            case ">>>": // Unsigned right shift
                il.Emit(OpCodes.Shr_Un);
                break;
                
            // Indexer - would need array/list type resolution
            case "[]":
                il.Emit(OpCodes.Ldelem_Ref);
                break;
            case "[]=":
                if (args.Count > 1)
                    Visit(args[1], il);
                il.Emit(OpCodes.Stelem_Ref);
                break;
                
            default:
                // Unknown operator - fallback
                il.Emit(OpCodes.Pop);
                if (args.Count > 0)
                    il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Ldnull);
                break;
        }
    }

    private static void EmitLessThanOrEqual(ILGenerator il)
    {
        // a <= b is equivalent to !(a > b)
        il.Emit(OpCodes.Cgt);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ceq);
    }

    private static void EmitGreaterThanOrEqual(ILGenerator il)
    {
        // a >= b is equivalent to !(a < b)
        il.Emit(OpCodes.Clt);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ceq);
    }

    private static void EmitBoxIfNeeded(ILGenerator il, Expression expression)
    {
        // Box value types when storing in object arrays
        // This is a simplified version - would need type inference
        if (expression is IntLiteral)
        {
            il.Emit(OpCodes.Box, typeof(long));
        }
        else if (expression is DoubleLiteral)
        {
            il.Emit(OpCodes.Box, typeof(double));
        }
        else if (expression is BoolLiteral)
        {
            il.Emit(OpCodes.Box, typeof(bool));
        }
    }

    private void EmitAwaitExpression(AwaitExpression node, ILGenerator il)
    {
        // Evaluate the operand (should be a Task or Task<T>)
        Visit(node.Operand, il);
        
        // Simplified await implementation using blocking GetAwaiter().GetResult()
        // Full async/await requires state machine transformation which is complex
        // This approach works but blocks the current thread
        
        // For non-generic Task: call GetAwaiter().GetResult()
        // For Task<T>: call GetAwaiter().GetResult() returns T
        
        // Store task in local to avoid dup issues with struct awaiter
        var taskLocal = il.DeclareLocal(typeof(Task));
        il.Emit(OpCodes.Stloc, taskLocal);
        il.Emit(OpCodes.Ldloc, taskLocal);
        
        // Check if it's null first
        var notNullLabel = il.DefineLabel();
        var endLabel = il.DefineLabel();
        
        il.Emit(OpCodes.Dup);
        il.Emit(OpCodes.Brtrue, notNullLabel);
        
        // Null task - just pop and push null
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Br, endLabel);
        
        il.MarkLabel(notNullLabel);
        
        // Get awaiter and result - use ConfigureAwait(false) for non-context-captured await
        // Call Task.GetAwaiter().GetResult() or Task<T>.GetAwaiter().GetResult()
        var getAwaiterMethod = typeof(Task).GetMethod("GetAwaiter")!;
        var awaiterType = typeof(TaskAwaiter);
        var getResultMethod = awaiterType.GetMethod("GetResult")!;
        
        // Call GetAwaiter()
        il.Emit(OpCodes.Call, getAwaiterMethod);
        
        // GetResult() is on a struct, need address
        var awaiterLocal = il.DeclareLocal(awaiterType);
        il.Emit(OpCodes.Stloc, awaiterLocal);
        il.Emit(OpCodes.Ldloca, awaiterLocal);
        
        // Call GetResult() - for Task this returns void
        il.Emit(OpCodes.Call, getResultMethod);
        
        // Push null as result since basic Task has no return value
        // For Task<T>, the calling code would need to cast appropriately
        il.Emit(OpCodes.Ldnull);
        
        il.MarkLabel(endLabel);
    }

    private void EmitRecordLiteral(RecordLiteral node, ILGenerator il)
    {
        var fieldCount = node.Positional.Count + node.Named.Count;
        
        // Create a ValueTuple with appropriate arity
        if (fieldCount == 0)
        {
            il.Emit(OpCodes.Newobj, typeof(ValueTuple).GetConstructor(Type.EmptyTypes)!);
        }
        else if (fieldCount <= 7)
        {
            // Emit positional fields
            foreach (var expr in node.Positional)
            {
                Visit(expr, il);
            }
            
            // Emit named fields
            foreach (var named in node.Named)
            {
                Visit(named.Value, il);
            }
            
            // Create ValueTuple - simplified, just using object tuple
            var tupleType = GetValueTupleType(fieldCount);
            var ctor = tupleType.GetConstructors().FirstOrDefault(c => c.GetParameters().Length == fieldCount);
            if (ctor != null)
            {
                il.Emit(OpCodes.Newobj, ctor);
            }
            else
            {
                // Fallback
                for (int i = 0; i < fieldCount; i++)
                    il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Ldnull);
            }
        }
        else
        {
            // Large records need nested tuples - simplified here
            foreach (var expr in node.Positional)
            {
                Visit(expr, il);
                il.Emit(OpCodes.Pop);
            }
            foreach (var named in node.Named)
            {
                Visit(named.Value, il);
                il.Emit(OpCodes.Pop);
            }
            il.Emit(OpCodes.Ldnull);
        }
    }

    private static Type GetValueTupleType(int arity)
    {
        return arity switch
        {
            1 => typeof(ValueTuple<object>),
            2 => typeof(ValueTuple<object, object>),
            3 => typeof(ValueTuple<object, object, object>),
            4 => typeof(ValueTuple<object, object, object, object>),
            5 => typeof(ValueTuple<object, object, object, object, object>),
            6 => typeof(ValueTuple<object, object, object, object, object, object>),
            7 => typeof(ValueTuple<object, object, object, object, object, object, object>),
            _ => typeof(object)
        };
    }

    private void EmitFunctionExpression(FunctionExpression node, ILGenerator il)
    {
        // Function expressions (lambdas/closures) require delegate creation
        // Strategy:
        // 1. For simple cases with no captured variables, use Func<...>/Action<...>
        // 2. For closures, would need to create a closure class (not yet implemented)
        
        var function = node.Function;
        if (function == null)
        {
            il.Emit(OpCodes.Ldnull);
            return;
        }
        
        // Determine the delegate type based on parameters and return type
        var paramCount = function.PositionalParameters.Count + function.NamedParameters.Count;
        var returnType = function.ReturnType != null 
            ? _methodCompiler.TypeMapper.MapType(function.ReturnType)
            : typeof(object);
        
        // For now, emit a simple placeholder delegate that returns default
        // Full implementation would compile the body to a method and create delegate
        if (returnType == typeof(void))
        {
            // Action delegate
            var actionType = GetActionType(paramCount);
            if (actionType != null)
            {
                // Emit null action for now - real impl would create method and delegate
                il.Emit(OpCodes.Ldnull);
            }
            else
            {
                il.Emit(OpCodes.Ldnull);
            }
        }
        else
        {
            // Func delegate
            var funcType = GetFuncType(paramCount, returnType);
            if (funcType != null)
            {
                // Emit null func for now - real impl would create method and delegate
                il.Emit(OpCodes.Ldnull);
            }
            else
            {
                il.Emit(OpCodes.Ldnull);
            }
        }
        
        // TODO: Implement proper closure compilation:
        // 1. Analyze captured variables
        // 2. Create closure class with fields for captured variables
        // 3. Create method in closure class for lambda body
        // 4. Instantiate closure, populate fields, create delegate
    }

    private static Type? GetActionType(int paramCount)
    {
        return paramCount switch
        {
            0 => typeof(Action),
            1 => typeof(Action<object>),
            2 => typeof(Action<object, object>),
            3 => typeof(Action<object, object, object>),
            4 => typeof(Action<object, object, object, object>),
            _ => null
        };
    }

    private static Type? GetFuncType(int paramCount, Type returnType)
    {
        // For simplicity, use object for all parameter types
        // Full implementation would use actual mapped types
        return paramCount switch
        {
            0 => typeof(Func<>).MakeGenericType(returnType),
            1 => typeof(Func<,>).MakeGenericType(typeof(object), returnType),
            2 => typeof(Func<,,>).MakeGenericType(typeof(object), typeof(object), returnType),
            3 => typeof(Func<,,,>).MakeGenericType(typeof(object), typeof(object), typeof(object), returnType),
            4 => typeof(Func<,,,,>).MakeGenericType(typeof(object), typeof(object), typeof(object), typeof(object), returnType),
            _ => null
        };
    }

    private void EmitInstantiation(Instantiation node, ILGenerator il)
    {
        // Generic instantiation - apply type arguments to a generic function reference
        Visit(node.Expression, il);
        // Type arguments would be applied at runtime or through generic method dispatch
    }

    private void EmitSuperPropertyGet(SuperPropertyGet node, ILGenerator il)
    {
        // Load 'this' for base call
        il.Emit(OpCodes.Ldarg_0);
        
        // Would need to call the base class property getter
        // For now, placeholder
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitSuperPropertySet(SuperPropertySet node, ILGenerator il)
    {
        il.Emit(OpCodes.Ldarg_0);
        Visit(node.Value, il);
        
        // Would need to call the base class property setter
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitSuperMethodInvocation(SuperMethodInvocation node, ILGenerator il)
    {
        il.Emit(OpCodes.Ldarg_0);
        
        foreach (var arg in node.Arguments?.Positional ?? Enumerable.Empty<Expression>())
        {
            Visit(arg, il);
        }
        
        // Would need to emit Call (not Callvirt) to base method
        var argCount = (node.Arguments?.Positional?.Count ?? 0) + 1;
        for (int i = 0; i < argCount; i++)
            il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitFunctionInvocation(FunctionInvocation node, ILGenerator il)
    {
        // Invoke a function-typed expression
        Visit(node.Receiver, il);
        
        foreach (var arg in node.Arguments?.Positional ?? Enumerable.Empty<Expression>())
        {
            Visit(arg, il);
        }
        
        // Would need to call Delegate.Invoke or similar
        var argCount = (node.Arguments?.Positional?.Count ?? 0) + 1;
        for (int i = 0; i < argCount; i++)
            il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitLocalFunctionInvocation(LocalFunctionInvocation node, ILGenerator il)
    {
        // Invoke a local function variable
        if (_methodCompiler.TryGetLocal(node.Variable, out var local))
        {
            il.Emit(OpCodes.Ldloc, local);
        }
        else if (_methodCompiler.TryGetParameter(node.Variable, out var paramIndex))
        {
            il.Emit(OpCodes.Ldarg, paramIndex);
        }
        else
        {
            il.Emit(OpCodes.Ldnull);
        }
        
        foreach (var arg in node.Arguments?.Positional ?? Enumerable.Empty<Expression>())
        {
            Visit(arg, il);
        }
        
        // Would need proper delegate invocation
        var argCount = (node.Arguments?.Positional?.Count ?? 0) + 1;
        for (int i = 0; i < argCount; i++)
            il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitPropertyGet(PropertyGet node, ILGenerator il)
    {
        Visit(node.Receiver, il);
        
        // Use dynamic property access
        il.Emit(OpCodes.Ldstr, node.Name);
        var dynamicGetMethod = typeof(DynamicOperations).GetMethod("GetMember",
            BindingFlags.Public | BindingFlags.Static)!;
        il.Emit(OpCodes.Call, dynamicGetMethod);
    }

    private void EmitPropertySet(PropertySet node, ILGenerator il)
    {
        Visit(node.Receiver, il);
        il.Emit(OpCodes.Ldstr, node.Name);
        Visit(node.Value, il);
        
        var dynamicSetMethod = typeof(DynamicOperations).GetMethod("SetMember",
            BindingFlags.Public | BindingFlags.Static)!;
        il.Emit(OpCodes.Call, dynamicSetMethod);
    }

    private void EmitMethodInvocation(MethodInvocation node, ILGenerator il)
    {
        // Check for built-in operators first
        if (IsBuiltInOperator(node.Name))
        {
            // Convert to InstanceInvocation-like handling
            Visit(node.Receiver, il);
            
            var args = node.Arguments?.Positional ?? new List<Expression>();
            if (args.Count > 0)
            {
                Visit(args[0], il);
            }
            
            EmitOperatorForName(node.Name, args.Count, il);
            return;
        }
        
        // Regular method invocation using dynamic dispatch
        Visit(node.Receiver, il);
        il.Emit(OpCodes.Ldstr, node.Name);
        
        // Create args array
        var argCount = node.Arguments?.Positional?.Count ?? 0;
        il.Emit(OpCodes.Ldc_I4, argCount);
        il.Emit(OpCodes.Newarr, typeof(object));
        
        for (int i = 0; i < argCount; i++)
        {
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Ldc_I4, i);
            Visit(node.Arguments!.Positional[i], il);
            EmitBoxIfNeeded(il, node.Arguments.Positional[i]);
            il.Emit(OpCodes.Stelem_Ref);
        }
        
        var dynamicInvokeMethod = typeof(DynamicOperations).GetMethod("InvokeMember",
            BindingFlags.Public | BindingFlags.Static)!;
        il.Emit(OpCodes.Call, dynamicInvokeMethod);
    }

    private void EmitOperatorForName(string name, int argCount, ILGenerator il)
    {
        switch (name)
        {
            case "+":
                il.Emit(OpCodes.Add);
                break;
            case "-" when argCount > 0:
                il.Emit(OpCodes.Sub);
                break;
            case "*":
                il.Emit(OpCodes.Mul);
                break;
            case "/":
                il.Emit(OpCodes.Div);
                break;
            case "~/":
                il.Emit(OpCodes.Div);
                il.Emit(OpCodes.Conv_I8);
                break;
            case "%":
                il.Emit(OpCodes.Rem);
                break;
            case "<":
                il.Emit(OpCodes.Clt);
                break;
            case ">":
                il.Emit(OpCodes.Cgt);
                break;
            case "<=":
                EmitLessThanOrEqual(il);
                break;
            case ">=":
                EmitGreaterThanOrEqual(il);
                break;
            case "==":
                il.Emit(OpCodes.Ceq);
                break;
            case "!=":
                il.Emit(OpCodes.Ceq);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Ceq);
                break;
            case "&":
                il.Emit(OpCodes.And);
                break;
            case "|":
                il.Emit(OpCodes.Or);
                break;
            case "^":
                il.Emit(OpCodes.Xor);
                break;
            case "~":
                il.Emit(OpCodes.Not);
                break;
            case "<<":
                il.Emit(OpCodes.Shl);
                break;
            case ">>":
                il.Emit(OpCodes.Shr);
                break;
            case ">>>":
                il.Emit(OpCodes.Shr_Un);
                break;
            default:
                if (argCount > 0)
                    il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Ldnull);
                break;
        }
    }

    private void EmitStaticInvocation(StaticInvocation node, ILGenerator il)
    {
        // Emit arguments
        foreach (var arg in node.Arguments?.Positional ?? Enumerable.Empty<Expression>())
        {
            Visit(arg, il);
        }
        
        // Would need to resolve the target procedure to a MethodInfo
        // For now, use a placeholder
        var argCount = node.Arguments?.Positional?.Count ?? 0;
        for (int i = 0; i < argCount; i++)
            il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitConstructorInvocation(ConstructorInvocation node, ILGenerator il)
    {
        // Emit arguments
        foreach (var arg in node.Arguments?.Positional ?? Enumerable.Empty<Expression>())
        {
            Visit(arg, il);
        }
        
        // Would need to resolve the target constructor to a ConstructorInfo
        // For now, use a placeholder
        var argCount = node.Arguments?.Positional?.Count ?? 0;
        for (int i = 0; i < argCount; i++)
            il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldnull);
    }

    private void EmitLogicalExpression(LogicalExpression node, ILGenerator il)
    {
        var endLabel = il.DefineLabel();
        var falseLabel = il.DefineLabel();

        Visit(node.Left, il);
        
        if (node.Operator == LogicalOperator.And)
        {
            il.Emit(OpCodes.Brfalse, falseLabel);
            Visit(node.Right, il);
            il.Emit(OpCodes.Br, endLabel);
            il.MarkLabel(falseLabel);
            il.Emit(OpCodes.Ldc_I4_0);
        }
        else // Or
        {
            il.Emit(OpCodes.Brtrue, falseLabel);
            Visit(node.Right, il);
            il.Emit(OpCodes.Br, endLabel);
            il.MarkLabel(falseLabel);
            il.Emit(OpCodes.Ldc_I4_1);
        }
        
        il.MarkLabel(endLabel);
    }

    private void EmitConditionalExpression(ConditionalExpression node, ILGenerator il)
    {
        var falseLabel = il.DefineLabel();
        var endLabel = il.DefineLabel();

        Visit(node.Condition, il);
        il.Emit(OpCodes.Brfalse, falseLabel);
        
        Visit(node.Then, il);
        il.Emit(OpCodes.Br, endLabel);
        
        il.MarkLabel(falseLabel);
        Visit(node.Otherwise, il);
        
        il.MarkLabel(endLabel);
    }

    private void EmitStringConcatenation(StringConcatenation node, ILGenerator il)
    {
        var expressions = node.Expressions;
        
        if (expressions.Count == 0)
        {
            // Empty concatenation - return empty string
            il.Emit(OpCodes.Ldstr, "");
            return;
        }
        
        if (expressions.Count == 1)
        {
            // Single expression - convert to string
            Visit(expressions[0], il);
            EmitToString(il, expressions[0]);
            return;
        }
        
        if (expressions.Count == 2)
        {
            // Two expressions - use String.Concat(string, string)
            Visit(expressions[0], il);
            EmitToString(il, expressions[0]);
            Visit(expressions[1], il);
            EmitToString(il, expressions[1]);
            il.Emit(OpCodes.Call, s_stringConcat2);
            return;
        }
        
        if (expressions.Count == 3)
        {
            // Three expressions - use String.Concat(string, string, string)
            Visit(expressions[0], il);
            EmitToString(il, expressions[0]);
            Visit(expressions[1], il);
            EmitToString(il, expressions[1]);
            Visit(expressions[2], il);
            EmitToString(il, expressions[2]);
            il.Emit(OpCodes.Call, s_stringConcat3);
            return;
        }
        
        // More than 3 expressions - create array and use String.Concat(string[])
        il.Emit(OpCodes.Ldc_I4, expressions.Count);
        il.Emit(OpCodes.Newarr, typeof(string));
        
        for (int i = 0; i < expressions.Count; i++)
        {
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Ldc_I4, i);
            Visit(expressions[i], il);
            EmitToString(il, expressions[i]);
            il.Emit(OpCodes.Stelem_Ref);
        }
        
        il.Emit(OpCodes.Call, s_stringConcatArray);
    }

    /// <summary>
    /// Emits a ToString() call if the expression doesn't already produce a string.
    /// </summary>
    private void EmitToString(ILGenerator il, Expression expr)
    {
        // StringLiteral already produces a string, no need for ToString
        if (expr is StringLiteral)
            return;
            
        // For value types, we need to box first, then call ToString
        if (expr is IntLiteral)
        {
            il.Emit(OpCodes.Box, typeof(long));
            il.Emit(OpCodes.Callvirt, s_objectToString);
        }
        else if (expr is DoubleLiteral)
        {
            il.Emit(OpCodes.Box, typeof(double));
            il.Emit(OpCodes.Callvirt, s_objectToString);
        }
        else if (expr is BoolLiteral)
        {
            il.Emit(OpCodes.Box, typeof(bool));
            il.Emit(OpCodes.Callvirt, s_objectToString);
        }
        else
        {
            // Reference types - call ToString directly (handles null)
            // Use null-coalescing pattern: value?.ToString() ?? ""
            var notNullLabel = il.DefineLabel();
            var endLabel = il.DefineLabel();
            
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Brtrue, notNullLabel);
            il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldstr, "null");
            il.Emit(OpCodes.Br, endLabel);
            
            il.MarkLabel(notNullLabel);
            il.Emit(OpCodes.Callvirt, s_objectToString);
            
            il.MarkLabel(endLabel);
        }
    }

    private void EmitIsExpression(IsExpression node, ILGenerator il)
    {
        Visit(node.Operand, il);
        var type = _methodCompiler.TypeMapper.MapType(node.Type!);
        il.Emit(OpCodes.Isinst, type);
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Cgt_Un);
    }

    private void EmitAsExpression(AsExpression node, ILGenerator il)
    {
        Visit(node.Operand, il);
        var type = _methodCompiler.TypeMapper.MapType(node.Type!);
        il.Emit(OpCodes.Isinst, type);
    }

    private void EmitListLiteral(ListLiteral node, ILGenerator il)
    {
        var elementType = node.TypeArgument != null 
            ? _methodCompiler.TypeMapper.MapType(node.TypeArgument) 
            : typeof(object);
        var listType = typeof(List<>).MakeGenericType(elementType);
        var ctor = listType.GetConstructor(Type.EmptyTypes)!;
        var addMethod = listType.GetMethod("Add")!;
        
        il.Emit(OpCodes.Newobj, ctor);
        
        foreach (var expr in node.Expressions)
        {
            il.Emit(OpCodes.Dup);
            Visit(expr, il);
            
            // Box value types when element type is object
            if (elementType == typeof(object))
            {
                EmitBoxIfNeeded(il, expr);
            }
            
            il.Emit(OpCodes.Callvirt, addMethod);
        }
    }

    private void EmitMapLiteral(MapLiteral node, ILGenerator il)
    {
        var keyType = node.KeyType != null 
            ? _methodCompiler.TypeMapper.MapType(node.KeyType) 
            : typeof(object);
        var valueType = node.ValueType != null 
            ? _methodCompiler.TypeMapper.MapType(node.ValueType) 
            : typeof(object);
        var dictType = typeof(Dictionary<,>).MakeGenericType(keyType, valueType);
        var ctor = dictType.GetConstructor(Type.EmptyTypes)!;
        var addMethod = dictType.GetMethod("Add")!;
        
        il.Emit(OpCodes.Newobj, ctor);
        
        foreach (var entry in node.Entries)
        {
            il.Emit(OpCodes.Dup);
            Visit(entry.Key, il);
            
            // Box key if needed for object-typed maps
            if (keyType == typeof(object))
            {
                EmitBoxIfNeeded(il, entry.Key);
            }
            
            Visit(entry.Value, il);
            
            // Box value if needed for object-typed maps
            if (valueType == typeof(object))
            {
                EmitBoxIfNeeded(il, entry.Value);
            }
            
            il.Emit(OpCodes.Callvirt, addMethod);
        }
    }

    private void EmitSetLiteral(SetLiteral node, ILGenerator il)
    {
        var elementType = node.TypeArgument != null 
            ? _methodCompiler.TypeMapper.MapType(node.TypeArgument) 
            : typeof(object);
        var setType = typeof(HashSet<>).MakeGenericType(elementType);
        var ctor = setType.GetConstructor(Type.EmptyTypes)!;
        var addMethod = setType.GetMethod("Add")!;
        
        il.Emit(OpCodes.Newobj, ctor);
        
        foreach (var expr in node.Expressions)
        {
            il.Emit(OpCodes.Dup);
            Visit(expr, il);
            
            // Box value types when element type is object
            if (elementType == typeof(object))
            {
                EmitBoxIfNeeded(il, expr);
            }
            
            il.Emit(OpCodes.Callvirt, addMethod);
            il.Emit(OpCodes.Pop); // HashSet.Add returns bool
        }
    }

    private void EmitLet(Let node, ILGenerator il)
    {
        if (node.Variable != null)
        {
            var local = _methodCompiler.DeclareLocal(node.Variable);
            if (node.Variable.Initializer != null)
            {
                Visit(node.Variable.Initializer, il);
                il.Emit(OpCodes.Stloc, local);
            }
        }
        
        Visit(node.Body, il);
    }

    private void EmitBlockExpression(BlockExpression node, ILGenerator il)
    {
        foreach (var stmt in node.Body)
        {
            _methodCompiler.StatementEmitter.Visit(stmt, il);
        }
        
        Visit(node.Value, il);
    }

    private void EmitConstant(Constant constant, ILGenerator il)
    {
        switch (constant)
        {
            case IntConstant intConst:
                il.Emit(OpCodes.Ldc_I8, intConst.Value);
                break;
            case DoubleConstant doubleConst:
                il.Emit(OpCodes.Ldc_R8, doubleConst.Value);
                break;
            case BoolConstant boolConst:
                il.Emit(boolConst.Value ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
                break;
            case StringConstant stringConst:
                il.Emit(OpCodes.Ldstr, stringConst.Value ?? "");
                break;
            case NullConstant:
                il.Emit(OpCodes.Ldnull);
                break;
            case SymbolConstant symbolConst:
                il.Emit(OpCodes.Ldstr, symbolConst.Value ?? "");
                break;
            default:
                il.Emit(OpCodes.Ldnull);
                break;
        }
    }
}
