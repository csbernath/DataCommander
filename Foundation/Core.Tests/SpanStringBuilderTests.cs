using Foundation.Core;

namespace Core.Tests;

public class SpanStringBuilderTests
{
    [Fact]
    public void Test_Int16()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[128]);
        spanStringBuilder.TryAppend(short.MaxValue);
        Assert.Equal(short.MaxValue.ToString(), spanStringBuilder.AsSpan());
    }
    
    [Fact]
    public void Test_Int32()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[128]);
        spanStringBuilder.TryAppend(int.MaxValue);
        Assert.Equal(int.MaxValue.ToString(), spanStringBuilder.AsSpan());
    }
    
    [Fact]
    public void Test_Int64()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[128]);
        spanStringBuilder.TryAppend(long.MaxValue);
        Assert.Equal(long.MaxValue.ToString(), spanStringBuilder.AsSpan());
    }    
}