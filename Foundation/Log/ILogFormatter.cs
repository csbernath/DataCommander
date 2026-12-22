using System;

namespace Foundation.Log;

public interface ILogFormatter
{
    string? Begin();
    string Format(LogEntry entry);
    bool TryFormat(LogEntry entry, Span<char> destination, out int charsWritten);
    string? End();
}