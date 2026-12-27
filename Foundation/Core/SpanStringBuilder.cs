using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Foundation.Core;

[DebuggerDisplay("{DebuggerDisplay,nq}")]
public ref struct SpanStringBuilder
{
    private readonly Span<char> _buffer;
    private int _position;

    public SpanStringBuilder(Span<char> buffer)
    {
        _buffer = buffer;
        _position = 0;
    }

    public int Length => _position;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend<T>(T value, ReadOnlySpan<char> format, IFormatProvider? provider) where T : ISpanFormattable
    {
        var destination = _buffer[_position..];
        var succeeded = value.TryFormat(destination, out var charsWritten, format, provider);
        if (succeeded)
            _position += charsWritten;
        return succeeded;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend<T>(T value) where T : ISpanFormattable => TryAppend(value, default, null);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(scoped ReadOnlySpan<char> value)
    {
        var destination = _buffer[_position..];
        var succeeded = value.TryCopyTo(destination);
        if (succeeded)
            _position += value.Length;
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
        else if (_position + repeatCount <= _buffer.Length)
        {
            for (var index = 0; index < repeatCount; ++index)
            {
                _buffer[_position] = value;
                ++_position;
            }

            succeeded = true;
        }
        else
            succeeded = false;

        return succeeded;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<char> AsSpan() => _buffer[.._position];

    private string DebuggerDisplay => AsSpan().ToString();
}