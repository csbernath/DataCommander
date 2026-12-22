using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Append(scoped ReadOnlySpan<char> value)
    {
        var length = value.Length;
        if (_position + length < _buffer.Length)
        {
            var destination = _buffer.Slice(_position);
            value.CopyTo(destination);
            _position += length;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Append(char value)
    {
        if (_position + 1 < _buffer.Length)
        {
            _buffer[_position] = value;
            ++_position;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Append(char value, int repeatCount)
    {
        if (_position + repeatCount < _buffer.Length)
        {
            for (var index = 0; index < repeatCount; ++index)
            {
                _buffer[_position] = value;
                ++_position;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Append(long value)
    {
        Span<char> valueBuffer = stackalloc char[20];
        var succeeded = value.TryFormat(valueBuffer, out var charsWritten);
        if (succeeded && _position + charsWritten < _buffer.Length)
        {
            valueBuffer[..charsWritten].CopyTo(_buffer.Slice(_position));
            _position += charsWritten;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<char> AsSpan() => _buffer.Slice(0, _position);

    private string DebuggerDisplay => AsSpan().ToString();
}