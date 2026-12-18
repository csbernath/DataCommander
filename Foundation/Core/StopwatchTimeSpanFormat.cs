using System.Text;

namespace Foundation.Core;

public static class StopwatchTimeSpanFormat
{
    public static string Format(long ticks, int scale)
    {
        var timeSpanParts = new StopwatchTimeSpanParts(ticks);
        var roundedTimeSpanParts = timeSpanParts.Round(scale);
        return Format(roundedTimeSpanParts, scale);
    }

    private static string Format(StopwatchTimeSpanParts stopwatchTimeSpanParts, int scale)
    {
        var sb = new StringBuilder();
        if (stopwatchTimeSpanParts.Days > 0)
        {
            sb.Append(stopwatchTimeSpanParts.Days);
            sb.Append('.');
        }

        if (stopwatchTimeSpanParts.Days > 0 || stopwatchTimeSpanParts.Hours > 0)
        {
            sb.Append(ToTwoDigitString(stopwatchTimeSpanParts.Hours));
            sb.Append(':');
        }

        sb.Append(ToTwoDigitString(stopwatchTimeSpanParts.Minutes));
        sb.Append(':');
        sb.Append(ToTwoDigitString(stopwatchTimeSpanParts.Seconds));

        if (scale > 0)
        {
            sb.Append('.');
            var multiplier = Pow10(scale);
            var multipliedSeconds = multiplier * stopwatchTimeSpanParts.FractionTicks / StopwatchTimeSpan.TicksPerSecond;
            sb.Append(multipliedSeconds.ToString().PadLeft(scale, '0'));
        }

        return sb.ToString();
    }

    private static string ToTwoDigitString(byte value) => value.ToString().PadLeft(2, '0');

    private static long Pow10(int pow) => PowersOf10.Array[pow];
}