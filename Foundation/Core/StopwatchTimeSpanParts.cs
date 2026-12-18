using System;

namespace Foundation.Core;

public struct StopwatchTimeSpanParts
{
    private readonly long _days;
    private readonly byte _hours;
    private readonly byte _minutes;
    private readonly byte _seconds;
    private readonly long _fractionTicks;

    public StopwatchTimeSpanParts(long days, byte hours, byte minutes, byte seconds, long fractionTicks)
    {
        _days = days;
        _hours = hours;
        _minutes = minutes;
        _seconds = seconds;
        _fractionTicks = fractionTicks;
    }

    public StopwatchTimeSpanParts(long ticks)
    {
        var (days, remainingTicks) = Divide(ticks, StopwatchTimeSpan.TicksPerDay);
        (var hours, remainingTicks) = Divide(remainingTicks, StopwatchTimeSpan.TicksPerHour);
        (var minutes, remainingTicks) = Divide(remainingTicks, StopwatchTimeSpan.TicksPerMinute);
        (var seconds, remainingTicks) = Divide(remainingTicks, StopwatchTimeSpan.TicksPerSecond);

        _days = days;
        _hours = (byte)hours;
        _minutes = (byte)minutes;
        _seconds = (byte)seconds;
        _fractionTicks = remainingTicks;
    }

    public long Days => _days;
    public byte Hours => _hours;
    public byte Minutes => _minutes;
    public byte Seconds => _seconds;
    public long FractionTicks => _fractionTicks;

    public StopwatchTimeSpanParts Round(int scale)
    {
        var multiplier = Pow10(scale);
        var fractionSeconds = (double)_fractionTicks / StopwatchTimeSpan.TicksPerSecond;
        var multipliedFractionSeconds = multiplier * fractionSeconds;
        var roundedFraction = (long)Math.Round(multipliedFractionSeconds);

        var seconds = _seconds;
        if (roundedFraction == multiplier)
        {
            ++seconds;
            roundedFraction = 0;
        }

        var roundedFractionSeconds = (double)roundedFraction / multiplier;

        var roundedTicks =
            _days * StopwatchTimeSpan.TicksPerDay +
            _hours * StopwatchTimeSpan.TicksPerHour +
            _minutes * StopwatchTimeSpan.TicksPerMinute +
            (seconds + roundedFractionSeconds) * StopwatchTimeSpan.TicksPerSecond;

        return new StopwatchTimeSpanParts((long)roundedTicks);
    }

    private static (long quotient, long remainder) Divide(long dividend, long divisor)
    {
        var quotient = dividend / divisor;
        var remainder = dividend % divisor;
        return (quotient, remainder);
    }
    
    private static long Pow10(int pow) => PowersOf10.Array[pow];    
}