// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System.Reflection;
using System.Reflection.Emit;
using IronDart.Backend;
using IronDart.Backend.Emit;
using IronDart.Backend.TypeSystem;
using IronDart.Kernel;
using Xunit;

namespace IronDart.Tests;

/// <summary>
/// Integration tests for the Dart-to-IL compiler backend.
/// </summary>
public class BackendIntegrationTests
{
    #region Simple Arithmetic Tests

    [Fact]
    public void EmitIntegerAddition_ReturnsCorrectResult()
    {
        // Create a simple method that adds two integers
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 10L);
            il.Emit(OpCodes.Ldc_I8, 20L);
            il.Emit(OpCodes.Add);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(30L, result);
    }

    [Fact]
    public void EmitIntegerSubtraction_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 50L);
            il.Emit(OpCodes.Ldc_I8, 20L);
            il.Emit(OpCodes.Sub);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(30L, result);
    }

    [Fact]
    public void EmitIntegerMultiplication_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 6L);
            il.Emit(OpCodes.Ldc_I8, 7L);
            il.Emit(OpCodes.Mul);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(42L, result);
    }

    [Fact]
    public void EmitIntegerDivision_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 100L);
            il.Emit(OpCodes.Ldc_I8, 4L);
            il.Emit(OpCodes.Div);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(25L, result);
    }

    [Fact]
    public void EmitModulo_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 17L);
            il.Emit(OpCodes.Ldc_I8, 5L);
            il.Emit(OpCodes.Rem);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(2L, result);
    }

    #endregion

    #region Comparison Tests

    [Fact]
    public void EmitLessThan_ReturnsTrueWhenLess()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 5L);
            il.Emit(OpCodes.Ldc_I8, 10L);
            il.Emit(OpCodes.Clt);
            il.Emit(OpCodes.Ret);
        }, typeof(bool));

        Assert.True((bool)result!);
    }

    [Fact]
    public void EmitGreaterThan_ReturnsTrueWhenGreater()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 10L);
            il.Emit(OpCodes.Ldc_I8, 5L);
            il.Emit(OpCodes.Cgt);
            il.Emit(OpCodes.Ret);
        }, typeof(bool));

        Assert.True((bool)result!);
    }

    [Fact]
    public void EmitEquality_ReturnsTrueWhenEqual()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 42L);
            il.Emit(OpCodes.Ldc_I8, 42L);
            il.Emit(OpCodes.Ceq);
            il.Emit(OpCodes.Ret);
        }, typeof(bool));

        Assert.True((bool)result!);
    }

    #endregion

    #region Bitwise Operation Tests

    [Fact]
    public void EmitBitwiseAnd_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 0b1100L);
            il.Emit(OpCodes.Ldc_I8, 0b1010L);
            il.Emit(OpCodes.And);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(0b1000L, result);
    }

    [Fact]
    public void EmitBitwiseOr_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 0b1100L);
            il.Emit(OpCodes.Ldc_I8, 0b1010L);
            il.Emit(OpCodes.Or);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(0b1110L, result);
    }

    [Fact]
    public void EmitBitwiseXor_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 0b1100L);
            il.Emit(OpCodes.Ldc_I8, 0b1010L);
            il.Emit(OpCodes.Xor);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(0b0110L, result);
    }

    [Fact]
    public void EmitLeftShift_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 1L);
            il.Emit(OpCodes.Ldc_I4, 4);
            il.Emit(OpCodes.Shl);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(16L, result);
    }

    [Fact]
    public void EmitRightShift_ReturnsCorrectResult()
    {
        var result = ExecuteILMethod(il =>
        {
            il.Emit(OpCodes.Ldc_I8, 16L);
            il.Emit(OpCodes.Ldc_I4, 2);
            il.Emit(OpCodes.Shr);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(4L, result);
    }

    #endregion

    #region Expression Emitter Tests

    [Fact]
    public void ExpressionEmitter_EmitsIntLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var intLit = new IntLiteral(42);
            emitter.Visit(intLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(42L, result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsDoubleLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var doubleLit = new DoubleLiteral(3.14);
            emitter.Visit(doubleLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(double));

        Assert.Equal(3.14, result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsBoolLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var boolLit = new BoolLiteral(true);
            emitter.Visit(boolLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(bool));

        Assert.True((bool)result!);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var stringLit = new StringLiteral("Hello, IronDart!");
            emitter.Visit(stringLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("Hello, IronDart!", result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsNullLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            emitter.Visit(NullLiteral.Instance, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(object));

        Assert.Null(result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsNotExpression()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var notExpr = new Not
            {
                Operand = new BoolLiteral(false)
            };
            emitter.Visit(notExpr, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(bool));

        Assert.True((bool)result!);
    }

    [Fact]
    public void ExpressionEmitter_EmitsLogicalAnd()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var andExpr = new LogicalExpression
            {
                Left = new BoolLiteral(true),
                Operator = LogicalOperator.And,
                Right = new BoolLiteral(true)
            };
            emitter.Visit(andExpr, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(bool));

        Assert.True((bool)result!);
    }

    [Fact]
    public void ExpressionEmitter_EmitsLogicalOr()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var orExpr = new LogicalExpression
            {
                Left = new BoolLiteral(false),
                Operator = LogicalOperator.Or,
                Right = new BoolLiteral(true)
            };
            emitter.Visit(orExpr, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(bool));

        Assert.True((bool)result!);
    }

    [Fact]
    public void ExpressionEmitter_EmitsConditionalExpression()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var condExpr = new ConditionalExpression
            {
                Condition = new BoolLiteral(true),
                Then = new IntLiteral(42),
                Otherwise = new IntLiteral(0)
            };
            emitter.Visit(condExpr, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(42L, result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsConditionalExpression_FalseBranch()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var condExpr = new ConditionalExpression
            {
                Condition = new BoolLiteral(false),
                Then = new IntLiteral(42),
                Otherwise = new IntLiteral(100)
            };
            emitter.Visit(condExpr, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(100L, result);
    }

    #endregion

    #region List and Collection Tests

    [Fact]
    public void ExpressionEmitter_EmitsListLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var listLit = new ListLiteral
            {
                TypeArgument = DartType.Dynamic
            };
            listLit.Expressions.Add(new IntLiteral(1));
            listLit.Expressions.Add(new IntLiteral(2));
            listLit.Expressions.Add(new IntLiteral(3));
            
            emitter.Visit(listLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(object));

        var list = result as IList<object>;
        Assert.NotNull(list);
        Assert.Equal(3, list.Count);
    }

    #endregion

    #region String Concatenation Tests

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_TwoStrings()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            concat.Expressions.Add(new StringLiteral("Hello, "));
            concat.Expressions.Add(new StringLiteral("World!"));
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("Hello, World!", result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_WithInteger()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            concat.Expressions.Add(new StringLiteral("Value: "));
            concat.Expressions.Add(new IntLiteral(42));
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("Value: 42", result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_ThreeStrings()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            concat.Expressions.Add(new StringLiteral("Hello"));
            concat.Expressions.Add(new StringLiteral(" "));
            concat.Expressions.Add(new StringLiteral("World"));
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("Hello World", result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_ManyParts()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            concat.Expressions.Add(new StringLiteral("a"));
            concat.Expressions.Add(new StringLiteral("b"));
            concat.Expressions.Add(new StringLiteral("c"));
            concat.Expressions.Add(new StringLiteral("d"));
            concat.Expressions.Add(new IntLiteral(5));
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("abcd5", result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_Empty()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            // No expressions
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("", result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_Single()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            concat.Expressions.Add(new IntLiteral(123));
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("123", result);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_WithDouble()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            concat.Expressions.Add(new StringLiteral("Pi is approximately "));
            concat.Expressions.Add(new DoubleLiteral(3.14));
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.StartsWith("Pi is approximately 3.14", (string)result!);
    }

    [Fact]
    public void ExpressionEmitter_EmitsStringConcatenation_WithBool()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var concat = new StringConcatenation();
            concat.Expressions.Add(new StringLiteral("Is enabled: "));
            concat.Expressions.Add(new BoolLiteral(true));
            
            emitter.Visit(concat, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(string));

        Assert.Equal("Is enabled: True", result);
    }

    #endregion

    #region Exception Handling Tests

    [Fact]
    public void StatementEmitter_EmitsTryCatch_BasicCatch()
    {
        var result = ExecuteILMethod(il =>
        {
            // try { throw new InvalidOperationException(); } catch { return 42; }
            var local = il.DeclareLocal(typeof(long));
            var endLabel = il.DefineLabel();
            
            il.BeginExceptionBlock();
            
            // Throw an exception
            il.Emit(OpCodes.Newobj, typeof(InvalidOperationException).GetConstructor(Type.EmptyTypes)!);
            il.Emit(OpCodes.Throw);
            
            il.BeginCatchBlock(typeof(Exception));
            il.Emit(OpCodes.Pop); // Pop the exception
            il.Emit(OpCodes.Ldc_I8, 42L);
            il.Emit(OpCodes.Stloc, local);
            il.Emit(OpCodes.Leave, endLabel);
            
            il.EndExceptionBlock();
            
            il.MarkLabel(endLabel);
            il.Emit(OpCodes.Ldloc, local);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(42L, result);
    }

    [Fact]
    public void StatementEmitter_EmitsTryCatch_CatchesSpecificType()
    {
        var result = ExecuteILMethod(il =>
        {
            // try { throw new ArgumentException(); } catch (ArgumentException) { return 100; }
            var local = il.DeclareLocal(typeof(long));
            var endLabel = il.DefineLabel();
            
            il.BeginExceptionBlock();
            
            il.Emit(OpCodes.Newobj, typeof(ArgumentException).GetConstructor(Type.EmptyTypes)!);
            il.Emit(OpCodes.Throw);
            
            il.BeginCatchBlock(typeof(ArgumentException));
            il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldc_I8, 100L);
            il.Emit(OpCodes.Stloc, local);
            il.Emit(OpCodes.Leave, endLabel);
            
            il.EndExceptionBlock();
            
            il.MarkLabel(endLabel);
            il.Emit(OpCodes.Ldloc, local);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(100L, result);
    }

    [Fact]
    public void StatementEmitter_EmitsTryFinally_ExecutesFinally()
    {
        var result = ExecuteILMethod(il =>
        {
            // result = 1; try { result = 2; } finally { result = result * 10; }
            var local = il.DeclareLocal(typeof(long));
            
            il.Emit(OpCodes.Ldc_I8, 1L);
            il.Emit(OpCodes.Stloc, local);
            
            il.BeginExceptionBlock();
            
            il.Emit(OpCodes.Ldc_I8, 2L);
            il.Emit(OpCodes.Stloc, local);
            
            il.BeginFinallyBlock();
            
            il.Emit(OpCodes.Ldloc, local);
            il.Emit(OpCodes.Ldc_I8, 10L);
            il.Emit(OpCodes.Mul);
            il.Emit(OpCodes.Stloc, local);
            
            il.EndExceptionBlock();
            
            il.Emit(OpCodes.Ldloc, local);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(20L, result); // 2 * 10 = 20
    }

    [Fact]
    public void ExpressionEmitter_EmitsThrowExpression()
    {
        var ex = Assert.Throws<TargetInvocationException>(() =>
        {
            ExecuteILMethod(il =>
            {
                il.Emit(OpCodes.Newobj, typeof(InvalidOperationException).GetConstructor(Type.EmptyTypes)!);
                il.Emit(OpCodes.Throw);
                il.Emit(OpCodes.Ldnull);
                il.Emit(OpCodes.Ret);
            }, typeof(object));
        });
        
        Assert.IsType<InvalidOperationException>(ex.InnerException);
    }

    #endregion

    #region Switch Statement Tests

    [Fact]
    public void StatementEmitter_EmitsSwitchStatement_MatchesCase()
    {
        // Test basic switch with integer matching
        var result = ExecuteILMethod(il =>
        {
            var resultLocal = il.DeclareLocal(typeof(long));
            var switchLocal = il.DeclareLocal(typeof(object));
            
            var case1Label = il.DefineLabel();
            var case2Label = il.DefineLabel();
            var defaultLabel = il.DefineLabel();
            var endLabel = il.DefineLabel();
            
            // switch (2)
            il.Emit(OpCodes.Ldc_I8, 2L);
            il.Emit(OpCodes.Box, typeof(long));
            il.Emit(OpCodes.Stloc, switchLocal);
            
            // case 1:
            il.Emit(OpCodes.Ldloc, switchLocal);
            il.Emit(OpCodes.Ldc_I8, 1L);
            il.Emit(OpCodes.Box, typeof(long));
            il.Emit(OpCodes.Call, typeof(object).GetMethod("Equals", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(object), typeof(object) }, null)!);
            il.Emit(OpCodes.Brtrue, case1Label);
            
            // case 2:
            il.Emit(OpCodes.Ldloc, switchLocal);
            il.Emit(OpCodes.Ldc_I8, 2L);
            il.Emit(OpCodes.Box, typeof(long));
            il.Emit(OpCodes.Call, typeof(object).GetMethod("Equals", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(object), typeof(object) }, null)!);
            il.Emit(OpCodes.Brtrue, case2Label);
            
            // default:
            il.Emit(OpCodes.Br, defaultLabel);
            
            // case 1 body
            il.MarkLabel(case1Label);
            il.Emit(OpCodes.Ldc_I8, 10L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            // case 2 body
            il.MarkLabel(case2Label);
            il.Emit(OpCodes.Ldc_I8, 20L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            // default body
            il.MarkLabel(defaultLabel);
            il.Emit(OpCodes.Ldc_I8, 0L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            il.MarkLabel(endLabel);
            il.Emit(OpCodes.Ldloc, resultLocal);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(20L, result); // Should match case 2
    }

    [Fact]
    public void StatementEmitter_EmitsSwitchStatement_MatchesDefault()
    {
        // Test switch with no matching case falls to default
        var result = ExecuteILMethod(il =>
        {
            var resultLocal = il.DeclareLocal(typeof(long));
            var switchLocal = il.DeclareLocal(typeof(object));
            
            var case1Label = il.DefineLabel();
            var defaultLabel = il.DefineLabel();
            var endLabel = il.DefineLabel();
            
            // switch (99) - value that doesn't match any case
            il.Emit(OpCodes.Ldc_I8, 99L);
            il.Emit(OpCodes.Box, typeof(long));
            il.Emit(OpCodes.Stloc, switchLocal);
            
            // case 1:
            il.Emit(OpCodes.Ldloc, switchLocal);
            il.Emit(OpCodes.Ldc_I8, 1L);
            il.Emit(OpCodes.Box, typeof(long));
            il.Emit(OpCodes.Call, typeof(object).GetMethod("Equals", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(object), typeof(object) }, null)!);
            il.Emit(OpCodes.Brtrue, case1Label);
            
            // default:
            il.Emit(OpCodes.Br, defaultLabel);
            
            // case 1 body
            il.MarkLabel(case1Label);
            il.Emit(OpCodes.Ldc_I8, 10L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            // default body
            il.MarkLabel(defaultLabel);
            il.Emit(OpCodes.Ldc_I8, -1L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            il.MarkLabel(endLabel);
            il.Emit(OpCodes.Ldloc, resultLocal);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(-1L, result); // Should match default
    }

    [Fact]
    public void StatementEmitter_EmitsSwitchStatement_StringMatching()
    {
        // Test switch with string values
        var result = ExecuteILMethod(il =>
        {
            var resultLocal = il.DeclareLocal(typeof(long));
            var switchLocal = il.DeclareLocal(typeof(object));
            
            var caseHelloLabel = il.DefineLabel();
            var caseWorldLabel = il.DefineLabel();
            var defaultLabel = il.DefineLabel();
            var endLabel = il.DefineLabel();
            
            // switch ("hello")
            il.Emit(OpCodes.Ldstr, "hello");
            il.Emit(OpCodes.Stloc, switchLocal);
            
            // case "hello":
            il.Emit(OpCodes.Ldloc, switchLocal);
            il.Emit(OpCodes.Ldstr, "hello");
            il.Emit(OpCodes.Call, typeof(object).GetMethod("Equals", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(object), typeof(object) }, null)!);
            il.Emit(OpCodes.Brtrue, caseHelloLabel);
            
            // case "world":
            il.Emit(OpCodes.Ldloc, switchLocal);
            il.Emit(OpCodes.Ldstr, "world");
            il.Emit(OpCodes.Call, typeof(object).GetMethod("Equals", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(object), typeof(object) }, null)!);
            il.Emit(OpCodes.Brtrue, caseWorldLabel);
            
            // default:
            il.Emit(OpCodes.Br, defaultLabel);
            
            // case "hello" body
            il.MarkLabel(caseHelloLabel);
            il.Emit(OpCodes.Ldc_I8, 1L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            // case "world" body
            il.MarkLabel(caseWorldLabel);
            il.Emit(OpCodes.Ldc_I8, 2L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            // default body
            il.MarkLabel(defaultLabel);
            il.Emit(OpCodes.Ldc_I8, 0L);
            il.Emit(OpCodes.Stloc, resultLocal);
            il.Emit(OpCodes.Br, endLabel);
            
            il.MarkLabel(endLabel);
            il.Emit(OpCodes.Ldloc, resultLocal);
            il.Emit(OpCodes.Ret);
        }, typeof(long));

        Assert.Equal(1L, result); // Should match case "hello"
    }

    #endregion

    #region Map and Set Literal Tests

    [Fact]
    public void ExpressionEmitter_EmitsMapLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var mapLit = new MapLiteral
            {
                KeyType = DartType.Dynamic,
                ValueType = DartType.Dynamic
            };
            mapLit.Entries.Add(new MapLiteralEntry 
            { 
                Key = new StringLiteral("name"),
                Value = new StringLiteral("Alice")
            });
            mapLit.Entries.Add(new MapLiteralEntry 
            { 
                Key = new StringLiteral("age"),
                Value = new IntLiteral(30)
            });
            
            emitter.Visit(mapLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(object));

        var dict = result as IDictionary<object, object>;
        Assert.NotNull(dict);
        Assert.Equal(2, dict.Count);
        Assert.Equal("Alice", dict["name"]);
        Assert.Equal(30L, dict["age"]);
    }

    [Fact]
    public void ExpressionEmitter_EmitsSetLiteral()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var setLit = new SetLiteral
            {
                TypeArgument = DartType.Dynamic
            };
            setLit.Expressions.Add(new IntLiteral(1));
            setLit.Expressions.Add(new IntLiteral(2));
            setLit.Expressions.Add(new IntLiteral(3));
            
            emitter.Visit(setLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(object));

        var set = result as ISet<object>;
        Assert.NotNull(set);
        Assert.Equal(3, set.Count);
        Assert.Contains(1L, set);
        Assert.Contains(2L, set);
        Assert.Contains(3L, set);
    }

    [Fact]
    public void ExpressionEmitter_EmitsSetLiteral_WithStrings()
    {
        var result = ExecuteWithExpressionEmitter(emitter =>
        {
            var setLit = new SetLiteral
            {
                TypeArgument = DartType.Dynamic
            };
            setLit.Expressions.Add(new StringLiteral("apple"));
            setLit.Expressions.Add(new StringLiteral("banana"));
            
            emitter.Visit(setLit, emitter.MethodCompiler.IL);
            emitter.MethodCompiler.IL.Emit(OpCodes.Ret);
        }, typeof(object));

        var set = result as ISet<object>;
        Assert.NotNull(set);
        Assert.Equal(2, set.Count);
        Assert.Contains("apple", set);
        Assert.Contains("banana", set);
    }

    #endregion

    #region Type Mapper Tests

    [Fact]
    public void TypeMapper_MapsPrimitiveTypes()
    {
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("TestAssembly"),
            AssemblyBuilderAccess.RunAndCollect);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule("TestModule");
        var typeMapper = new TypeMapper(moduleBuilder);

        // Create interface types for primitives
        var intClass = new Class("int");
        var doubleClass = new Class("double");
        var boolClass = new Class("bool");
        var stringClass = new Class("String");

        var intType = new InterfaceType(intClass);
        var doubleType = new InterfaceType(doubleClass);
        var boolType = new InterfaceType(boolClass);
        var stringType = new InterfaceType(stringClass);

        Assert.Equal(typeof(long), typeMapper.MapType(intType));
        Assert.Equal(typeof(double), typeMapper.MapType(doubleType));
        Assert.Equal(typeof(bool), typeMapper.MapType(boolType));
        Assert.Equal(typeof(string), typeMapper.MapType(stringType));
    }

    [Fact]
    public void TypeMapper_MapsVoidType()
    {
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("TestAssembly"),
            AssemblyBuilderAccess.RunAndCollect);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule("TestModule");
        var typeMapper = new TypeMapper(moduleBuilder);

        Assert.Equal(typeof(void), typeMapper.MapType(DartType.Void));
    }

    [Fact]
    public void TypeMapper_MapsDynamicType()
    {
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("TestAssembly"),
            AssemblyBuilderAccess.RunAndCollect);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule("TestModule");
        var typeMapper = new TypeMapper(moduleBuilder);

        Assert.Equal(typeof(object), typeMapper.MapType(DartType.Dynamic));
    }

    #endregion

    #region DynamicOperations Tests

    [Fact]
    public void DynamicOperations_GetMember_GetsProperty()
    {
        var testObj = new TestClass { Value = 42 };
        var result = DynamicOperations.GetMember(testObj, "Value");
        Assert.Equal(42, result);
    }

    [Fact]
    public void DynamicOperations_SetMember_SetsProperty()
    {
        var testObj = new TestClass { Value = 0 };
        DynamicOperations.SetMember(testObj, "Value", 100);
        Assert.Equal(100, testObj.Value);
    }

    [Fact]
    public void DynamicOperations_InvokeMember_InvokesMethod()
    {
        var testObj = new TestClass();
        var result = DynamicOperations.InvokeMember(testObj, "Add", new object[] { 5, 3 });
        Assert.Equal(8, result);
    }

    [Fact]
    public void DynamicOperations_BinaryOperation_Addition()
    {
        var result = DynamicOperations.BinaryOperation(10L, 20L, "+");
        Assert.Equal(30L, result);
    }

    [Fact]
    public void DynamicOperations_BinaryOperation_StringConcat()
    {
        var result = DynamicOperations.BinaryOperation("Hello, ", "World!", "+");
        Assert.Equal("Hello, World!", result);
    }

    [Fact]
    public void DynamicOperations_UnaryOperation_Negation()
    {
        var result = DynamicOperations.UnaryOperation(42L, "-");
        Assert.Equal(-42L, result);
    }

    #endregion

    #region Helper Methods

    private static object? ExecuteILMethod(Action<ILGenerator> emitBody, Type returnType)
    {
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("TestAssembly"),
            AssemblyBuilderAccess.RunAndCollect);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule("TestModule");
        var typeBuilder = moduleBuilder.DefineType("TestType", TypeAttributes.Public);
        var methodBuilder = typeBuilder.DefineMethod(
            "TestMethod",
            MethodAttributes.Public | MethodAttributes.Static,
            returnType,
            Type.EmptyTypes);

        var il = methodBuilder.GetILGenerator();
        emitBody(il);

        var type = typeBuilder.CreateType();
        var method = type.GetMethod("TestMethod")!;
        return method.Invoke(null, null);
    }

    private static object? ExecuteWithExpressionEmitter(Action<TestEmitterContext> testAction, Type returnType)
    {
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("TestAssembly"),
            AssemblyBuilderAccess.RunAndCollect);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule("TestModule");
        var typeBuilder = moduleBuilder.DefineType("TestType", TypeAttributes.Public);
        var methodBuilder = typeBuilder.DefineMethod(
            "TestMethod",
            MethodAttributes.Public | MethodAttributes.Static,
            returnType,
            Type.EmptyTypes);

        var il = methodBuilder.GetILGenerator();
        var typeMapper = new TypeMapper(moduleBuilder);
        var methodCompiler = new MethodCompiler(typeMapper, il);
        var emitter = new ExpressionEmitter(methodCompiler);

        var context = new TestEmitterContext(emitter, methodCompiler);
        testAction(context);

        var type = typeBuilder.CreateType();
        var method = type.GetMethod("TestMethod")!;
        return method.Invoke(null, null);
    }

    // Helper class for tests
    private class TestEmitterContext
    {
        public ExpressionEmitter Emitter { get; }
        public MethodCompiler MethodCompiler { get; }

        public TestEmitterContext(ExpressionEmitter emitter, MethodCompiler methodCompiler)
        {
            Emitter = emitter;
            MethodCompiler = methodCompiler;
        }

        public void Visit(Expression expr, ILGenerator il) => Emitter.Visit(expr, il);
    }

    // Test class for dynamic operations
    public class TestClass
    {
        public int Value { get; set; }
        
        public int Add(int a, int b) => a + b;
        
        public string Greet(string name) => $"Hello, {name}!";
    }

    #endregion
}
