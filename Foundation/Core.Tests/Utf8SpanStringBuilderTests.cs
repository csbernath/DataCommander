using Foundation.Core;

namespace Core.Tests;

public class Utf8SpanStringBuilderTests
{
    [Fact]
    public void Test1()
    {
        var utf8SpanStringBuilder = new Utf8SpanStringBuilder(stackalloc byte[128]);
        var succeeded = utf8SpanStringBuilder.TryAppend(long.MaxValue);
        Assert.True(succeeded);
    }
    
    [Fact]
    public void Test2()
    {
        var utf8SpanStringBuilder = new Utf8SpanStringBuilder(stackalloc byte[128]);
        var succeeded = utf8SpanStringBuilder.TryAppend('0', 10);
        Assert.True(succeeded);
    }    
}