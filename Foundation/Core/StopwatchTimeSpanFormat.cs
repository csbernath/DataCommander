using System;
using System.Runtime.CompilerServices;

namespace Foundation.Core;

public static class StopwatchTimeSpanFormat
{
    private static ReadOnlySpan<char> FirstDigit =>
    [
        '0', '0', '0', '0', '0', '0', '0', '0', '0', '0',
        '1', '1', '1', '1', '1', '1', '1', '1', '1', '1',
        '2', '2', '2', '2', '2', '2', '2', '2', '2', '2',
        '3', '3', '3', '3', '3', '3', '3', '3', '3', '3',
        '4', '4', '4', '4', '4', '4', '4', '4', '4', '4',
        '5', '5', '5', '5', '5', '5', '5', '5', '5', '5'
    ];

    private static ReadOnlySpan<char> SecondDigit =>
    [
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9'
    ];
    
    public static void Format(long ticks, int scale, ref SpanStringBuilder stringBuilder)
    {
        var secondsDouble = (double)ticks / StopwatchTimeSpan.TicksPerSecond;
        var roundedSeconds = Math.Round(secondsDouble, scale);
        var roundedTicks = (long)(roundedSeconds * StopwatchTimeSpan.TicksPerSecond);

        var (days, remainingTicks) = Math.DivRem(roundedTicks, StopwatchTimeSpan.TicksPerDay);
        (var hours, remainingTicks) = Math.DivRem(remainingTicks, StopwatchTimeSpan.TicksPerHour);
        (var minutes, remainingTicks) = Math.DivRem(remainingTicks, StopwatchTimeSpan.TicksPerMinute);
        (var seconds, remainingTicks) = Math.DivRem(remainingTicks, StopwatchTimeSpan.TicksPerSecond);

        Format(days, (byte)hours, (byte)minutes, (byte)seconds, remainingTicks, scale, ref stringBuilder);
    }

    public static string Format(long ticks, int scale)
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[20]);
        Format(ticks, scale, ref spanStringBuilder);
        return spanStringBuilder.AsSpan().ToString();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Format(long days, byte hours, byte minutes, byte seconds, long fractionTicks, int scale, ref SpanStringBuilder stringBuilder)
    {
        if (days > 0)
        {
            stringBuilder.TryAppend(days);
            stringBuilder.TryAppend('.');
        }

        if (days > 0 || hours > 0)
        {
            AppendTwoDigits(hours, ref stringBuilder);
            stringBuilder.TryAppend(':');
        }

        AppendTwoDigits(minutes, ref stringBuilder);
        stringBuilder.TryAppend(':');
        AppendTwoDigits(seconds, ref stringBuilder);

        if (scale > 0)
        {
            stringBuilder.TryAppend('.');
            AppendFraction(fractionTicks, scale, ref stringBuilder);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendFraction(long fractionTicks, int scale, ref SpanStringBuilder stringBuilder)
    {
        var multiplier = Pow10(scale);
        var multipliedSeconds = multiplier * fractionTicks / StopwatchTimeSpan.TicksPerSecond;
        Span<char> destination = stackalloc char[20];
        var succeeded = multipliedSeconds.TryFormat(destination, out var charsWritten);
        if (succeeded)
        {
            var padLeftCount = scale - charsWritten;
            stringBuilder.TryAppend('0', padLeftCount);
            
            var digits = destination.Slice(0, charsWritten);
            stringBuilder.TryAppend(digits);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AppendTwoDigits(byte value, ref SpanStringBuilder stringBuilder)
    {
        stringBuilder.TryAppend(FirstDigit[value]);
        stringBuilder.TryAppend(SecondDigit[value]);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string ToTwoDigitString(byte value) => value.ToString().PadLeft(2, '0');

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long Pow10(int pow) => PowersOf10.Array[pow];
}