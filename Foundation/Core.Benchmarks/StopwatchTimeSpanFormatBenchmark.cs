using BenchmarkDotNet.Attributes;

namespace Foundation.Core.Benchmarks;

[MemoryDiagnoser]
public class StopwatchTimeSpanFormatBenchmark
{
    private long _ticks;
    
    [GlobalSetup]
    public void GlobalSetup()
    {
        var stopwatchTimeSpan = new StopwatchTimeSpan(1, 23, 59, 59, 999, 999, 999);
        _ticks = stopwatchTimeSpan.Ticks;
    }
    
    [Benchmark]
    public void Format3_Scale3()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 3, ref spanStringBuilder);
    }
    
    [Benchmark]
    public void Format4_Scale3()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 3, ref spanStringBuilder);
    }

    [Benchmark]
    public void Format4_Scale0()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 0, ref spanStringBuilder);
    }
    
    [Benchmark]
    public void Format5_Scale3()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 3, ref spanStringBuilder);
    }    
    
    [Benchmark]
    public void Format5_Scale0()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 0, ref spanStringBuilder);
    }
    
    [Benchmark]
    public void Format6_Scale0()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 0, ref spanStringBuilder);
    }
    
    [Benchmark]
    public void Format6_Scale3()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 3, ref spanStringBuilder);
    }
    
    [Benchmark]
    public void Format7_Scale0()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 0, ref spanStringBuilder);
    }
    
    [Benchmark]
    public void Format7_Scale3()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[64]);
        StopwatchTimeSpanFormat.Format(_ticks, 3, ref spanStringBuilder);
    }    
}