using System;
using Foundation.Core;

namespace Foundation.Log;

public sealed class TextLogFormatter : ILogFormatter
{
    internal static string Format(LogEntry entry)
    {
        var logLevelChar = GetLogLevelChar(entry);
        var result =
            $"[{entry.CreationTime:HH:mm:ss.fff}|{entry.Id}|{logLevelChar}|{entry.ThreadName},{entry.ManagedThreadId}|{entry.LogName}] {entry.Message}\r\n";
        return result;
    }

    string? ILogFormatter.Begin() => null;
    string ILogFormatter.Format(LogEntry entry) => Format(entry);

    bool ILogFormatter.TryFormat(LogEntry entry, Span<char> destination, out int charsWritten)
    {
        var logLevelChar = GetLogLevelChar(entry);        
        var spanStringBuilder = new SpanStringBuilder(destination);
        charsWritten = 0;
        
        var succeeded = spanStringBuilder.TryAppend('[');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend($"{entry.CreationTime:HH:mm:ss.fff}");
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(entry.Id);
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(logLevelChar);
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(entry.ThreadName);
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(',');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(entry.ManagedThreadId);
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(entry.LogName);
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(']');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(' ');
        if (!succeeded) return succeeded;
        
        succeeded = spanStringBuilder.TryAppend(entry.Message);
        if (!succeeded) return succeeded;

        succeeded = spanStringBuilder.TryAppendLine();
        if (!succeeded) return succeeded;

        charsWritten = spanStringBuilder.Length;

        return succeeded;
    }

    public bool TryFormat(LogEntry entry, Span<byte> utf8Destination, out int bytesWritten)
    {
        var logLevelChar = GetLogLevelChar(entry);
        var utf8SpanStringBuilder = new Utf8SpanStringBuilder(utf8Destination);
        bytesWritten = 0;
        
        var succeeded = utf8SpanStringBuilder.TryAppend('[');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend($"{entry.CreationTime:HH:mm:ss.fff}");
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(entry.Id);
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(logLevelChar);
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(entry.ThreadName);
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(',');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(entry.ManagedThreadId);
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend('|');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(entry.LogName);
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(']');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(' ');
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppend(entry.Message);
        if (!succeeded) return succeeded;
        
        succeeded = utf8SpanStringBuilder.TryAppendLine();
        if (!succeeded) return succeeded;

        bytesWritten = utf8SpanStringBuilder.Length;

        return succeeded;
    }

    string? ILogFormatter.End() => null;

    private static char GetLogLevelChar(LogEntry entry)
    {
        var logLevelChar = entry.LogLevel switch
        {
            LogLevel.Debug => 'D',
            LogLevel.Error => 'E',
            LogLevel.Information => 'I',
            LogLevel.Trace => 'T',
            LogLevel.Warning => 'W',
            _ => '?',
        };
        return logLevelChar;
    }
}