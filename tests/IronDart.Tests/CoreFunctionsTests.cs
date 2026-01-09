// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Runtime.Core;
using Xunit;

namespace IronDart.Tests;

public class CoreFunctionsTests
{
    [Fact]
    public void Print_OutputSink_CapturesOutput()
    {
        var output = new List<string>();
        Print.OutputSink = obj => output.Add(obj?.ToString() ?? "null");

        Print.PrintLine("Hello");
        Print.PrintLine(42);
        Print.PrintLine(null);

        Assert.Equal(3, output.Count);
        Assert.Equal("Hello", output[0]);
        Assert.Equal("42", output[1]);
        Assert.Equal("null", output[2]);

        Print.ResetOutputSink();
    }

    [Fact]
    public void Identical_SameReference_ReturnsTrue()
    {
        var obj = new object();
        Assert.True(DartIdentical.Identical(obj, obj));
    }

    [Fact]
    public void Identical_DifferentReferences_ReturnsFalse()
    {
        var a = new object();
        var b = new object();
        Assert.False(DartIdentical.Identical(a, b));
    }

    [Fact]
    public void Identical_NullReferences_ReturnsTrue()
    {
        Assert.True(DartIdentical.Identical(null, null));
    }

    [Fact]
    public void IdentityHashCode_SameObject_ReturnsSameValue()
    {
        var obj = new object();
        var hash1 = DartIdentical.IdentityHashCode(obj);
        var hash2 = DartIdentical.IdentityHashCode(obj);
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void DartAssert_TrueCondition_DoesNotThrow()
    {
        DartAssert.AssertionsEnabled = true;
        DartAssert.Assert(true);
        DartAssert.Assert(true, "This should not fail");
    }

    [Fact]
    public void DartAssert_FalseCondition_ThrowsWhenEnabled()
    {
        DartAssert.AssertionsEnabled = true;
        Assert.Throws<AssertionException>(() => DartAssert.Assert(false, "Expected failure"));
    }

    [Fact]
    public void DartAssert_FalseCondition_DoesNotThrowWhenDisabled()
    {
        DartAssert.AssertionsEnabled = false;
        DartAssert.Assert(false, "This should not throw");
        DartAssert.AssertionsEnabled = true; // Reset
    }

    // Duration tests

    [Fact]
    public void Duration_FromMilliseconds_CreatesCorrectDuration()
    {
        var duration = Duration.FromMilliseconds(5000);

        Assert.Equal(5000, duration.InMilliseconds);
        Assert.Equal(5, duration.InSeconds);
    }

    [Fact]
    public void Duration_FromSeconds_CreatesCorrectDuration()
    {
        var duration = Duration.FromSeconds(90);

        Assert.Equal(90, duration.InSeconds);
        Assert.Equal(1, duration.InMinutes);
    }

    [Fact]
    public void Duration_FromMinutes_CreatesCorrectDuration()
    {
        var duration = Duration.FromMinutes(120);

        Assert.Equal(120, duration.InMinutes);
        Assert.Equal(2, duration.InHours);
    }

    [Fact]
    public void Duration_FromHours_CreatesCorrectDuration()
    {
        var duration = Duration.FromHours(48);

        Assert.Equal(48, duration.InHours);
        Assert.Equal(2, duration.InDays);
    }

    [Fact]
    public void Duration_FromDays_CreatesCorrectDuration()
    {
        var duration = Duration.FromDays(7);

        Assert.Equal(7, duration.InDays);
        Assert.Equal(168, duration.InHours);
    }

    [Fact]
    public void Duration_Addition_WorksCorrectly()
    {
        var a = Duration.FromHours(2);
        var b = Duration.FromMinutes(30);
        var result = a + b;

        Assert.Equal(150, result.InMinutes);
    }

    [Fact]
    public void Duration_Subtraction_WorksCorrectly()
    {
        var a = Duration.FromHours(2);
        var b = Duration.FromMinutes(30);
        var result = a - b;

        Assert.Equal(90, result.InMinutes);
    }

    [Fact]
    public void Duration_Multiplication_WorksCorrectly()
    {
        var duration = Duration.FromHours(2);
        var result = duration * 3;

        Assert.Equal(6, result.InHours);
    }

    [Fact]
    public void Duration_Division_WorksCorrectly()
    {
        var duration = Duration.FromHours(6);
        var result = duration / 2;

        Assert.Equal(3, result.InHours);
    }

    [Fact]
    public void Duration_Negation_WorksCorrectly()
    {
        var duration = Duration.FromHours(2);
        var result = -duration;

        Assert.Equal(-2, result.InHours);
    }

    [Fact]
    public void Duration_Abs_WorksCorrectly()
    {
        var negative = Duration.FromHours(-2);
        var result = negative.Abs();

        Assert.Equal(2, result.InHours);
    }

    [Fact]
    public void Duration_Comparison_WorksCorrectly()
    {
        var a = Duration.FromHours(1);
        var b = Duration.FromHours(2);
        var c = Duration.FromHours(1);

        Assert.True(a < b);
        Assert.True(b > a);
        Assert.True(a <= c);
        Assert.True(a >= c);
        Assert.True(a == c);
        Assert.True(a != b);
    }

    [Fact]
    public void Duration_IsNegative_WorksCorrectly()
    {
        var positive = Duration.FromHours(1);
        var negative = Duration.FromHours(-1);
        var zero = Duration.Zero;

        Assert.False(positive.IsNegative);
        Assert.True(negative.IsNegative);
        Assert.False(zero.IsNegative);
    }

    [Fact]
    public void Duration_ToTimeSpan_WorksCorrectly()
    {
        var duration = Duration.FromHours(3);
        var timeSpan = duration.ToTimeSpan();

        Assert.Equal(TimeSpan.FromHours(3), timeSpan);
    }

    [Fact]
    public void Duration_FromTimeSpan_WorksCorrectly()
    {
        var timeSpan = TimeSpan.FromHours(3);
        var duration = Duration.FromTimeSpan(timeSpan);

        Assert.Equal(3, duration.InHours);
    }

    [Fact]
    public void Duration_Zero_HasZeroValues()
    {
        Assert.Equal(0, Duration.Zero.InMicroseconds);
        Assert.Equal(0, Duration.Zero.InMilliseconds);
        Assert.Equal(0, Duration.Zero.InSeconds);
        Assert.Equal(0, Duration.Zero.InMinutes);
        Assert.Equal(0, Duration.Zero.InHours);
        Assert.Equal(0, Duration.Zero.InDays);
    }
}
