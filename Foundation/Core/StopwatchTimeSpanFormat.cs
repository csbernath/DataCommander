using System;
using System.Text;

namespace Foundation.Core;

public static class StopwatchTimeSpanFormat
{
    public static string Format(long elapsedTicks, int scale)
    {
        var elapsedTime = ToElapsedTime(elapsedTicks);
        return Format(elapsedTime, scale);
    }

    private static string Format(ElapsedTime elapsedTime, int scale)
    {
        var (seconds, fraction) = CalculateSecondsAndFraction(elapsedTime, scale);
        return Format(elapsedTime.Days, elapsedTime.Hours, elapsedTime.Minutes, seconds, scale, fraction);
    }

    private static (byte seconds, ulong fraction) CalculateSecondsAndFraction(ElapsedTime elapsedTime, int scale)
    {
        var multiplier = Pow10(scale);

        var fractionSeconds = (double)elapsedTime.FractionTicks / StopwatchConstants.TicksPerSecond;
        var multipliedFractionSeconds = multiplier * fractionSeconds;
        var fraction = (ulong)Math.Round(multipliedFractionSeconds);

        var seconds = elapsedTime.Seconds;
        if (fraction == multiplier)
        {
            ++seconds;
            fraction = 0;
        }

        return (seconds, fraction);
    }

    private static string Format( ulong days, byte hours, byte minutes, byte seconds, int scale, ulong fraction)
    {
        var sb = new StringBuilder();
        if (days > 0)
        {
            sb.Append(days);
            sb.Append('.');
        }

        if (days > 0 || hours > 0)
        {
            sb.Append(ToTwoDigitString(hours));
            sb.Append(':');
        }

        sb.Append(ToTwoDigitString(minutes));
        sb.Append(':');
        sb.Append(ToTwoDigitString(seconds));

        if (fraction > 0)
        {
            sb.Append('.');
            sb.Append(fraction.ToString().PadLeft(scale, '0'));
        }

        return sb.ToString();
    }

    private static string ToTwoDigitString(byte value) => value.ToString().PadLeft(2, '0');

    private static ElapsedTime ToElapsedTime(long elapsedTicks)
    {
        var (days, remainingTicks) = Divide(elapsedTicks, StopwatchConstants.TicksPerDay);
        (var hours, remainingTicks) = Divide(remainingTicks, StopwatchConstants.TicksPerHour);
        (var minutes, remainingTicks) = Divide(remainingTicks, StopwatchConstants.TicksPerMinute);
        (var seconds, remainingTicks) = Divide(remainingTicks, StopwatchConstants.TicksPerSecond);
        return new ElapsedTime((ulong)days, (byte)hours, (byte)minutes, (byte)seconds, (ulong)remainingTicks);
    }

    private static (long quotient, long remainder) Divide(long dividend, long divisor)
    {
        var quotient = dividend / divisor;
        var remainder = dividend % divisor;
        return (quotient, remainder);
    }

    private static ulong Pow10(int pow) => PowersOf10.Array[pow];

    private record ElapsedTime(ulong Days, byte Hours, byte Minutes, byte Seconds, ulong FractionTicks);
}