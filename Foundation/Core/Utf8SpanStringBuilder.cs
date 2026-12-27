using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Foundation.Core;

[DebuggerDisplay("{DebuggerDisplay,nq}")]
public ref struct Utf8SpanStringBuilder
{
    private readonly Span<byte> _buffer;
    private int _position;

    public Utf8SpanStringBuilder(Span<byte> buffer)
    {
        _buffer = buffer;
        _position = 0;
    }

    public int Length => _position;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend<T>(T value, ReadOnlySpan<char> format, IFormatProvider? provider) where T : IUtf8SpanFormattable
    {
        var destination = _buffer[_position..];
        var succeeded = value.TryFormat(destination, out var bytesWritten, format, provider);
        if (succeeded)
            _position += bytesWritten;
        return succeeded;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend<T>(T value) where T : IUtf8SpanFormattable => TryAppend(value, default, null);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(scoped ReadOnlySpan<char> value)
    {
        var destination = _buffer[_position..];
        var succeeded = Encoding.UTF8.TryGetBytes(value, destination, out var bytesWritten);
        if (succeeded)
            _position += bytesWritten;
        return succeeded;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppendLine() => TryAppend(Environment.NewLine);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(char value, int repeatCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(repeatCount);
        bool succeeded;

        if (repeatCount == 0)
            succeeded = true;
        else
        {
            char[] charArray = [value];
            var byteCount = Encoding.UTF8.GetByteCount(charArray) * repeatCount;

            if (_position + byteCount <= _buffer.Length)
            {
                var bytes = _buffer[_position..];
                succeeded = Encoding.UTF8.TryGetBytes(charArray, bytes, out var bytesWritten);
                if (succeeded)
                {
                    _position += bytesWritten;
                    bytes = bytes[..bytesWritten];

                    for (var i = 1; i < repeatCount; ++i)
                    {
                        bytes.CopyTo(_buffer[_position..]);
                        _position += bytesWritten;
                    }
                }
            }
            else
                succeeded = false;
        }

        return succeeded;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<byte> AsSpan() => _buffer[.._position];

    private string DebuggerDisplay
    {
        get
        {
            var bytes = AsSpan();
            return Encoding.UTF8.GetString(bytes);
        }
    }
}