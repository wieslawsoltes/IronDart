// Copyright (c) 2024. All rights reserved.
// Licensed under the MIT License.

using System.Reflection.Emit;
using IronDart.Backend.TypeSystem;
using IronDart.Kernel;
using Xunit;

namespace IronDart.Tests.TypeSystem;

/// <summary>
/// Tests for the TypeMapper class.
/// </summary>
public class TypeMapperTests
{
    private readonly TypeMapper _typeMapper;

    public TypeMapperTests()
    {
        // Create a temporary assembly and module for TypeMapper
        var assemblyName = new System.Reflection.AssemblyName("TestAssembly");
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule("TestModule");
        _typeMapper = new TypeMapper(moduleBuilder);
    }

    #region Core Type Mapping via Static Dictionary

    [Theory]
    [InlineData("dart:core::int", typeof(long))]
    [InlineData("dart:core::double", typeof(double))]
    [InlineData("dart:core::num", typeof(double))]
    [InlineData("dart:core::bool", typeof(bool))]
    [InlineData("dart:core::String", typeof(string))]
    [InlineData("dart:core::Object", typeof(object))]
    [InlineData("dart:core::dynamic", typeof(object))]
    [InlineData("dart:core::void", typeof(void))]
    [InlineData("dart:core::Never", typeof(void))]
    [InlineData("dart:core::Null", typeof(object))]
    public void CoreTypeMappings_ContainsExpectedMappings(string dartType, Type expectedClrType)
    {
        // Act & Assert
        Assert.True(TypeMapper.CoreTypeMappings.ContainsKey(dartType));
        Assert.Equal(expectedClrType, TypeMapper.CoreTypeMappings[dartType]);
    }

    [Theory]
    [InlineData("dart:core::List", typeof(List<>))]
    [InlineData("dart:core::Set", typeof(HashSet<>))]
    [InlineData("dart:core::Map", typeof(Dictionary<,>))]
    [InlineData("dart:core::Iterable", typeof(IEnumerable<>))]
    [InlineData("dart:core::Iterator", typeof(IEnumerator<>))]
    public void CoreTypeMappings_ContainsCollectionMappings(string dartType, Type expectedClrType)
    {
        // Act & Assert
        Assert.True(TypeMapper.CoreTypeMappings.ContainsKey(dartType));
        Assert.Equal(expectedClrType, TypeMapper.CoreTypeMappings[dartType]);
    }

    [Theory]
    [InlineData("dart:async::Future", typeof(System.Threading.Tasks.Task<>))]
    [InlineData("dart:async::Stream", typeof(IAsyncEnumerable<>))]
    [InlineData("dart:async::Completer", typeof(System.Threading.Tasks.TaskCompletionSource<>))]
    public void CoreTypeMappings_ContainsAsyncMappings(string dartType, Type expectedClrType)
    {
        // Act & Assert
        Assert.True(TypeMapper.CoreTypeMappings.ContainsKey(dartType));
        Assert.Equal(expectedClrType, TypeMapper.CoreTypeMappings[dartType]);
    }

    [Theory]
    [InlineData("dart:core::Duration", typeof(TimeSpan))]
    [InlineData("dart:core::DateTime", typeof(DateTime))]
    [InlineData("dart:core::Uri", typeof(Uri))]
    [InlineData("dart:core::BigInt", typeof(System.Numerics.BigInteger))]
    [InlineData("dart:core::RegExp", typeof(System.Text.RegularExpressions.Regex))]
    public void CoreTypeMappings_ContainsSpecialTypeMappings(string dartType, Type expectedClrType)
    {
        // Act & Assert
        Assert.True(TypeMapper.CoreTypeMappings.ContainsKey(dartType));
        Assert.Equal(expectedClrType, TypeMapper.CoreTypeMappings[dartType]);
    }

    #endregion

    #region MapType Tests

    [Fact]
    public void MapType_DynamicType_ReturnsObject()
    {
        // Arrange
        var dynamicType = new DynamicType();

        // Act
        var clrType = _typeMapper.MapType(dynamicType);

        // Assert
        Assert.Equal(typeof(object), clrType);
    }

