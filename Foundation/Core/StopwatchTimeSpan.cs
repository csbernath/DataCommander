using System;
using System.Diagnostics;
using System.Text;

namespace Foundation.Core;

public struct StopwatchTimeSpan(long ticks)
{
    public StopwatchTimeSpan(TimeSpan timeSpan) : this(ToTicks(timeSpan))
    {
    }

    public readonly long Ticks => ticks;
    public TimeSpan Elapsed => ToTimeSpan(Ticks);
    public double TotalHours => (double)Ticks / StopwatchConstants.TicksPerHour;
    public double TotalMinutes => (double)Ticks / StopwatchConstants.TicksPerMinute;
    public double TotalSeconds => (double)Ticks / StopwatchConstants.TicksPerSecond;
    public double TotalMilliseconds => Ticks * StopwatchConstants.TicksPerMillisecond;
    public double TotalMicroseconds => Ticks * StopwatchConstants.TicksPerMicrosecond;
    public double TotalNanoseconds => Ticks * StopwatchConstants.TicksPerNanosecond;

    public static int ToInt32(long ticks, int multiplier)
    {
        var d = (double)multiplier * ticks / StopwatchConstants.TicksPerSecond;
        var int32 = (int)Math.Round(d);
        return int32;
    }

    public static long ToInt64(long ticks, long multiplier)
    {
        var d = (double)multiplier * ticks / Stopwatch.Frequency;
        var int64 = (long)Math.Round(d);
        return int64;
    }

    public static string ToString(long ticks, int scale)
    {
        var totalSeconds = ticks / StopwatchConstants.TicksPerSecond;
        var fractionTicks = ticks - totalSeconds * StopwatchConstants.TicksPerSecond;
        var multiplier = Pow10(scale);
        var fraction = (double)multiplier * fractionTicks / StopwatchConstants.TicksPerSecond;
        fraction = Math.Round(fraction);
        var fractionInt64 = (ulong)fraction;
        if (fractionInt64 == multiplier)
        {
            fractionInt64 = 0;
            totalSeconds++;
        }

        string? fractionString = null;
        if (scale > 0)
            fractionString = $".{fractionInt64.ToString().PadLeft(scale, '0')}";

        var stringBuilder = new StringBuilder();
        var days = ticks / StopwatchConstants.TicksPerDay;

        if (days != 0)
        {
            totalSeconds -= TimeSpan.SecondsPerDay * days;

            stringBuilder.Append(days);
            stringBuilder.Append('.');
        }        

        var hours = totalSeconds / TimeSpan.SecondsPerHour;
        var seconds = (int)(totalSeconds - (hours * TimeSpan.SecondsPerHour));
        var minutes = seconds / (int)TimeSpan.MinutesPerHour;
        seconds -= minutes * (int)TimeSpan.MinutesPerHour;

        if (stringBuilder.Length > 0 || hours > 0)
        {
            stringBuilder.Append(hours.ToString().PadLeft(2, '0'));
            stringBuilder.Append(':');
        }

        stringBuilder.Append(minutes.ToString().PadLeft(2, '0'));
        stringBuilder.Append(':');
        stringBuilder.Append(seconds.ToString().PadLeft(2, '0'));

        var s = $"{stringBuilder}{fractionString}";
        return s;
    }

    public static long ToTicks(TimeSpan timeSpan) => (long)(timeSpan.TotalSeconds * Stopwatch.Frequency);

    public static TimeSpan ToTimeSpan(long stopwatchTicks)
    {
        var dateTimeTicks = (long)(stopwatchTicks * StopwatchConstants.TimeSpanTicksPerStopwatchTick);
        return new TimeSpan(dateTimeTicks);
    }

    public string ToString(int scale) => ToString(Ticks, scale);
    public override string ToString() => ToString(Ticks, 9);
    private static ulong Pow10(int pow) => PowersOf10.Array[pow];
}