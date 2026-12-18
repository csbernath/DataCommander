using System;
using System.Diagnostics;

namespace Foundation.Core;

public struct StopwatchTimeSpan
{
    private readonly long _ticks;

    public static readonly double TicksPerNanosecond = Stopwatch.Frequency / (double) PowersOf10.Power9;
    public static readonly double TicksPerMicrosecond = Stopwatch.Frequency / (double) PowersOf10.Power6;
    public static readonly double TicksPerMillisecond = Stopwatch.Frequency / (double) PowersOf10.Power3;
    public static readonly long TicksPerSecond = Stopwatch.Frequency;
    public static readonly long TicksPerMinute = TimeSpan.SecondsPerMinute * TicksPerSecond;
    public static readonly long TicksPerHour = TimeSpan.MinutesPerHour * TicksPerMinute;
    public static readonly long TicksPerDay = TimeSpan.HoursPerDay * TicksPerHour;
    public static readonly long TicksPerWeek = DateTimeConstants.DaysPerWeek * TicksPerDay;

    public static readonly double NanosecondsPerTick = (double) PowersOf10.Power9 / Stopwatch.Frequency;
    public static readonly double TimeSpanTicksPerStopwatchTick = (double) TimeSpan.TicksPerSecond / Stopwatch.Frequency;
    public static readonly double MicrosecondsPerTick = (double) PowersOf10.Power6 / Stopwatch.Frequency;
    public static readonly double MillisecondsPerTick = (double) PowersOf10.Power3 / Stopwatch.Frequency;
    public static readonly double SecondsPerTick = 1.0 / Stopwatch.Frequency;

    public StopwatchTimeSpan(long ticks)
    {
        _ticks = ticks;
    }

    public StopwatchTimeSpan(long days, byte hours, byte minutes, byte seconds, short milliseconds, short microseconds, short nanoseconds)
    {
        _ticks =
            days * TicksPerDay +
            hours * TicksPerHour +
            minutes * TicksPerMinute +
            seconds * TicksPerSecond +
            (long)(milliseconds * TicksPerMillisecond) +
            (long)(microseconds * TicksPerMicrosecond) +
            (long)(nanoseconds * TicksPerNanosecond);
    }

    public StopwatchTimeSpan(long days, byte hours, byte minutes, byte seconds, short milliseconds)
        : this(days, hours, minutes, seconds, milliseconds, 0, 0)
    {
    }

    public StopwatchTimeSpan(long days, byte hours, byte minutes, byte seconds)
        : this(days, hours, minutes, seconds, 0)
    {
    }

    public StopwatchTimeSpan(TimeSpan timeSpan) : this(ToTicks(timeSpan))
    {
    }

    public readonly long Ticks => _ticks;

    public TimeSpan Elapsed => ToTimeSpan(Ticks);

    public double TotalHours => (double)Ticks / TicksPerHour;

    public double TotalMinutes => (double)Ticks / TicksPerMinute;

    public double TotalSeconds => (double)Ticks / TicksPerSecond;

    public double TotalMilliseconds => Ticks * TicksPerMillisecond;

    public double TotalMicroseconds => Ticks * TicksPerMicrosecond;

    public double TotalNanoseconds => Ticks * TicksPerNanosecond;

    public static int ToInt32(long ticks, int multiplier)
    {
        var d = (double)multiplier * ticks / TicksPerSecond;
        var int32 = (int)Math.Round(d);
        return int32;
    }

    public static long ToInt64(long ticks, long multiplier)
    {
        var d = (double)multiplier * ticks / Stopwatch.Frequency;
        var int64 = (long)Math.Round(d);
        return int64;
    }

    public static string ToString(long ticks, int scale) => StopwatchTimeSpanFormat.Format(ticks, scale);

    public static long ToTicks(TimeSpan timeSpan) => (long)(timeSpan.TotalSeconds * Stopwatch.Frequency);

    public static TimeSpan ToTimeSpan(long stopwatchTicks)
    {
        var timeSpanTicks = (long)(stopwatchTicks * TimeSpanTicksPerStopwatchTick);
        return new TimeSpan(timeSpanTicks);
    }

    public string ToString(int scale) => ToString(Ticks, scale);
    public override string ToString() => ToString(Ticks, 9);
}