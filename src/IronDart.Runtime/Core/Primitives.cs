// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Runtime.Core;

/// <summary>
/// Dart int type - mapped to .NET long (64-bit signed integer).
/// Provides Dart-specific integer operations.
/// </summary>
public static class DartInt
{
    /// <summary>
    /// Parses a string as an integer.
    /// </summary>
    public static long Parse(string source, int radix = 10)
    {
        return Convert.ToInt64(source, radix);
    }

    /// <summary>
    /// Tries to parse a string as an integer.
    /// </summary>
    public static long? TryParse(string source, int radix = 10)
    {
        try
        {
            return Convert.ToInt64(source, radix);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Integer division (~/ operator in Dart).
    /// </summary>
    public static long TruncatingDivision(long left, long right)
    {
        if (right == 0)
            throw new IntegerDivisionByZeroException();
        return left / right;
    }

    /// <summary>
    /// Modulo operation (% operator in Dart, which is always non-negative).
    /// </summary>
    public static long Modulo(long left, long right)
    {
        if (right == 0)
            throw new IntegerDivisionByZeroException();
        var result = left % right;
        if (result < 0)
            result += Math.Abs(right);
        return result;
    }

    /// <summary>
    /// Remainder operation (same as .NET %).
    /// </summary>
    public static long Remainder(long left, long right)
    {
        if (right == 0)
            throw new IntegerDivisionByZeroException();
        return left % right;
    }

    /// <summary>
    /// Converts int to string with given radix.
    /// </summary>
    public static string ToRadixString(long value, int radix)
    {
        if (radix < 2 || radix > 36)
            throw new ArgumentOutOfRangeException(nameof(radix), "Radix must be between 2 and 36");
        return Convert.ToString(value, radix);
    }

    /// <summary>
    /// Returns the sign of the integer.
    /// </summary>
    public static int Sign(long value) => Math.Sign(value);

    /// <summary>
    /// Returns the absolute value.
    /// </summary>
    public static long Abs(long value) => Math.Abs(value);

    /// <summary>
    /// Greatest common divisor.
    /// </summary>
    public static long Gcd(long a, long b)
    {
        a = Math.Abs(a);
        b = Math.Abs(b);
        while (b != 0)
        {
            var t = b;
            b = a % b;
            a = t;
        }
        return a;
    }

    /// <summary>
    /// Modular exponentiation.
    /// </summary>
    public static long ModPow(long @base, long exponent, long modulus)
    {
        if (modulus <= 0)
            throw new ArgumentOutOfRangeException(nameof(modulus));
        if (exponent < 0)
            throw new ArgumentOutOfRangeException(nameof(exponent));

        long result = 1;
        @base %= modulus;
        while (exponent > 0)
        {
            if ((exponent & 1) == 1)
                result = (result * @base) % modulus;
            exponent >>= 1;
            @base = (@base * @base) % modulus;
        }
        return result;
    }

    /// <summary>
    /// Modular inverse.
    /// </summary>
    public static long ModInverse(long a, long modulus)
    {
        if (modulus <= 0)
            throw new ArgumentOutOfRangeException(nameof(modulus));
        
        var g = Gcd(a, modulus);
        if (g != 1)
            throw new InvalidOperationException("Modular inverse does not exist");
        
        return ModPow(a, modulus - 2, modulus);
    }

    /// <summary>
    /// Bit length of the integer.
    /// </summary>
    public static int BitLength(long value)
    {
        if (value == 0) return 0;
        if (value < 0) value = ~value;
        return 64 - System.Numerics.BitOperations.LeadingZeroCount((ulong)value);
    }

    /// <summary>
    /// Converts to signed representation with given bit width.
    /// </summary>
    public static long ToSigned(long value, int width)
    {
        var mask = (1L << width) - 1;
        value &= mask;
        if ((value & (1L << (width - 1))) != 0)
            value |= ~mask;
        return value;
    }

    /// <summary>
    /// Converts to unsigned representation with given bit width.
    /// </summary>
    public static long ToUnsigned(long value, int width)
    {
        return value & ((1L << width) - 1);
    }
}

/// <summary>
/// Exception for integer division by zero.
/// </summary>
public class IntegerDivisionByZeroException : Exception
{
    public IntegerDivisionByZeroException() : base("IntegerDivisionByZeroException") { }
}

/// <summary>
/// Dart double type extensions - mapped to .NET double.
/// </summary>
public static class DartDouble
{
    /// <summary>
    /// Not-a-Number value.
    /// </summary>
    public static readonly double NaN = double.NaN;

    /// <summary>
    /// Positive infinity.
    /// </summary>
    public static readonly double Infinity = double.PositiveInfinity;

    /// <summary>
    /// Negative infinity.
    /// </summary>
    public static readonly double NegativeInfinity = double.NegativeInfinity;

    /// <summary>
    /// Minimum positive value.
    /// </summary>
    public static readonly double MinPositive = double.Epsilon;

    /// <summary>
    /// Maximum finite value.
    /// </summary>
    public static readonly double MaxFinite = double.MaxValue;

    /// <summary>
    /// Parses a string as a double.
    /// </summary>
    public static double Parse(string source)
    {
        return double.Parse(source, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Tries to parse a string as a double.
    /// </summary>
    public static double? TryParse(string source)
    {
        if (double.TryParse(source, System.Globalization.CultureInfo.InvariantCulture, out var result))
            return result;
        return null;
    }

    /// <summary>
    /// Integer division (~/ operator in Dart).
    /// </summary>
    public static long TruncatingDivision(double left, double right)
    {
        if (right == 0)
            throw new IntegerDivisionByZeroException();
        return (long)(left / right);
    }

    /// <summary>
    /// Checks if the double is NaN.
    /// </summary>
    public static bool IsNaN(double value) => double.IsNaN(value);

    /// <summary>
    /// Checks if the double is infinite.
    /// </summary>
    public static bool IsInfinite(double value) => double.IsInfinity(value);

    /// <summary>
    /// Checks if the double is finite.
    /// </summary>
    public static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    /// <summary>
    /// Checks if the double is negative.
    /// </summary>
    public static bool IsNegative(double value) => double.IsNegative(value);

    /// <summary>
    /// Returns the sign of the double.
    /// </summary>
    public static double Sign(double value)
    {
        if (double.IsNaN(value)) return value;
        return Math.Sign(value);
    }

    /// <summary>
    /// Truncates to integer.
    /// </summary>
    public static long Truncate(double value) => (long)value;

    /// <summary>
    /// Rounds to nearest integer.
    /// </summary>
    public static long Round(double value) => (long)Math.Round(value);

    /// <summary>
    /// Ceiling function.
    /// </summary>
    public static long Ceil(double value) => (long)Math.Ceiling(value);

    /// <summary>
    /// Floor function.
    /// </summary>
    public static long Floor(double value) => (long)Math.Floor(value);

    /// <summary>
    /// Converts to string with given precision.
    /// </summary>
    public static string ToStringAsFixed(double value, int fractionDigits)
    {
        return value.ToString($"F{fractionDigits}", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Converts to exponential notation.
    /// </summary>
    public static string ToStringAsExponential(double value, int? fractionDigits = null)
    {
        var format = fractionDigits.HasValue ? $"E{fractionDigits}" : "E";
        return value.ToString(format, System.Globalization.CultureInfo.InvariantCulture).ToLowerInvariant();
    }

    /// <summary>
    /// Converts to string with given precision.
    /// </summary>
    public static string ToStringAsPrecision(double value, int precision)
    {
        return value.ToString($"G{precision}", System.Globalization.CultureInfo.InvariantCulture);
    }
}

/// <summary>
/// Dart bool type extensions.
/// </summary>
public static class DartBool
{
    /// <summary>
    /// Parses a string as a boolean.
    /// </summary>
    public static bool Parse(string source)
    {
        return source switch
        {
            "true" => true,
            "false" => false,
            _ => throw new FormatException($"'{source}' is not a valid boolean")
        };
    }

    /// <summary>
    /// Tries to parse a string as a boolean.
    /// </summary>
    public static bool? TryParse(string source)
    {
        return source switch
        {
            "true" => true,
            "false" => false,
            _ => null
        };
    }

    /// <summary>
    /// Boolean AND operator that can be used with nullable bools.
    /// </summary>
    public static bool And(bool left, bool right) => left && right;

    /// <summary>
    /// Boolean OR operator that can be used with nullable bools.
    /// </summary>
    public static bool Or(bool left, bool right) => left || right;

    /// <summary>
    /// Boolean XOR operator.
    /// </summary>
    public static bool Xor(bool left, bool right) => left ^ right;
}
