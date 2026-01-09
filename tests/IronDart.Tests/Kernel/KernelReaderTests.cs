// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Xunit;

namespace IronDart.Kernel.Tests;

/// <summary>
/// Tests for the Kernel binary reader.
/// </summary>
public class KernelReaderTests
{
    [Fact]
    public void ReadComponent_WithInvalidMagic_ThrowsInvalidDataException()
    {
        // Arrange
        var reader = new KernelReader();
        var invalidData = new byte[] { 0x00, 0x00, 0x00, 0x00 }; // Invalid magic

        // Act & Assert
        Assert.Throws<InvalidDataException>(() => reader.ReadComponentFromBytes(invalidData));
    }

    [Fact]
    public void ReadComponent_WithValidMagic_ReadsFormatVersion()
    {
        // Arrange
        var reader = new KernelReader();
        
        // Build a minimal valid component header
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        
        // Magic number (big-endian, as per Kernel binary format)
        writer.Write((byte)0x90);
        writer.Write((byte)0xAB);
        writer.Write((byte)0xCD);
        writer.Write((byte)0xEF);
        
        // Format version (4 bytes big-endian, as per current format)
        writer.Write((byte)0x00);
        writer.Write((byte)0x00);
        writer.Write((byte)0x00);
        writer.Write((byte)100);
        
        // SDK hash (10 ASCII characters)
        writer.Write("testSDK123".ToCharArray().Select(c => (byte)c).ToArray());
        
        // Add minimal padding for the component data reader
        // The reader will try to read component index from end of file
        // For this test, we just need the header to be valid
        for (int i = 0; i < 20; i++)
        {
            writer.Write((byte)0x00);
        }
        
        stream.Position = 0;

        // Act - this validates the header parsing
        var component = reader.ReadComponent(stream);
        
        // Assert
        Assert.Equal(100, component.FormatVersion);
        Assert.Equal("testSDK123", component.SdkHash);
    }

    [Fact]
    public void ReadComponentFromFile_WithNonExistentFile_ThrowsException()
    {
        // Arrange
        var reader = new KernelReader();

        // Act & Assert - throws either FileNotFoundException or DirectoryNotFoundException
        Assert.ThrowsAny<IOException>(() => 
            reader.ReadComponentFromFile("/nonexistent/path/test.dill"));
    }
}

/// <summary>
/// Tests for Kernel AST expression classes.
/// </summary>
public class KernelExpressionTests
{
    [Fact]
    public void IntLiteral_StoresValue()
    {
        var literal = new IntLiteral(42);
        Assert.Equal(42, literal.Value);
    }

    [Fact]
    public void DoubleLiteral_StoresValue()
    {
        var literal = new DoubleLiteral(3.14);
        Assert.Equal(3.14, literal.Value);
    }

    [Fact]
    public void BoolLiteral_StoresValue()
    {
        var trueLiteral = new BoolLiteral(true);
        var falseLiteral = new BoolLiteral(false);
        
        Assert.True(trueLiteral.Value);
        Assert.False(falseLiteral.Value);
    }

    [Fact]
    public void StringLiteral_StoresValue()
    {
        var literal = new StringLiteral("Hello, World!");
        Assert.Equal("Hello, World!", literal.Value);
    }

    [Fact]
    public void NullLiteral_IsSingleton()
    {
        var null1 = NullLiteral.Instance;
        var null2 = NullLiteral.Instance;
        
        Assert.Same(null1, null2);
    }

    [Fact]
    public void ThisExpression_IsSingleton()
    {
        var this1 = ThisExpression.Instance;
        var this2 = ThisExpression.Instance;
        
        Assert.Same(this1, this2);
    }

    [Fact]
    public void SymbolLiteral_StoresValue()
    {
        var literal = new SymbolLiteral("mySymbol");
        Assert.Equal("mySymbol", literal.Value);
    }

    [Fact]
    public void ListLiteral_CanAddExpressions()
    {
        var list = new ListLiteral();
        list.Expressions.Add(new IntLiteral(1));
        list.Expressions.Add(new IntLiteral(2));
        list.Expressions.Add(new IntLiteral(3));
        
        Assert.Equal(3, list.Expressions.Count);
    }

    [Fact]
    public void MapLiteral_CanAddEntries()
    {
        var map = new MapLiteral();
        map.Entries.Add(new MapLiteralEntry
        {
            Key = new StringLiteral("key"),
            Value = new IntLiteral(42),
        });
        
        Assert.Single(map.Entries);
    }