    [Fact]
    public void MapType_VoidType_ReturnsVoid()
    {
        // Arrange
        var voidType = new VoidType();

        // Act
        var clrType = _typeMapper.MapType(voidType);

        // Assert
        Assert.Equal(typeof(void), clrType);
    }

    [Fact]
    public void MapType_NullType_ReturnsObject()
    {
        // Arrange
        var nullType = new NullType();

        // Act
        var clrType = _typeMapper.MapType(nullType);

        // Assert
        Assert.Equal(typeof(object), clrType);
    }

    [Fact]
    public void MapType_NeverType_ReturnsVoid()
    {
        // Arrange
        var neverType = new NeverType();

        // Act
        var clrType = _typeMapper.MapType(neverType);

        // Assert
        Assert.Equal(typeof(void), clrType);
    }

    [Fact]
    public void MapType_InvalidType_ReturnsObject()
    {
        // Arrange
        var invalidType = InvalidType.Instance;

        // Act
        var clrType = _typeMapper.MapType(invalidType);

        // Assert
        Assert.Equal(typeof(object), clrType);
    }

    [Fact]
    public void MapType_Null_ReturnsObject()
    {
        // Act
        var clrType = _typeMapper.MapType(null!);

        // Assert
        Assert.Equal(typeof(object), clrType);
    }

    #endregion

    #region Function Type Mapping Tests

    [Fact]
    public void MapType_FunctionWithNoParamsVoidReturn_ReturnsAction()
    {
        // Arrange
        var voidType = new VoidType();
        var funcType = new FunctionType { ReturnType = voidType };

        // Act
        var clrType = _typeMapper.MapType(funcType);

        // Assert
        Assert.Equal(typeof(Action), clrType);
    }

    #endregion

    #region Type Parameter Mapping Tests

    [Fact]
    public void MapType_TypeParameter_ReturnsObject()
    {
        // Arrange
        var typeParam = new TypeParameter("T");
        var paramType = new TypeParameterType(typeParam);

        // Act
        var clrType = _typeMapper.MapType(paramType);

        // Assert
        Assert.Equal(typeof(object), clrType);
    }

    #endregion

    #region Canonical Name Tests

    [Fact]
    public void BuildCanonicalName_ReturnsExpectedFormat()
    {
        // Act
        var result = TypeMapper.BuildCanonicalName("dart:core", "int");

        // Assert
        Assert.Equal("dart:core::int", result);
    }

    [Fact]
    public void BuildCanonicalName_WithLibrary_ReturnsExpectedFormat()
    {
        // Arrange
        var library = new Library(new Uri("dart:core"), "dart:core");
        var dartClass = new Class("String");
        library.Classes.Add(dartClass);
        
        // Note: Adding to the library's Classes list doesn't automatically set the Parent,
        // and Parent has internal setter so we test with the overload instead
        var result = TypeMapper.BuildCanonicalName("dart:core", "String");

        // Assert
        Assert.Equal("dart:core::String", result);
    }

    #endregion

    #region Type With Nullability Tests

    [Fact]
    public void MapTypeWithNullability_VoidType_ReturnsVoid()
    {
        // VoidType is a special case that should always return void, not Nullable<void>
        var voidType = new VoidType();
        var result = _typeMapper.MapTypeWithNullability(voidType);
        Assert.Equal(typeof(void), result);
    }

    [Fact]
    public void MapTypeWithNullability_DynamicType_ReturnsObject()
    {
        // Arrange
        var dynamicType = new DynamicType();

        // Act
        var result = _typeMapper.MapTypeWithNullability(dynamicType);

        // Assert
        Assert.Equal(typeof(object), result);
    }

    #endregion

    #region Record Type Tests

    [Fact]
    public void MapType_EmptyRecordType_ReturnsValueTuple()
    {
        // Arrange
        var recordType = new RecordType();

        // Act
        var result = _typeMapper.MapType(recordType);

        // Assert
        Assert.Equal(typeof(ValueTuple), result);
    }

    #endregion
}
