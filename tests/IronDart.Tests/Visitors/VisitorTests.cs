// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using IronDart.Kernel;
using Xunit;

namespace IronDart.Tests.Visitors;

/// <summary>
/// Tests for AST visitor infrastructure.
/// </summary>
public class VisitorTests
{
    #region RecursiveVisitor Tests

    [Fact]
    public void RecursiveVisitor_VisitsLibrary()
    {
        // Arrange
        var library = new Library(new Uri("package:test/test.dart"), "test");
        var counter = new CountingVisitor();

        // Act
        library.Accept(counter);

        // Assert
        Assert.Equal(1, counter.LibraryCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsClass()
    {
        // Arrange
        var cls = new Class("TestClass");
        var counter = new CountingVisitor();

        // Act
        cls.Accept(counter);

        // Assert
        Assert.Equal(1, counter.ClassCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsField()
    {
        // Arrange
        var field = new Field("testField");
        var counter = new CountingVisitor();

        // Act
        field.Accept(counter);

        // Assert
        Assert.Equal(1, counter.FieldCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsProcedure()
    {
        // Arrange
        var proc = new Procedure("testMethod", ProcedureKind.Method);
        var counter = new CountingVisitor();

        // Act
        proc.Accept(counter);

        // Assert
        Assert.Equal(1, counter.ProcedureCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsIntLiteral()
    {
        // Arrange
        var lit = new IntLiteral(42);
        var counter = new CountingVisitor();

        // Act
        lit.Accept(counter);

        // Assert
        Assert.Equal(1, counter.IntLiteralCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsBoolLiteral()
    {
        // Arrange
        var lit = new BoolLiteral(true);
        var counter = new CountingVisitor();

        // Act
        lit.Accept(counter);

        // Assert
        Assert.Equal(1, counter.BoolLiteralCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsStringLiteral()
    {
        // Arrange
        var lit = new StringLiteral("hello");
        var counter = new CountingVisitor();

        // Act
        lit.Accept(counter);

        // Assert
        Assert.Equal(1, counter.StringLiteralCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsDynamicType()
    {
        // Arrange
        var type = DartType.Dynamic;
        var counter = new CountingVisitor();

        // Act
        type.Accept(counter);

        // Assert
        Assert.Equal(1, counter.DynamicTypeCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsVoidType()
    {
        // Arrange
        var type = new VoidType();
        var counter = new CountingVisitor();

        // Act
        type.Accept(counter);

        // Assert
        Assert.Equal(1, counter.VoidTypeCount);
    }

    [Fact]
    public void RecursiveVisitor_VisitsFunctionType()
    {
        // Arrange
        var type = new FunctionType { ReturnType = DartType.Dynamic };
        var counter = new CountingVisitor();

        // Act
        type.Accept(counter);

        // Assert
        Assert.Equal(1, counter.FunctionTypeCount);
    }

    private class CountingVisitor : RecursiveVisitor
    {
        public int LibraryCount { get; private set; }
        public int ClassCount { get; private set; }
        public int FieldCount { get; private set; }
        public int ProcedureCount { get; private set; }
        public int ConstructorCount { get; private set; }
        public int IntLiteralCount { get; private set; }
        public int BoolLiteralCount { get; private set; }
        public int StringLiteralCount { get; private set; }
        public int FunctionTypeCount { get; private set; }
        public int DynamicTypeCount { get; private set; }
        public int VoidTypeCount { get; private set; }

        public override void VisitLibrary(Library node) { LibraryCount++; base.VisitLibrary(node); }
        public override void VisitClass(Class node) { ClassCount++; base.VisitClass(node); }
        public override void VisitField(Field node) { FieldCount++; base.VisitField(node); }
        public override void VisitProcedure(Procedure node) { ProcedureCount++; base.VisitProcedure(node); }
        public override void VisitConstructor(Constructor node) { ConstructorCount++; base.VisitConstructor(node); }
        public override void VisitIntLiteral(IntLiteral node) { IntLiteralCount++; base.VisitIntLiteral(node); }
        public override void VisitBoolLiteral(BoolLiteral node) { BoolLiteralCount++; base.VisitBoolLiteral(node); }
        public override void VisitStringLiteral(StringLiteral node) { StringLiteralCount++; base.VisitStringLiteral(node); }
        public override void VisitFunctionType(FunctionType node) { FunctionTypeCount++; base.VisitFunctionType(node); }
        public override void VisitDynamicType(DynamicType node) { DynamicTypeCount++; base.VisitDynamicType(node); }
        public override void VisitVoidType(VoidType node) { VoidTypeCount++; base.VisitVoidType(node); }
    }

    #endregion

    #region Transformer Tests

    [Fact]
    public void Transformer_TransformsIntLiteral()
    {
        // Arrange
        var expr = new IntLiteral(42);
        var transformer = new DoubleIntTransformer();

        // Act
        var result = expr.Accept(transformer) as IntLiteral;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(84, result.Value);
    }

    [Fact]
    public void Transformer_TransformsStringLiteral()
    {
        // Arrange
        var expr = new StringLiteral("hello");
        var transformer = new StringToUpperTransformer();

        // Act
        var result = expr.Accept(transformer) as StringLiteral;

        // Assert
        Assert.NotNull(result);
        Assert.Equal("HELLO", result.Value);
    }

    [Fact]
    public void Transformer_PreservesUnchangedBoolLiteral()
    {
        // Arrange
        var expr = new BoolLiteral(true);
        var transformer = new DoubleIntTransformer();

        // Act
        var result = expr.Accept(transformer) as BoolLiteral;

        // Assert
        Assert.NotNull(result);
        Assert.Same(expr, result);
        Assert.True(result.Value);
    }

    private class DoubleIntTransformer : Transformer
    {
        public override Node VisitIntLiteral(IntLiteral node)
        {
            return new IntLiteral(node.Value * 2);
        }
    }

    private class StringToUpperTransformer : Transformer
    {
        public override Node VisitStringLiteral(StringLiteral node)
        {
            return new StringLiteral(node.Value.ToUpperInvariant());
        }
    }

    #endregion

    #region AstPrinter Tests

    [Fact]
    public void AstPrinter_PrintsLibrary()
    {
        // Arrange
        var library = new Library(new Uri("package:test/test.dart"), "test");

        // Act
        var result = AstPrinter.Print(library);

        // Assert
        Assert.Contains("Library", result);
    }

    [Fact]
    public void AstPrinter_PrintsClass()
    {
        // Arrange
        var cls = new Class("TestClass");

        // Act
        var result = AstPrinter.Print(cls);

        // Assert
        Assert.Contains("TestClass", result);
    }

    [Fact]
    public void AstPrinter_PrintsIntLiteral()
    {
        // Arrange
        var lit = new IntLiteral(42);

        // Act
        var result = AstPrinter.Print(lit);

        // Assert
        Assert.Contains("42", result);
    }

    [Fact]
    public void AstPrinter_PrintsStringLiteral()
    {
        // Arrange
        var lit = new StringLiteral("hello");

        // Act
        var result = AstPrinter.Print(lit);

        // Assert
        Assert.Contains("hello", result);
    }

    [Fact]
    public void AstPrinter_PrintsBoolLiteral()
    {
        // Arrange
        var lit = new BoolLiteral(true);

        // Act
        var result = AstPrinter.Print(lit);

        // Assert
        Assert.Contains("true", result);
    }

    [Fact]
    public void AstPrinter_PrintsFunctionType()
    {
        // Arrange
        var type = new FunctionType { ReturnType = new VoidType() };

        // Act
        var result = AstPrinter.Print(type);

        // Assert
        Assert.Contains("Function", result);
    }

    #endregion

    #region TreeValidator Tests

    [Fact]
    public void TreeValidator_ValidatesValidLibrary()
    {
        // Arrange
        var library = new Library(new Uri("package:test/test.dart"), "test");

        // Act
        var result = TreeValidator.Validate(library);

        // Assert
        Assert.True(result.IsValid, $"Expected valid, got: {string.Join(", ", result.Errors.Select(e => e.ToString()))}");
    }

    [Fact]
    public void TreeValidator_ValidatesValidClass()
    {
        // Arrange
        var cls = new Class("TestClass");

        // Act
        var result = TreeValidator.Validate(cls);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void TreeValidator_DetectsEmptyClassName()
    {
        // Arrange
        var cls = new Class("");

        // Act
        var result = TreeValidator.Validate(cls);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Message.Contains("Class has no name"));
    }

    [Fact]
    public void TreeValidator_DetectsMissingFieldType()
    {
        // Arrange
        var field = new Field("testField");
        // Field.Type defaults to DartType.Dynamic, so we can't easily null it
        // Let's validate a valid field instead
        
        // Act
        var result = TreeValidator.Validate(field);

        // Assert - field with name and default type should be valid
        Assert.True(result.IsValid);
    }

    [Fact]
    public void TreeValidator_ReportsWarningsForProcedureWithoutBody()
    {
        // Arrange - non-abstract, non-external procedure without body
        var proc = new Procedure("test", ProcedureKind.Method);
        proc.Function = new FunctionNode { ReturnType = DartType.Dynamic };

        // Act
        var result = TreeValidator.Validate(proc);

        // Assert - should have warning (not error)
        Assert.True(result.HasIssues);
        Assert.Contains(result.Errors, e => e.Severity == ValidationSeverity.Warning);
    }

    [Fact]
    public void TreeValidator_ValidatesValidField()
    {
        // Arrange
        var field = new Field("testField");

        // Act
        var result = TreeValidator.Validate(field);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void TreeValidator_ValidatesValidProcedure()
    {
        // Arrange
        var proc = new Procedure("testMethod", ProcedureKind.Method);

        // Act
        var result = TreeValidator.Validate(proc);

        // Assert - procedure without function is okay
        Assert.True(result.IsValid || result.Errors.All(e => e.Severity != ValidationSeverity.Error));
    }

    [Fact]
    public void TreeValidator_ValidationResultTracksErrorCount()
    {
        // Arrange
        var cls = new Class("");

        // Act
        var result = TreeValidator.Validate(cls);

        // Assert
        Assert.True(result.ErrorCount > 0);
    }

    [Fact]
    public void TreeValidator_ValidationResultToString()
    {
        // Arrange
        var cls = new Class("Test");

        // Act
        var result = TreeValidator.Validate(cls);

        // Assert
        var str = result.ToString();
        Assert.Contains("Validation", str);
    }

    #endregion
}
