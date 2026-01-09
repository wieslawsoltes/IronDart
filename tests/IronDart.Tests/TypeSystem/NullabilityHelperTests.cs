// Copyright (c) 2024. All rights reserved.
// Licensed under the MIT License.

using IronDart.Backend.TypeSystem;
using IronDart.Kernel;
using Xunit;

namespace IronDart.Tests.TypeSystem;

/// <summary>
/// Tests for the NullabilityHelper class.
/// </summary>
public class NullabilityHelperTests
{
    #region ApplyNullability Tests

    [Fact]
    public void ApplyNullability_NullableValueType_ReturnsNullableType()
    {
        // Act
        var result = NullabilityHelper.ApplyNullability(typeof(long), Nullability.Nullable);

        // Assert
        Assert.Equal(typeof(long?), result);
    }

    [Fact]
    public void ApplyNullability_NonNullableValueType_ReturnsSameType()
    {
        // Act
        var result = NullabilityHelper.ApplyNullability(typeof(long), Nullability.NonNullable);

        // Assert
        Assert.Equal(typeof(long), result);
    }

    [Fact]
    public void ApplyNullability_NullableDouble_ReturnsNullableDouble()
    {
        // Act
        var result = NullabilityHelper.ApplyNullability(typeof(double), Nullability.Nullable);

        // Assert
        Assert.Equal(typeof(double?), result);
    }

    [Fact]
    public void ApplyNullability_NullableBool_ReturnsNullableBool()
    {
        // Act
        var result = NullabilityHelper.ApplyNullability(typeof(bool), Nullability.Nullable);

        // Assert
        Assert.Equal(typeof(bool?), result);
    }

    [Fact]
    public void ApplyNullability_NullableString_ReturnsString()
    {
        // Reference types are already nullable
        // Act
        var result = NullabilityHelper.ApplyNullability(typeof(string), Nullability.Nullable);

        // Assert
        Assert.Equal(typeof(string), result);
    }

    [Fact]
    public void ApplyNullability_NonNullableString_ReturnsString()
    {
        // Act
        var result = NullabilityHelper.ApplyNullability(typeof(string), Nullability.NonNullable);

        // Assert
        Assert.Equal(typeof(string), result);
    }

    [Fact]
    public void ApplyNullability_AlreadyNullableType_ReturnsSameType()
    {
        // Act
        var result = NullabilityHelper.ApplyNullability(typeof(int?), Nullability.Nullable);

        // Assert
        Assert.Equal(typeof(int?), result);
    }

    #endregion

    #region IsNullableValueType Tests

