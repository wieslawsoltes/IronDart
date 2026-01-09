// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Globalization;
using System.Numerics;
using System.Text;

namespace IronDart.Runtime.Core;

/// <summary>
/// Primitive type bridges for dart:core.
/// These bridge Dart primitive operations to .NET CLR primitives.
/// </summary>
public static class PrimitiveBridge
{
    #region int operations

    /// <summary>
    /// Parses a string as an integer with the given radix.
    /// </summary>
    public static long IntParse(string source, int radix = 10)
    {
        if (string.IsNullOrEmpty(source))
            throw new FormatException("Cannot parse empty string as int");
        
        source = source.Trim();
        
        if (radix == 10)
            return long.Parse(source, CultureInfo.InvariantCulture);
        
        return Convert.ToInt64(source, radix);
    }

    /// <summary>
    /// Tries to parse a string as an integer.
    /// </summary>
    public static long? IntTryParse(string source, int radix = 10)
    {
        try
        {
            return IntParse(source, radix);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Integer division operator (~/).
    /// </summary>
    public static long IntTruncDiv(long left, long right)
    {
        if (right == 0)
            throw new IntegerDivisionByZeroException();
        return left / right;
    }

    /// <summary>
    /// Dart modulo operator (%) - always returns non-negative.
    /// </summary>
    public static long IntModulo(long left, long right)
    {
        if (right == 0)
            throw new IntegerDivisionByZeroException();
        var result = left % right;
        if (result < 0)
            result += Math.Abs(right);
        return result;
    }

    /// <summary>
    /// Dart remainder operator.
    /// </summary>
    public static long IntRemainder(long left, long right)
    {
        if (right == 0)
            throw new IntegerDivisionByZeroException();
        return left % right;
    }

    /// <summary>
    /// Bitwise AND.
    /// </summary>
    public static long IntBitAnd(long left, long right) => left & right;

    /// <summary>
    /// Bitwise OR.
    /// </summary>
    public static long IntBitOr(long left, long right) => left | right;

    /// <summary>
    /// Bitwise XOR.
    /// </summary>
    public static long IntBitXor(long left, long right) => left ^ right;

    /// <summary>
    /// Bitwise NOT.
    /// </summary>
    public static long IntBitNot(long value) => ~value;

    /// <summary>
    /// Left shift.
    /// </summary>
    public static long IntLeftShift(long value, int shiftAmount) => value << shiftAmount;

    /// <summary>
    /// Right shift (signed).
    /// </summary>
    public static long IntRightShift(long value, int shiftAmount) => value >> shiftAmount;

    /// <summary>
    /// Unsigned right shift (>>>).
    /// </summary>
    public static long IntUnsignedRightShift(long value, int shiftAmount) => (long)((ulong)value >> shiftAmount);

    /// <summary>
    /// Converts integer to string with given radix.
    /// </summary>
    public static string IntToRadixString(long value, int radix)
    {
        if (radix < 2 || radix > 36)
            throw new ArgumentOutOfRangeException(nameof(radix), "Radix must be between 2 and 36");
        
        if (radix == 10)
            return value.ToString(CultureInfo.InvariantCulture);
        
        if (radix == 16)
            return value.ToString("x", CultureInfo.InvariantCulture);
        
        if (value == 0)
            return "0";
        
        var negative = value < 0;
        var v = Math.Abs(value);
        const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        var sb = new StringBuilder();
        
        while (v > 0)
        {
            sb.Insert(0, digits[(int)(v % radix)]);
            v /= radix;
        }
        
        if (negative)
            sb.Insert(0, '-');
        
        return sb.ToString();
    }

    /// <summary>
    /// Gets the bit length of an integer.
    /// </summary>
    public static int IntBitLength(long value)
    {
        if (value == 0) return 0;
        if (value < 0) value = ~value;
        return 64 - BitOperations.LeadingZeroCount((ulong)value);
    }

    /// <summary>
    /// Clamps an integer to a range.
    /// </summary>
    public static long IntClamp(long value, long min, long max)
    {
        if (min > max)
            throw new ArgumentException("min cannot be greater than max");
        return Math.Clamp(value, min, max);
    }

    #endregion

    #region double operations

    /// <summary>
    /// Parses a string as a double.
    /// </summary>
    public static double DoubleParse(string source)
    {
        if (string.IsNullOrEmpty(source))
            throw new FormatException("Cannot parse empty string as double");
        
        source = source.Trim();
        
        // Handle Dart-specific string representations
        return source.ToLowerInvariant() switch
        {
            "nan" => double.NaN,
            "infinity" => double.PositiveInfinity,
            "+infinity" => double.PositiveInfinity,
            "-infinity" => double.NegativeInfinity,
            _ => double.Parse(source, CultureInfo.InvariantCulture)
        };
    }

    /// <summary>
    /// Tries to parse a string as a double.
    /// </summary>
    public static double? DoubleTryParse(string source)
    {
        try
        {
            return DoubleParse(source);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Double truncating division.
    /// </summary>
    public static long DoubleTruncDiv(double left, double right)
    {
        return (long)(left / right);
    }

    /// <summary>
    /// Double modulo.
    /// </summary>
    public static double DoubleModulo(double left, double right)
    {
        var result = left % right;
        if (result < 0)
        {
            if (right > 0)
                result += right;
            else
                result -= right;
        }
        return result;
    }

    /// <summary>
    /// Double remainder.
    /// </summary>
    public static double DoubleRemainder(double left, double right) => left % right;

    /// <summary>
    /// Truncates double to integer.
    /// </summary>
    public static long DoubleTruncate(double value) => (long)Math.Truncate(value);

    /// <summary>
    /// Rounds double to nearest integer.
    /// </summary>
    public static long DoubleRound(double value) => (long)Math.Round(value);

    /// <summary>
    /// Rounds double up to integer.
    /// </summary>
    public static long DoubleCeil(double value) => (long)Math.Ceiling(value);

    /// <summary>
    /// Rounds double down to integer.
    /// </summary>
    public static long DoubleFloor(double value) => (long)Math.Floor(value);

    /// <summary>
    /// Converts double to string with fixed decimal places.
    /// </summary>
    public static string DoubleToStringAsFixed(double value, int fractionDigits)
    {
        if (fractionDigits < 0 || fractionDigits > 20)
            throw new ArgumentOutOfRangeException(nameof(fractionDigits));
        return value.ToString($"F{fractionDigits}", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Converts double to exponential notation.
    /// </summary>
    public static string DoubleToStringAsExponential(double value, int? fractionDigits = null)
    {
        if (fractionDigits.HasValue && (fractionDigits < 0 || fractionDigits > 20))
            throw new ArgumentOutOfRangeException(nameof(fractionDigits));
        
        var format = fractionDigits.HasValue ? $"E{fractionDigits}" : "E";
        return value.ToString(format, CultureInfo.InvariantCulture).ToLowerInvariant();
    }

    /// <summary>
    /// Converts double to string with given precision.
    /// </summary>
    public static string DoubleToStringAsPrecision(double value, int precision)
    {
        if (precision < 1 || precision > 21)
            throw new ArgumentOutOfRangeException(nameof(precision));
        return value.ToString($"G{precision}", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Clamps a double to a range.
    /// </summary>
    public static double DoubleClamp(double value, double min, double max)
    {
        if (min > max)
            throw new ArgumentException("min cannot be greater than max");
        return Math.Clamp(value, min, max);
    }

    #endregion

    #region String operations

    /// <summary>
    /// String concatenation.
    /// </summary>
    public static string StringConcat(string a, string b) => a + b;

    /// <summary>
    /// String concatenation with multiple strings.
    /// </summary>
    public static string StringConcatAll(params string[] strings) => string.Concat(strings);

    /// <summary>
    /// String interpolation helper.
    /// </summary>
    public static string StringInterpolate(object?[] parts)
    {
        var sb = new StringBuilder();
        foreach (var part in parts)
        {
            sb.Append(part?.ToString() ?? "null");
        }
        return sb.ToString();
    }

    /// <summary>
    /// String multiplication (repeat).
    /// </summary>
    public static string StringMultiply(string source, int times)
    {
        if (times < 0)
            throw new ArgumentOutOfRangeException(nameof(times));
        if (times == 0)
            return "";
        if (times == 1)
            return source;
        
        var sb = new StringBuilder(source.Length * times);
        for (var i = 0; i < times; i++)
            sb.Append(source);
        return sb.ToString();
    }

    /// <summary>
    /// Gets the code unit at the given index.
    /// </summary>
    public static int StringCodeUnitAt(string source, int index) => source[index];

    /// <summary>
    /// Creates a string from character codes.
    /// </summary>
    public static string StringFromCharCodes(IEnumerable<int> charCodes)
    {
        var sb = new StringBuilder();
        foreach (var code in charCodes)
        {
            if (code < 0 || code > 0x10FFFF)
                throw new ArgumentOutOfRangeException(nameof(charCodes), $"Invalid code point: {code}");
            
            if (code <= 0xFFFF)
                sb.Append((char)code);
            else
            {
                // Surrogate pair for code points > 0xFFFF
                var adjusted = code - 0x10000;
                sb.Append((char)(0xD800 + (adjusted >> 10)));
                sb.Append((char)(0xDC00 + (adjusted & 0x3FF)));
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Creates a string from a single character code.
    /// </summary>
    public static string StringFromCharCode(int charCode)
    {
        if (charCode < 0 || charCode > 0x10FFFF)
            throw new ArgumentOutOfRangeException(nameof(charCode));
        
        if (charCode <= 0xFFFF)
            return ((char)charCode).ToString();
        
        // Surrogate pair
        var adjusted = charCode - 0x10000;
        return new string(new[]
        {
            (char)(0xD800 + (adjusted >> 10)),
            (char)(0xDC00 + (adjusted & 0x3FF))
        });
    }

    /// <summary>
    /// Compares two strings.
    /// </summary>
    public static int StringCompareTo(string a, string b) => string.CompareOrdinal(a, b);

    /// <summary>
    /// Checks if string contains substring.
    /// </summary>
    public static bool StringContains(string source, string pattern, int startIndex = 0)
    {
        return source.IndexOf(pattern, startIndex, StringComparison.Ordinal) >= 0;
    }

    /// <summary>
    /// Pads string on left.
    /// </summary>
    public static string StringPadLeft(string source, int width, string padding = " ")
    {
        if (source.Length >= width) return source;
        var padLength = width - source.Length;
        var sb = new StringBuilder();
        while (sb.Length < padLength)
            sb.Append(padding);
        return sb.ToString(0, padLength) + source;
    }

    /// <summary>
    /// Pads string on right.
    /// </summary>
    public static string StringPadRight(string source, int width, string padding = " ")
    {
        if (source.Length >= width) return source;
        var padLength = width - source.Length;
        var sb = new StringBuilder(source);
        while (sb.Length < width)
            sb.Append(padding);
        return sb.ToString(0, width);
    }

    /// <summary>
    /// Splits string by pattern.
    /// </summary>
    public static List<string> StringSplit(string source, string pattern)
    {
        if (string.IsNullOrEmpty(pattern))
        {
            // Split into individual characters
            var result = new List<string>(source.Length);
            foreach (var c in source)
                result.Add(c.ToString());
            return result;
        }
        return new List<string>(source.Split(pattern));
    }

    /// <summary>
    /// Replaces all occurrences of pattern.
    /// </summary>
    public static string StringReplaceAll(string source, string pattern, string replacement)
    {
        return source.Replace(pattern, replacement);
    }

    /// <summary>
    /// Replaces first occurrence of pattern.
    /// </summary>
    public static string StringReplaceFirst(string source, string pattern, string replacement, int startIndex = 0)
    {
        var index = source.IndexOf(pattern, startIndex, StringComparison.Ordinal);
        if (index < 0) return source;
        return source.Substring(0, index) + replacement + source.Substring(index + pattern.Length);
    }

    #endregion

    #region bool operations

    /// <summary>
    /// Parses a string as a boolean.
    /// </summary>
    public static bool BoolParse(string source)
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
    public static bool? BoolTryParse(string source)
    {
        return source switch
        {
            "true" => true,
            "false" => false,
            _ => null
        };
    }

    #endregion

    #region num operations (shared int/double)

    /// <summary>
    /// Parses a string as a num (int or double).
    /// </summary>
    public static object NumParse(string source)
    {
        source = source.Trim();
        
        // Try int first
        if (long.TryParse(source, out var intResult))
            return intResult;
        
        // Try double
        return DoubleParse(source);
    }

    /// <summary>
    /// Checks if a num is an integer.
    /// </summary>
    public static bool NumIsInt(object num)
    {
        return num is long or int or short or sbyte;
    }

    /// <summary>
    /// Checks if a num is a double.
    /// </summary>
    public static bool NumIsDouble(object num)
    {
        return num is double or float;
    }

    /// <summary>
    /// Converts num to int.
    /// </summary>
    public static long NumToInt(object num)
    {
        return num switch
        {
            long l => l,
            int i => i,
            double d => (long)d,
            float f => (long)f,
            _ => Convert.ToInt64(num)
        };
    }

    /// <summary>
    /// Converts num to double.
    /// </summary>
    public static double NumToDouble(object num)
    {
        return num switch
        {
            double d => d,
            float f => f,
            long l => l,
            int i => i,
            _ => Convert.ToDouble(num)
        };
    }

    #endregion
}
