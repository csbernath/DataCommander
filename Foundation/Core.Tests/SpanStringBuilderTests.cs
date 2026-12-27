using Foundation.Core;

namespace Core.Tests;

public class SpanStringBuilderTests
{
    [Fact]
    public void Test_Int16()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[128]);
        var succeeded = spanStringBuilder.TryAppend(short.MaxValue);
        Assert.True(succeeded);
        Assert.Equal(short.MaxValue.ToString(), spanStringBuilder.AsSpan());
    }
    
    [Fact]
    public void Test_Int16_3()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[3*5-1]);
        
        var succeeded = spanStringBuilder.TryAppend((short)11111);
        Assert.True(succeeded);
        
        succeeded = spanStringBuilder.TryAppend((short)22222);
        Assert.True(succeeded);
        
        succeeded = spanStringBuilder.TryAppend((short)12333);
        Assert.False(succeeded);
        
        Assert.Equal("1111122222", spanStringBuilder.AsSpan());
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

    [Fact]
    public void Test_Chars()
    {
        var spanStringBuilder = new SpanStringBuilder(stackalloc char[128]);
        spanStringBuilder.TryAppend("Árvíztűrú tükörfúrógép");
    }
}