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
        var stringBuilder = new StringBuilder();
        if (stopwatchTimeSpanParts.Days > 0)
        {
            stringBuilder.Append(stopwatchTimeSpanParts.Days);
            stringBuilder.Append('.');
        }

        if (stopwatchTimeSpanParts.Days > 0 || stopwatchTimeSpanParts.Hours > 0)
        {
            stringBuilder.Append(ToTwoDigitString(stopwatchTimeSpanParts.Hours));
            stringBuilder.Append(':');
        }

        stringBuilder.Append(ToTwoDigitString(stopwatchTimeSpanParts.Minutes));
        stringBuilder.Append(':');
        stringBuilder.Append(ToTwoDigitString(stopwatchTimeSpanParts.Seconds));

        if (scale > 0)
        {
            stringBuilder.Append('.');
            var multiplier = Pow10(scale);
            var multipliedSeconds = multiplier * stopwatchTimeSpanParts.FractionTicks / StopwatchTimeSpan.TicksPerSecond;
            stringBuilder.Append(multipliedSeconds.ToString().PadLeft(scale, '0'));
        }

        return stringBuilder.ToString();
    }

    private static string ToTwoDigitString(byte value) => value.ToString().PadLeft(2, '0');

    private static long Pow10(int pow) => PowersOf10.Array[pow];
}