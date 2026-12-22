using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;
using Foundation.Assertions;
using Foundation.Log;

namespace Foundation.DefaultLog;

internal sealed class AsyncLogFile(
    string path,
    Encoding encoding,
    int bufferSize,
    TimeSpan timerPeriod,
    ILogFormatter formatter,
    FileAttributes fileAttributes,
    DateTimeKind dateTimeKind)
    : ILogFile
{
    private readonly LogFile _logFile = new(path, encoding, bufferSize, true, formatter, fileAttributes, dateTimeKind);
    private readonly ConcurrentQueue<LogEntry> _queue = new();
    private readonly SemaphoreSlim _semaphore = new(1);    
    private Timer? _timer;

    string? ILogFile.FileName => _logFile.FileName;

    void ILogFile.Open()
    {
        Assert.IsTrue(_timer == null);

        _timer = new Timer(TimerCallback, null, timerPeriod, timerPeriod);
    }

    public void Write(LogEntry entry) => _queue.Enqueue(entry);

    public void Flush()
    {
        var entered = _semaphore.Wait(0);
        if (entered)
        {
            Span<char> charBuffer = stackalloc char[256];
            Span<byte> byteBuffer = stackalloc byte[512];            
            
            while (_queue.TryDequeue(out var logEntry))
            {
                if (logEntry.Message.Length <= 128)
                {
                    var succeeded = formatter.TryFormat(logEntry, charBuffer, out var charsWritten);
                    Assert.IsTrue(succeeded);
                    var chars = charBuffer.Slice(0, charsWritten);
                    succeeded = _logFile.Encoding.TryGetBytes(chars, byteBuffer, out var bytesWritten);
                    Assert.IsTrue(succeeded);
                    var bytes = byteBuffer.Slice(0, bytesWritten);
                    _logFile.Write(logEntry.CreationTime, bytes);
                }
                else
                {
                    var text = formatter.Format(logEntry);
                    _logFile.Write(logEntry.CreationTime, text);                    
                }
            }
            _semaphore.Release();            
        }
    }

    public void Close()
    {
        if (_timer != null)
        {
            _timer.Dispose();
            _timer = null;
        }

        Flush();

        _logFile.Close();
    }

    private void TimerCallback(object? state)
    {
        var thread = Thread.CurrentThread;
        thread.Priority = ThreadPriority.Lowest;

        Flush();
    }

    void IDisposable.Dispose() => Close();
}