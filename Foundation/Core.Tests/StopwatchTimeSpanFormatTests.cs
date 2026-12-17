using Foundation.Core;

namespace Core.Tests;

public class StopwatchTimeSpanFormatTests
{
    [Fact]
    public void Test1()
    {
        var elapsedTicks = (long)(new TimeSpan(1, 2, 3, 4, 5, 6).Ticks * StopwatchConstants.TimeSpanTicksPerStopwatchTick);
        var s1 = StopwatchTimeSpanFormat.Format(elapsedTicks, 9);
        var s2 = StopwatchTimeSpanFormat.Format(elapsedTicks, 9);
        Assert.Equal(s1, s2);
    }
    
    [Fact]
    public void Test2()
    {
        var elapsedTicks = (long)(new TimeSpan(1, 2, 3, 4, 888, 999).Ticks * StopwatchConstants.TimeSpanTicksPerStopwatchTick);
        var s1 = StopwatchTimeSpanFormat.Format(elapsedTicks, 2);
        var s2 = StopwatchTimeSpanFormat.Format(elapsedTicks, 2);
        Assert.Equal(s1, s2);
    }    
}