    [Fact]
    public void ConditionalExpression_StoresComponents()
    {
        var conditional = new ConditionalExpression
        {
            Condition = new BoolLiteral(true),
            Then = new IntLiteral(1),
            Otherwise = new IntLiteral(0),
        };
        
        Assert.IsType<BoolLiteral>(conditional.Condition);
        Assert.IsType<IntLiteral>(conditional.Then);
        Assert.IsType<IntLiteral>(conditional.Otherwise);
    }

    [Fact]
    public void LogicalExpression_StoresOperator()
    {
        var andExpr = new LogicalExpression
        {
            Left = new BoolLiteral(true),
            Operator = LogicalOperator.And,
            Right = new BoolLiteral(false),
        };
        
        var orExpr = new LogicalExpression
        {
            Left = new BoolLiteral(true),
            Operator = LogicalOperator.Or,
            Right = new BoolLiteral(false),
        };
        
        Assert.Equal(LogicalOperator.And, andExpr.Operator);
        Assert.Equal(LogicalOperator.Or, orExpr.Operator);
    }

    [Fact]
    public void Not_StoresOperand()
    {
        var not = new Not
        {
            Operand = new BoolLiteral(true),
        };
        
        Assert.IsType<BoolLiteral>(not.Operand);
    }

    [Fact]
    public void Throw_StoresExpression()
    {
        var throwExpr = new Throw
        {
            Expression = new StringLiteral("Error message"),
        };
        
        Assert.IsType<StringLiteral>(throwExpr.Expression);
    }

    [Fact]
    public void VariableGet_StoresVariable()
    {
        var variable = new VariableDeclaration { Name = "x" };
        var get = new VariableGet
        {
            Variable = variable,
        };
        
        Assert.Same(variable, get.Variable);
    }

    [Fact]
    public void VariableSet_StoresVariableAndValue()
    {
        var variable = new VariableDeclaration { Name = "x" };
        var set = new VariableSet
        {
            Variable = variable,
            Value = new IntLiteral(42),
        };
        
        Assert.Same(variable, set.Variable);
        Assert.IsType<IntLiteral>(set.Value);
    }
}

/// <summary>
/// Tests for Kernel AST constant classes.
/// </summary>
public class KernelConstantTests
{
    [Fact]
    public void NullConstant_IsSingleton()
    {
        var null1 = NullConstant.Instance;
        var null2 = NullConstant.Instance;
        
        Assert.Same(null1, null2);
        Assert.Equal(DartType.Null, null1.Type);
    }

    [Fact]
    public void BoolConstant_HasStaticInstances()
    {
        Assert.True(BoolConstant.True.Value);
        Assert.False(BoolConstant.False.Value);
        Assert.Same(BoolConstant.True, BoolConstant.Of(true));
        Assert.Same(BoolConstant.False, BoolConstant.Of(false));
    }

    [Fact]
    public void IntConstant_StoresValue()
    {
        var constant = new IntConstant(12345);
        Assert.Equal(12345, constant.Value);
    }

    [Fact]
    public void DoubleConstant_StoresValue()
    {
        var constant = new DoubleConstant(3.14159);
        Assert.Equal(3.14159, constant.Value);
    }

    [Fact]
    public void StringConstant_StoresValue()
    {
        var constant = new StringConstant("test string");
        Assert.Equal("test string", constant.Value);
    }

    [Fact]
    public void ListConstant_CanAddEntries()
    {
        var constant = new ListConstant();
        constant.Entries.Add(new IntConstant(1));
        constant.Entries.Add(new IntConstant(2));
        
        Assert.Equal(2, constant.Entries.Count);
    }

    [Fact]
    public void MapConstant_CanAddEntries()
    {
        var constant = new MapConstant();
        constant.Entries.Add(new ConstantMapEntry(
            new StringConstant("key"),
            new IntConstant(42)
        ));
        
        Assert.Single(constant.Entries);
    }

    [Fact]
    public void InstanceConstant_StoresClassAndFields()
    {
        var cls = new Class("MyClass");
        var constant = new InstanceConstant(cls);
        
        var field = new Field("value");
        constant.FieldValues[field] = new IntConstant(42);
        
        Assert.Same(cls, constant.Class);
        Assert.Single(constant.FieldValues);
    }
}

/// <summary>
/// Tests for Kernel AST statement classes.
/// </summary>
public class KernelStatementTests
{
    [Fact]
    public void Block_CanAddStatements()
    {
        var block = new Block();
        block.Statements.Add(EmptyStatement.Instance);
        block.Statements.Add(new ReturnStatement());
        
        Assert.Equal(2, block.Statements.Count);
    }

    [Fact]
    public void EmptyStatement_IsSingleton()
    {
        var empty1 = EmptyStatement.Instance;
        var empty2 = EmptyStatement.Instance;
        
        Assert.Same(empty1, empty2);
    }

