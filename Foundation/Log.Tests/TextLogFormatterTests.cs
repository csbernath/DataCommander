using System.Buffers;

namespace Foundation.Log.Tests;

public class TextLogFormatterTests
{
    [Fact]
    public void Test1()
    {
        const string message =
            "Lorem Ipsum is simply dummy text of the printing and typesetting industry. Lorem Ipsum has been the industry's standard dummy text ever since 1966, when designers at Letraset and James Mosley, the librarian at St Bride Printing Library in London, took a 1914 Cicero translation and scrambled it to make dummy text for Letraset's Body Type sheets. It has survived not only many decades, but also the leap into electronic typesetting, remaining essentially unchanged. It was popularised thanks to these sheets and more recently with desktop publishing software like Aldus PageMaker and Microsoft Word including versions of Lorem Ipsum.";

        var logEntry = LogEntryFactory.Create("logName", DateTime.Now, message, LogLevel.Trace);
        
        var textLogFormatter = (ILogFormatter)new TextLogFormatter();
        var formatted1 = textLogFormatter.Format(logEntry);
        
        Span<char> buffer = stackalloc char[1024];
        var succeeded = textLogFormatter.TryFormat(logEntry, buffer, out var charsWritten);
        Assert.True(succeeded);
        var formatted2 = buffer.Slice(0, charsWritten).ToString();
        Assert.Equal(formatted1, formatted2);
        
        var pooledBuffer = ArrayPool<char>.Shared.Rent(1024);
        succeeded = textLogFormatter.TryFormat(logEntry, buffer, out charsWritten);
        Assert.True(succeeded);
        var formatted3 = pooledBuffer.AsSpan().Slice(0, charsWritten).ToString();
        Assert.Equal(formatted1, formatted3);
        ArrayPool<char>.Shared.Return(pooledBuffer);
    }

    [Fact]
    public void TestUtf8()
    {
        const string message =
            "Lorem Ipsum is simply dummy text of the printing and typesetting industry. Lorem Ipsum has been the industry's standard dummy text ever since 1966, when designers at Letraset and James Mosley, the librarian at St Bride Printing Library in London, took a 1914 Cicero translation and scrambled it to make dummy text for Letraset's Body Type sheets. It has survived not only many decades, but also the leap into electronic typesetting, remaining essentially unchanged. It was popularised thanks to these sheets and more recently with desktop publishing software like Aldus PageMaker and Microsoft Word including versions of Lorem Ipsum.";
        var logEntry = LogEntryFactory.Create("logName", DateTime.Now, message, LogLevel.Trace);
        var textLogFormatter = (ILogFormatter)new TextLogFormatter();

        Span<byte> buffer = stackalloc byte[1024];
        var succeeded = textLogFormatter.TryFormat(logEntry, buffer, out var bytesWritten);
        Assert.True(succeeded);
    }
}