using System.Diagnostics;
using Foundation.Core;

namespace Core.Tests;

public class StopwatchTimeSpanTests
{
    // [Fact]
    // public void Test1()
    // {
    //     long ticks = Stopwatch.Frequency * 3;
    //     int scale = 0;
    //     var s = StopwatchTimeSpanFormat.Format(ticks, scale);
    //     Assert.Equal("00:03", s);
    // }
    //
    // [Fact]
    // public void Test2()
    // {
    //     long ticks = Stopwatch.Frequency * 3 - 1;
    //     int scale = 0;
    //     var s = StopwatchTimeSpanFormat.Format(ticks, 9);
    //     Assert.Equal("00:02.999999900", s);
    // }
    //
    // [Fact]
    // public void Test3()
    // {
    //     long ticks = Stopwatch.Frequency * 3 + 1;
    //     int scale = 0;
    //     var s = StopwatchTimeSpanFormat.Format(ticks, 9);
    //     Assert.Equal("00:03.000000100", s);
    // }
    //
    // [Fact]
    // public void Test4()
    // {
    //     long ticks = Stopwatch.Frequency * 3 + 2;
    //     int scale = 0;
    //     var s = StopwatchTimeSpanFormat.Format(ticks, 9);
    //     Assert.Equal("00:03.000000200", s);
    // }
    //
    // [Fact]
    // public void Test5()
    // {
    //     long ticks = (long)(Stopwatch.Frequency * 3.5);
    //     int scale = 0;
    //     var s = StopwatchTimeSpanFormat.Format(ticks, 9);
    //     Assert.Equal("00:03.500000000", s);
    // }
    //
    // [Fact]
    // public void Test6()
    // {
    //     var stopwatchTimeSpan = new StopwatchTimeSpan(1, 23, 59, 59, 999);
    //     var x = StopwatchTimeSpanFormat.Format(stopwatchTimeSpan.Ticks, 0);
    //     Assert.Equal("2.00:00:00", x);
    //     
    //     x = StopwatchTimeSpanFormat.Format(stopwatchTimeSpan.Ticks, 1);
    //     Assert.Equal("2.00:00:00.0", x);
    //     
    //     x = StopwatchTimeSpanFormat.Format(stopwatchTimeSpan.Ticks, 2);
    //     Assert.Equal("2.00:00:00.00", x);
    //     
    //     x = StopwatchTimeSpanFormat.Format(stopwatchTimeSpan.Ticks, 3);
    //     Assert.Equal("1.23:59:59.999", x);
    //     
    //     x = StopwatchTimeSpanFormat.Format(stopwatchTimeSpan.Ticks, 4);
    //     Assert.Equal("1.23:59:59.9990", x);
    // }
    //
    // [Fact]
    // public void Test7()
    // {
    //     var stopwatchTimeSpan = new StopwatchTimeSpan(0, 0, 0, 0, 0, 0, 100);
    //     var x = stopwatchTimeSpan.ToString(8);        
    //     x = stopwatchTimeSpan.ToString(18);
    // }    
}