    [Fact]
    public void ReturnStatement_StoresExpression()
    {
        var returnStmt = new ReturnStatement
        {
            Expression = new IntLiteral(42),
        };
        
        Assert.IsType<IntLiteral>(returnStmt.Expression);
    }

    [Fact]
    public void IfStatement_StoresComponents()
    {
        var ifStmt = new IfStatement
        {
            Condition = new BoolLiteral(true),
            Then = new Block(),
            Otherwise = new Block(),
        };
        
        Assert.IsType<BoolLiteral>(ifStmt.Condition);
        Assert.NotNull(ifStmt.Then);
        Assert.NotNull(ifStmt.Otherwise);
    }

    [Fact]
    public void WhileStatement_StoresConditionAndBody()
    {
        var whileStmt = new WhileStatement
        {
            Condition = new BoolLiteral(true),
            Body = new Block(),
        };
        
        Assert.IsType<BoolLiteral>(whileStmt.Condition);
        Assert.IsType<Block>(whileStmt.Body);
    }

    [Fact]
    public void ForStatement_StoresComponents()
    {
        var forStmt = new ForStatement();
        forStmt.Variables.Add(new VariableDeclaration { Name = "i" });
        forStmt.Condition = new BoolLiteral(true);
        forStmt.Body = new Block();
        
        Assert.Single(forStmt.Variables);
        Assert.NotNull(forStmt.Condition);
        Assert.NotNull(forStmt.Body);
    }

    [Fact]
    public void TryCatch_StoresBodyAndCatches()
    {
        var tryCatch = new TryCatch
        {
            Body = new Block(),
        };
        tryCatch.Catches.Add(new Catch());
        
        Assert.IsType<Block>(tryCatch.Body);
        Assert.Single(tryCatch.Catches);
    }

    [Fact]
    public void TryFinally_StoresBodyAndFinalizer()
    {
        var tryFinally = new TryFinally
        {
            Body = new Block(),
            Finalizer = new Block(),
        };
        
        Assert.IsType<Block>(tryFinally.Body);
        Assert.IsType<Block>(tryFinally.Finalizer);
    }

    [Fact]
    public void SwitchStatement_StoresExpressionAndCases()
    {
        var switchStmt = new SwitchStatement
        {
            Expression = new IntLiteral(1),
        };
        switchStmt.Cases.Add(new SwitchCase());
        
        Assert.IsType<IntLiteral>(switchStmt.Expression);
        Assert.Single(switchStmt.Cases);
    }

    [Fact]
    public void YieldStatement_StoresExpression()
    {
        var yieldStmt = new YieldStatement
        {
            Expression = new IntLiteral(42),
            IsYieldStar = false,
        };
        
        Assert.IsType<IntLiteral>(yieldStmt.Expression);
        Assert.False(yieldStmt.IsYieldStar);
    }
}

/// <summary>
/// Tests for Kernel AST type classes.
/// </summary>
public class KernelTypeTests
{
    [Fact]
    public void DynamicType_IsSingleton()
    {
        Assert.Same(DartType.Dynamic, DartType.Dynamic);
    }

    [Fact]
    public void VoidType_IsSingleton()
    {
        Assert.Same(DartType.Void, DartType.Void);
    }

    [Fact]
    public void NullType_IsSingleton()
    {
        Assert.Same(DartType.Null, DartType.Null);
    }

    [Fact]
    public void InterfaceType_StoresClassAndTypeArguments()
    {
        var cls = new Class("List");
        var type = new InterfaceType(cls);
        type.TypeArguments.Add(DartType.Dynamic);
        
        Assert.Same(cls, type.Class);
        Assert.Single(type.TypeArguments);
    }

    [Fact]
    public void FunctionType_StoresReturnTypeAndParameters()
    {
        var funcType = new FunctionType
        {
            ReturnType = DartType.Void,
            RequiredParameterCount = 2,
        };
        funcType.PositionalParameters.Add(DartType.Dynamic);
        funcType.PositionalParameters.Add(DartType.Dynamic);
        
        Assert.Equal(DartType.Void, funcType.ReturnType);
        Assert.Equal(2, funcType.RequiredParameterCount);
        Assert.Equal(2, funcType.PositionalParameters.Count);
    }

    [Fact]
    public void TypeParameter_StoresBoundAndDefault()
    {
        var tp = new TypeParameter("T")
        {
            Bound = DartType.Dynamic,
            DefaultType = DartType.Dynamic,
        };
        
        Assert.Equal("T", tp.Name);
        Assert.Equal(DartType.Dynamic, tp.Bound);
        Assert.Equal(DartType.Dynamic, tp.DefaultType);
    }

