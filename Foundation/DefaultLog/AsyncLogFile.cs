using System;
using System.Buffers;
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
        if (!_queue.IsEmpty)
        {
            var entered = _semaphore.Wait(0);
            if (entered)
            {
                if (!_queue.IsEmpty)
                {
                    Span<byte> buffer = stackalloc byte[512];

                    while (_queue.TryDequeue(out var logEntry))
                    {
                        var length = GetApproximateLength(logEntry);

                        switch (length)
                        {
                            case <= 256:
                                FormatAndWrite(logEntry, buffer);
                                break;
                            case <= 65535:
                            {
                                var pooledBuffer = ArrayPool<byte>.Shared.Rent(length);
                                try
                                {
                                    FormatAndWrite(logEntry, pooledBuffer);
                                }
                                finally
                                {
                                    ArrayPool<byte>.Shared.Return(pooledBuffer);
                                }

                                break;
                            }
                            default:
                            {
                                var text = formatter.Format(logEntry);
                                _logFile.Write(logEntry.CreationTime, text);
                                break;
                            }
                        }
                    }
                }

                _semaphore.Release();
            }
        }
    }

    private static int GetApproximateLength(LogEntry logEntry)
    {
        var length =
            (logEntry.LogName?.Length ?? 0) +
            (logEntry.ThreadName?.Length ?? 0) +
            (logEntry.HostName?.Length ?? 0) +
            (logEntry.UserName?.Length ?? 0) +
            logEntry.Message.Length;
        return length;
    }

    private void FormatAndWrite(LogEntry logEntry, Span<byte> buffer)
    {
        var succeeded = formatter.TryFormat(logEntry, buffer, out var bytesWritten);
        Assert.IsTrue(succeeded);
        var bytes = buffer[..bytesWritten];
        _logFile.Write(logEntry.CreationTime, bytes);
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