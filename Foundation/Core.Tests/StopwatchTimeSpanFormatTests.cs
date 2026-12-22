using Foundation.Core;

namespace Core.Tests;

public class StopwatchTimeSpanFormatTests
{
    // [Fact]
    // public void Test1()
    // {
    //     var elapsedTicks = (long)(new TimeSpan(1, 2, 3, 4, 5, 6).Ticks * StopwatchTimeSpan.TimeSpanTicksPerStopwatchTick);
    //     var s1 = StopwatchTimeSpanFormat.Format(elapsedTicks, 9);
    //     var s2 = StopwatchTimeSpanFormat.Format(elapsedTicks, 9);
    //     Assert.Equal(s1, s2);
    // }
    
    // [Fact]
    // public void Test2()
    // {
    //     var elapsedTicks = (long)(new TimeSpan(1, 2, 3, 4, 888, 999).Ticks * StopwatchTimeSpan.TimeSpanTicksPerStopwatchTick);
    //     var s1 = StopwatchTimeSpanFormat.Format(elapsedTicks, 2);
    //     var s2 = StopwatchTimeSpanFormat.Format(elapsedTicks, 2);
    //     Assert.Equal(s1, s2);
    // }
    
    // [Fact]
    // public void Format7()
    // {
    //     var stopwatchTimeSpan = new StopwatchTimeSpan(1, 23, 59, 59, 999, 999, 999);
    //     var ticks = stopwatchTimeSpan.Ticks;
    //     var format1 = StopwatchTimeSpanFormat.Format(ticks, 3);
    //     var format2 = StopwatchTimeSpanFormat.Format2(ticks, 3);
    //     
    //     var spanStringBuilder = new SpanStringBuilder(stackalloc char[128]);
    //     StopwatchTimeSpanFormat.Format3(ticks, 3, ref spanStringBuilder);
    //     var format3 = spanStringBuilder.AsSpan();
    //     
    //     var spanStringBuilder4 = new SpanStringBuilder(stackalloc char[128]);
    //     StopwatchTimeSpanFormat.Format4(ticks, 3, ref spanStringBuilder4);
    //     var format4 = spanStringBuilder4.AsSpan();
    //     
    //     var spanStringBuilder5 = new SpanStringBuilder(stackalloc char[128]);
    //     StopwatchTimeSpanFormat.Format5(ticks, 3, ref spanStringBuilder5);
    //     var format5 = spanStringBuilder5.AsSpan();
    //     
    //     var spanStringBuilder6 = new SpanStringBuilder(stackalloc char[128]);
    //     StopwatchTimeSpanFormat.Format6(ticks, 3, ref spanStringBuilder6);
    //     var format6 = spanStringBuilder6.AsSpan();
    //     
    //     var spanStringBuilder7 = new SpanStringBuilder(stackalloc char[128]);
    //     StopwatchTimeSpanFormat.Format(ticks, 3, ref spanStringBuilder7);
    //     var format7 = spanStringBuilder7.AsSpan();
    //     
    //     Assert.Equal(format1, format2);
    //     Assert.Equal(format1, format3);
    //     Assert.Equal(format1, format4);
    //     Assert.Equal(format1, format5);
    //     Assert.Equal(format1, format6);
    //     Assert.Equal(format1, format7);        
    // }    
}