    [Fact]
    public void FutureOrType_StoresTypeArgument()
    {
        var futureOr = new FutureOrType(DartType.Dynamic);
        
        Assert.Equal(DartType.Dynamic, futureOr.TypeArgument);
    }

    [Fact]
    public void RecordType_StoresPositionalAndNamedTypes()
    {
        var record = new RecordType();
        record.Positional.Add(DartType.Dynamic);
        record.Named.Add(new NamedType("name", DartType.Dynamic));
        
        Assert.Single(record.Positional);
        Assert.Single(record.Named);
    }
}

/// <summary>
/// Tests for Kernel AST class and library structures.
/// </summary>
public class KernelStructureTests
{
    [Fact]
    public void Component_StoresLibraries()
    {
        var component = new Component();
        var library = new Library(new Uri("package:test/test.dart"), "test_library");
        component.Libraries.Add(library);
        
        Assert.Single(component.Libraries);
    }

    [Fact]
    public void Library_StoresClasses()
    {
        var library = new Library(new Uri("package:test/test.dart"), "test_library");
        var cls = new Class("MyClass");
        library.Classes.Add(cls);
        
        Assert.Single(library.Classes);
        Assert.Equal("MyClass", library.Classes[0].Name);
    }

    [Fact]
    public void Class_StoresFieldsAndMethods()
    {
        var cls = new Class("MyClass");
        cls.Fields.Add(new Field("field1"));
        cls.Procedures.Add(new Procedure("method1"));
        cls.Constructors.Add(new Constructor());
        
        Assert.Single(cls.Fields);
        Assert.Single(cls.Procedures);
        Assert.Single(cls.Constructors);
    }

    [Fact]
    public void Class_GetField_FindsByName()
    {
        var cls = new Class("MyClass");
        var field = new Field("myField");
        cls.Fields.Add(field);
        
        var found = cls.GetField("myField");
        
        Assert.Same(field, found);
    }

    [Fact]
    public void Class_GetProcedure_FindsByName()
    {
        var cls = new Class("MyClass");
        var proc = new Procedure("myMethod");
        cls.Procedures.Add(proc);
        
        var found = cls.GetProcedure("myMethod");
        
        Assert.Same(proc, found);
    }

    [Fact]
    public void Field_StoresTypeAndInitializer()
    {
        var field = new Field("x")
        {
            Type = DartType.Dynamic,
            Initializer = new IntLiteral(0),
            IsFinal = true,
        };
        
        Assert.Equal("x", field.Name);
        Assert.Equal(DartType.Dynamic, field.Type);
        Assert.IsType<IntLiteral>(field.Initializer);
        Assert.True(field.IsFinal);
    }

    [Fact]
    public void Procedure_StoresFunctionNode()
    {
        var proc = new Procedure("myMethod")
        {
            Kind = ProcedureKind.Method,
            Function = new FunctionNode(),
        };
        
        Assert.Equal("myMethod", proc.Name);
        Assert.Equal(ProcedureKind.Method, proc.Kind);
        Assert.NotNull(proc.Function);
    }

    [Fact]
    public void Constructor_StoresInitializers()
    {
        var ctor = new Constructor
        {
            Function = new FunctionNode(),
        };
        ctor.Initializers.Add(new FieldInitializer());
        ctor.Initializers.Add(new SuperInitializer());
        
        Assert.NotNull(ctor.Function);
        Assert.Equal(2, ctor.Initializers.Count);
    }

    [Fact]
    public void FunctionNode_StoresParameters()
    {
        var func = new FunctionNode
        {
            ReturnType = DartType.Void,
        };
        func.PositionalParameters.Add(new VariableDeclaration { Name = "x" });
        func.NamedParameters.Add(new VariableDeclaration { Name = "y" });
        func.TypeParameters.Add(new TypeParameter("T"));
        
        Assert.Equal(DartType.Void, func.ReturnType);
        Assert.Single(func.PositionalParameters);
        Assert.Single(func.NamedParameters);
        Assert.Single(func.TypeParameters);
    }

    [Fact]
    public void VariableDeclaration_StoresProperties()
    {
        var variable = new VariableDeclaration
        {
            Name = "myVar",
            Type = DartType.Dynamic,
            Initializer = new IntLiteral(0),
            IsFinal = true,
            IsConst = false,
            IsLate = false,
        };
        
        Assert.Equal("myVar", variable.Name);
        Assert.Equal(DartType.Dynamic, variable.Type);
        Assert.IsType<IntLiteral>(variable.Initializer);
        Assert.True(variable.IsFinal);
    }
}
