// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Runtime.Core;

/// <summary>
/// Implements the print() function from dart:core.
/// </summary>
public static class Print
{
    private static TextWriter _output = Console.Out;

    /// <summary>
    /// The output sink for print statements. Defaults to Console.WriteLine.
    /// </summary>
    public static Action<object?> OutputSink { get; set; } = obj => _output.WriteLine(obj);

    /// <summary>
    /// Sets the output writer.
    /// </summary>
    public static void SetOutput(TextWriter writer)
    {
        _output = writer;
        OutputSink = obj => _output.WriteLine(obj);
    }

    /// <summary>
    /// Prints an object to the output.
    /// </summary>
    public static void PrintLine(object? obj)
    {
        OutputSink(obj);
    }

    /// <summary>
    /// Resets the output sink to the default (Console.WriteLine).
    /// </summary>
    public static void ResetOutputSink()
    {
        _output = Console.Out;
        OutputSink = obj => _output.WriteLine(obj);
    }
}

/// <summary>
/// Dart identical() function implementation.
/// </summary>
public static class DartIdentical
{
    /// <summary>
    /// Checks if two objects are identical (same reference).
    /// </summary>
    public static bool Identical(object? a, object? b)
    {
        return ReferenceEquals(a, b);
    }

    /// <summary>
    /// Returns the identity hash code for an object.
    /// </summary>
    public static int IdentityHashCode(object? obj)
    {
        return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj!);
    }
}

/// <summary>
/// Dart assertions support.
/// </summary>
public static class DartAssert
{
    /// <summary>
    /// Whether assertions are enabled.
    /// </summary>
    public static bool AssertionsEnabled { get; set; } = true;

    /// <summary>
    /// Asserts that a condition is true.
    /// </summary>
    public static void Assert(bool condition, string? message = null)
    {
        if (AssertionsEnabled && !condition)
        {
            throw new AssertionException(message ?? "Assertion failed");
        }
    }

    /// <summary>
    /// Asserts that a condition is true with a lazy message.
    /// </summary>
    public static void Assert(bool condition, Func<string> messageGenerator)
    {
        if (AssertionsEnabled && !condition)
        {
            throw new AssertionException(messageGenerator());
        }
    }
}

/// <summary>
/// Exception thrown when an assertion fails.
/// </summary>
public class AssertionException : Exception
{
    public AssertionException(string message) : base(message) { }
}

/// <summary>
/// Dart Duration implementation.
/// </summary>
public readonly struct Duration : IComparable<Duration>, IEquatable<Duration>
{
    public static readonly Duration Zero = new(0);

    private readonly long _microseconds;

    public Duration(long microseconds)
    {
        _microseconds = microseconds;
    }

    public static Duration FromDays(int days) => new(days * MicrosecondsPerDay);
    public static Duration FromHours(int hours) => new(hours * MicrosecondsPerHour);
    public static Duration FromMinutes(int minutes) => new(minutes * MicrosecondsPerMinute);
    public static Duration FromSeconds(int seconds) => new(seconds * MicrosecondsPerSecond);
    public static Duration FromMilliseconds(int milliseconds) => new(milliseconds * MicrosecondsPerMillisecond);
    public static Duration FromMicroseconds(long microseconds) => new(microseconds);

    public const long MicrosecondsPerMillisecond = 1000;
    public const long MicrosecondsPerSecond = 1000000;
    public const long MicrosecondsPerMinute = 60000000;
    public const long MicrosecondsPerHour = 3600000000;
    public const long MicrosecondsPerDay = 86400000000;

    public const long MillisecondsPerSecond = 1000;
    public const long MillisecondsPerMinute = 60000;
    public const long MillisecondsPerHour = 3600000;
    public const long MillisecondsPerDay = 86400000;

    public const long SecondsPerMinute = 60;
    public const long SecondsPerHour = 3600;
    public const long SecondsPerDay = 86400;

    public const long MinutesPerHour = 60;
    public const long MinutesPerDay = 1440;

    public const long HoursPerDay = 24;

    public long InMicroseconds => _microseconds;
    public long InMilliseconds => _microseconds / MicrosecondsPerMillisecond;
    public long InSeconds => _microseconds / MicrosecondsPerSecond;
    public long InMinutes => _microseconds / MicrosecondsPerMinute;
    public long InHours => _microseconds / MicrosecondsPerHour;
    public long InDays => _microseconds / MicrosecondsPerDay;

    public bool IsNegative => _microseconds < 0;

    public Duration Abs() => new(Math.Abs(_microseconds));

    public static Duration operator +(Duration a, Duration b) => new(a._microseconds + b._microseconds);
    public static Duration operator -(Duration a, Duration b) => new(a._microseconds - b._microseconds);
    public static Duration operator -(Duration d) => new(-d._microseconds);
    public static Duration operator *(Duration d, int factor) => new(d._microseconds * factor);
    public static Duration operator /(Duration d, int divisor) => new(d._microseconds / divisor);
    public static bool operator <(Duration a, Duration b) => a._microseconds < b._microseconds;
    public static bool operator >(Duration a, Duration b) => a._microseconds > b._microseconds;
    public static bool operator <=(Duration a, Duration b) => a._microseconds <= b._microseconds;
    public static bool operator >=(Duration a, Duration b) => a._microseconds >= b._microseconds;
    public static bool operator ==(Duration a, Duration b) => a._microseconds == b._microseconds;
    public static bool operator !=(Duration a, Duration b) => a._microseconds != b._microseconds;

    public int CompareTo(Duration other) => _microseconds.CompareTo(other._microseconds);
    public bool Equals(Duration other) => _microseconds == other._microseconds;
    public override bool Equals(object? obj) => obj is Duration d && Equals(d);
    public override int GetHashCode() => _microseconds.GetHashCode();

    public TimeSpan ToTimeSpan() => TimeSpan.FromTicks(_microseconds * 10);
    public static Duration FromTimeSpan(TimeSpan timeSpan) => new(timeSpan.Ticks / 10);

    public override string ToString()
    {
        var micros = _microseconds;
        var sign = "";
        if (micros < 0)
        {
            sign = "-";
            micros = -micros;
        }

        var hours = micros / MicrosecondsPerHour;
        micros %= MicrosecondsPerHour;
        var minutes = micros / MicrosecondsPerMinute;
        micros %= MicrosecondsPerMinute;
        var seconds = micros / MicrosecondsPerSecond;
        micros %= MicrosecondsPerSecond;

        var paddedMinutes = minutes.ToString().PadLeft(2, '0');
        var paddedSeconds = seconds.ToString().PadLeft(2, '0');
        var paddedMicros = micros.ToString().PadLeft(6, '0');

        return $"{sign}{hours}:{paddedMinutes}:{paddedSeconds}.{paddedMicros}";
    }
}

// Helper extension for integer division
file static class IntDivExtensions
{
    public static long op_TruncatingDivision(this long left, long right) => left / right;
}
