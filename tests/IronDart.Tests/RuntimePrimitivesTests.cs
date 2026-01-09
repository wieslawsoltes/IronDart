// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Runtime.Core;
using Xunit;

namespace IronDart.Tests;

public class RuntimePrimitivesTests
{
    // DartInt tests (using static methods)
    
    [Fact]
    public void DartInt_Parse_WorksCorrectly()
    {
        Assert.Equal(42, DartInt.Parse("42"));
        Assert.Equal(255, DartInt.Parse("ff", 16));
    }

    [Fact]
    public void DartInt_TryParse_ReturnsNullForInvalid()
    {
        Assert.Null(DartInt.TryParse("not a number"));
        Assert.Equal(42L, DartInt.TryParse("42"));
    }

    [Fact]
    public void DartInt_TruncatingDivision_WorksCorrectly()
    {
        Assert.Equal(3, DartInt.TruncatingDivision(10, 3));
        Assert.Equal(-3, DartInt.TruncatingDivision(-10, 3));
    }

    [Fact]
    public void DartInt_TruncatingDivision_ThrowsOnZero()
    {
        Assert.Throws<IntegerDivisionByZeroException>(() => DartInt.TruncatingDivision(10, 0));
    }

    [Fact]
    public void DartInt_Modulo_IsAlwaysNonNegative()
    {
        Assert.Equal(1, DartInt.Modulo(10, 3));
        Assert.Equal(2, DartInt.Modulo(-10, 3)); // Different from C# %
    }

    [Fact]
    public void DartInt_Abs_ReturnsAbsoluteValue()
    {
        Assert.Equal(42, DartInt.Abs(-42));
        Assert.Equal(42, DartInt.Abs(42));
    }

    [Fact]
    public void DartInt_Sign_ReturnsCorrectSign()
    {
        Assert.Equal(1, DartInt.Sign(42));
        Assert.Equal(-1, DartInt.Sign(-42));
        Assert.Equal(0, DartInt.Sign(0));
    }

    [Fact]
    public void DartInt_Gcd_WorksCorrectly()
    {
        Assert.Equal(6, DartInt.Gcd(12, 18));
        Assert.Equal(1, DartInt.Gcd(7, 11));
    }

    [Fact]
    public void DartInt_ToRadixString_WorksCorrectly()
    {
        Assert.Equal("ff", DartInt.ToRadixString(255, 16));
        Assert.Equal("1010", DartInt.ToRadixString(10, 2));
    }

    [Fact]
    public void DartInt_BitLength_WorksCorrectly()
    {
        Assert.Equal(1, DartInt.BitLength(1));
        Assert.Equal(8, DartInt.BitLength(255));
        Assert.Equal(16, DartInt.BitLength(65535));
    }

    // DartDouble tests

    [Fact]
    public void DartDouble_Parse_WorksCorrectly()
    {
        Assert.Equal(3.14, DartDouble.Parse("3.14"));
    }

    [Fact]
    public void DartDouble_TryParse_ReturnsNullForInvalid()
    {
        Assert.Null(DartDouble.TryParse("not a number"));
        Assert.Equal(3.14, DartDouble.TryParse("3.14"));
    }

    [Fact]
    public void DartDouble_IsNaN_WorksCorrectly()
    {
        Assert.True(DartDouble.IsNaN(double.NaN));
        Assert.False(DartDouble.IsNaN(1.0));
    }

    [Fact]
    public void DartDouble_IsInfinite_WorksCorrectly()
    {
        Assert.True(DartDouble.IsInfinite(double.PositiveInfinity));
        Assert.True(DartDouble.IsInfinite(double.NegativeInfinity));
        Assert.False(DartDouble.IsInfinite(1.0));
    }

    [Fact]
    public void DartDouble_IsFinite_WorksCorrectly()
    {
        Assert.True(DartDouble.IsFinite(1.0));
        Assert.False(DartDouble.IsFinite(double.NaN));
        Assert.False(DartDouble.IsFinite(double.PositiveInfinity));
    }

    [Fact]
    public void DartDouble_Truncate_WorksCorrectly()
    {
        Assert.Equal(3, DartDouble.Truncate(3.7));
        Assert.Equal(-3, DartDouble.Truncate(-3.7));
    }

    [Fact]
    public void DartDouble_Round_WorksCorrectly()
    {
        Assert.Equal(4, DartDouble.Round(3.5));
        Assert.Equal(3, DartDouble.Round(3.4));
    }

    [Fact]
    public void DartDouble_Floor_WorksCorrectly()
    {
        Assert.Equal(3, DartDouble.Floor(3.7));
        Assert.Equal(-4, DartDouble.Floor(-3.2));
    }

    [Fact]
    public void DartDouble_Ceil_WorksCorrectly()
    {
        Assert.Equal(4, DartDouble.Ceil(3.2));
        Assert.Equal(-3, DartDouble.Ceil(-3.7));
    }

    [Fact]
    public void DartDouble_ToStringAsFixed_WorksCorrectly()
    {
        Assert.Equal("3.14", DartDouble.ToStringAsFixed(3.14159, 2));
    }

    // DartBool tests

    [Fact]
    public void DartBool_Parse_WorksCorrectly()
    {
        Assert.True(DartBool.Parse("true"));
        Assert.False(DartBool.Parse("false"));
    }

    [Fact]
    public void DartBool_Parse_ThrowsForInvalid()
    {
        Assert.Throws<FormatException>(() => DartBool.Parse("yes"));
    }

    [Fact]
    public void DartBool_TryParse_ReturnsNullForInvalid()
    {
        Assert.Null(DartBool.TryParse("yes"));
        Assert.True(DartBool.TryParse("true"));
        Assert.False(DartBool.TryParse("false"));
    }

    [Fact]
    public void DartBool_And_WorksCorrectly()
    {
        Assert.True(DartBool.And(true, true));
        Assert.False(DartBool.And(true, false));
    }

    [Fact]
    public void DartBool_Or_WorksCorrectly()
    {
        Assert.True(DartBool.Or(true, false));
        Assert.False(DartBool.Or(false, false));
    }

    [Fact]
    public void DartBool_Xor_WorksCorrectly()
    {
        Assert.True(DartBool.Xor(true, false));
        Assert.False(DartBool.Xor(true, true));
    }
}
