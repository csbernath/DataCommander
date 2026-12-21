using System;

namespace Foundation.Core;

public readonly struct StopwatchTimeSpanParts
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
        var (days, remainingTicks) = Math.DivRem(ticks, StopwatchTimeSpan.TicksPerDay);
        (var hours, remainingTicks) = Math.DivRem(remainingTicks, StopwatchTimeSpan.TicksPerHour);
        (var minutes, remainingTicks) = Math.DivRem(remainingTicks, StopwatchTimeSpan.TicksPerMinute);
        (var seconds, remainingTicks) = Math.DivRem(remainingTicks, StopwatchTimeSpan.TicksPerSecond);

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
        var fractionSeconds = (double)_fractionTicks / StopwatchTimeSpan.TicksPerSecond;
        var roundedFractionSeconds = Math.Round(fractionSeconds, scale);
     
        var roundedTicks =
            _days * StopwatchTimeSpan.TicksPerDay +
            _hours * StopwatchTimeSpan.TicksPerHour +
            _minutes * StopwatchTimeSpan.TicksPerMinute +
            (_seconds + roundedFractionSeconds) * StopwatchTimeSpan.TicksPerSecond;
        
        return new StopwatchTimeSpanParts((long)roundedTicks);
    }
}