    [Fact]
    public void IsNullableValueType_NullableInt_ReturnsTrue()
    {
        // Act
        var result = NullabilityHelper.IsNullableValueType(typeof(int?));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsNullableValueType_Int_ReturnsFalse()
    {
        // Act
        var result = NullabilityHelper.IsNullableValueType(typeof(int));

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsNullableValueType_String_ReturnsFalse()
    {
        // Act
        var result = NullabilityHelper.IsNullableValueType(typeof(string));

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsNullableValueType_NullableDouble_ReturnsTrue()
    {
        // Act
        var result = NullabilityHelper.IsNullableValueType(typeof(double?));

        // Assert
        Assert.True(result);
    }

    #endregion

    #region GetUnderlyingType Tests

    [Fact]
    public void GetUnderlyingType_NullableInt_ReturnsInt()
    {
        // Act
        var result = NullabilityHelper.GetUnderlyingType(typeof(int?));

        // Assert
        Assert.Equal(typeof(int), result);
    }

    [Fact]
    public void GetUnderlyingType_Int_ReturnsInt()
    {
        // Act
        var result = NullabilityHelper.GetUnderlyingType(typeof(int));

        // Assert
        Assert.Equal(typeof(int), result);
    }

    [Fact]
    public void GetUnderlyingType_String_ReturnsString()
    {
        // Act
        var result = NullabilityHelper.GetUnderlyingType(typeof(string));

        // Assert
        Assert.Equal(typeof(string), result);
    }

    #endregion

    #region IsEffectivelyNullable Tests

    [Fact]
    public void IsEffectivelyNullable_NullableDartType_ReturnsTrue()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.Nullable);

        // Act
        var result = NullabilityHelper.IsEffectivelyNullable(intType, typeof(long));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsEffectivelyNullable_NonNullableDartType_ReturnsFalse()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.NonNullable);

        // Act
        var result = NullabilityHelper.IsEffectivelyNullable(intType, typeof(long));

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsEffectivelyNullable_DynamicType_ReturnsTrue()
    {
        // Arrange
        var dynamicType = new DynamicType();

        // Act
        var result = NullabilityHelper.IsEffectivelyNullable(dynamicType, typeof(object));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsEffectivelyNullable_NullType_ReturnsTrue()
    {
        // Arrange
        var nullType = new NullType();

        // Act
        var result = NullabilityHelper.IsEffectivelyNullable(nullType, typeof(object));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsEffectivelyNullable_ReferenceType_ReturnsTrue()
    {
        // Reference types are always nullable in .NET
        // Arrange
        var stringClass = new Class("String");
        var stringType = new InterfaceType(stringClass, Nullability.NonNullable);

        // Act
        var result = NullabilityHelper.IsEffectivelyNullable(stringType, typeof(string));

        // Assert
        Assert.True(result); // Reference types are always nullable at runtime
    }

    [Fact]
    public void IsEffectivelyNullable_LegacyNullability_ReturnsTrue()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.Legacy);

        // Act
        var result = NullabilityHelper.IsEffectivelyNullable(intType, typeof(long));

        // Assert
        Assert.True(result);
    }

    #endregion

    #region GetDefaultValue Tests

    [Fact]
    public void GetDefaultValue_ReferenceType_ReturnsNull()
    {
        // Act
        var result = NullabilityHelper.GetDefaultValue(typeof(string));

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetDefaultValue_NullableValueType_ReturnsNull()
    {
        // Act
        var result = NullabilityHelper.GetDefaultValue(typeof(int?));

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetDefaultValue_ValueType_ReturnsDefault()
    {
        // Act
        var result = NullabilityHelper.GetDefaultValue(typeof(int));

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetDefaultValue_Bool_ReturnsFalse()
    {
        // Act
        var result = NullabilityHelper.GetDefaultValue(typeof(bool));

        // Assert
        Assert.Equal(false, result);
    }

    #endregion

    #region AreNullabilityCompatible Tests

    [Fact]
    public void AreNullabilityCompatible_NonNullableToNullable_ReturnsTrue()
    {
        // Act
        var result = NullabilityHelper.AreNullabilityCompatible(typeof(int), typeof(int?));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void AreNullabilityCompatible_NullableToNonNullable_ReturnsTrue()
    {
        // May throw at runtime, but compatible for assignment
        // Act
        var result = NullabilityHelper.AreNullabilityCompatible(typeof(int?), typeof(int));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void AreNullabilityCompatible_SameTypes_ReturnsTrue()
    {
        // Act
        var result = NullabilityHelper.AreNullabilityCompatible(typeof(int), typeof(int));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void AreNullabilityCompatible_IncompatibleTypes_ChecksAssignability()
    {
        // Note: AreNullabilityCompatible currently allows nullable reference to non-nullable value assignment
        // (with warning) because this is a runtime check scenario. 
        // For truly incompatible base types, the check happens at the end.
        
        // Test case: two value types that are unrelated
        var result = NullabilityHelper.AreNullabilityCompatible(typeof(int), typeof(long));

        // int is not assignable to long in .NET (no implicit conversion through IsAssignableFrom)
        Assert.False(result);
    }

    [Fact]
    public void AreNullabilityCompatible_DerivedToBase_ReturnsTrue()
    {
        // Act
        var result = NullabilityHelper.AreNullabilityCompatible(typeof(string), typeof(object));

        // Assert
        Assert.True(result);
    }

    #endregion

    #region GetNullableAnnotationValue Tests

    [Fact]
    public void GetNullableAnnotationValue_NonNullable_Returns1()
    {
        // Act
        var result = NullabilityHelper.GetNullableAnnotationValue(Nullability.NonNullable);

        // Assert
        Assert.Equal((byte)1, result);
    }

    [Fact]
    public void GetNullableAnnotationValue_Nullable_Returns2()
    {
        // Act
        var result = NullabilityHelper.GetNullableAnnotationValue(Nullability.Nullable);

        // Assert
        Assert.Equal((byte)2, result);
    }

    [Fact]
    public void GetNullableAnnotationValue_Legacy_Returns0()
    {
        // Act
        var result = NullabilityHelper.GetNullableAnnotationValue(Nullability.Legacy);

        // Assert
        Assert.Equal((byte)0, result);
    }

    [Fact]
    public void GetNullableAnnotationValue_Undetermined_Returns0()
    {
        // Act
        var result = NullabilityHelper.GetNullableAnnotationValue(Nullability.Undetermined);

        // Assert
        Assert.Equal((byte)0, result);
    }

    #endregion

    #region NullabilityExtensions Tests

    [Fact]
    public void IsNullable_NullableDartType_ReturnsTrue()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.Nullable);

        // Act
        var result = intType.IsNullable();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsNullable_NonNullableDartType_ReturnsFalse()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.NonNullable);

        // Act
        var result = intType.IsNullable();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsNullable_NullType_ReturnsTrue()
    {
        // Arrange
        var nullType = new NullType();

        // Act
        var result = nullType.IsNullable();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsNullable_DynamicType_ReturnsTrue()
    {
        // Arrange
        var dynamicType = new DynamicType();

        // Act
        var result = dynamicType.IsNullable();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsNonNullable_NonNullableDartType_ReturnsTrue()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.NonNullable);

        // Act
        var result = intType.IsNonNullable();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsNonNullable_NullableDartType_ReturnsFalse()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.Nullable);

        // Act
        var result = intType.IsNonNullable();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void ToNullable_NonNullableDartType_ReturnsNullableType()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.NonNullable);

        // Act
        var result = intType.ToNullable();

        // Assert
        Assert.Equal(Nullability.Nullable, result.Nullability);
    }

    [Fact]
    public void ToNonNullable_NullableDartType_ReturnsNonNullableType()
    {
        // Arrange
        var intClass = new Class("int");
        var intType = new InterfaceType(intClass, Nullability.Nullable);

        // Act
        var result = intType.ToNonNullable();

        // Assert
        Assert.Equal(Nullability.NonNullable, result.Nullability);
    }

    #endregion
}
