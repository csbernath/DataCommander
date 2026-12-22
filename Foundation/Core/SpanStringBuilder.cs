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

    public int Length => _position;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(scoped ReadOnlySpan<char> value)
    {
        var length = value.Length;
        bool succeeded;
        if (_position + length < _buffer.Length)
        {
            var destination = _buffer[_position..];
            value.CopyTo(destination);
            _position += length;
            succeeded = true;
        }
        else
            succeeded = false;

        return succeeded;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(char value)
    {
        bool succeeded;
        if (_position + 1 < _buffer.Length)
        {
            _buffer[_position] = value;
            ++_position;
            succeeded = true;
        }
        else
            succeeded = false;

        return succeeded;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(char value, int repeatCount)
    {
        bool succeeded;
        if (_position + repeatCount < _buffer.Length)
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
    public bool TryAppend(short value) => TryAppend(value, 6);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(int value) => TryAppend(value, 10);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAppend(long value) => TryAppend(value, 20);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<char> AsSpan() => _buffer[.._position];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool TryAppend<T>(T value, int maxCharCount) where T : ISpanFormattable
    {
        Span<char> valueBuffer = stackalloc char[maxCharCount];
        var succeeded = value.TryFormat(valueBuffer, out var charsWritten, default, null);
        if (succeeded && _position + charsWritten < _buffer.Length)
        {
            valueBuffer[..charsWritten].CopyTo(_buffer[_position..]);
            _position += charsWritten;
            succeeded = true;
        }
        else
            succeeded = false;

        return succeeded;
    }

    private string DebuggerDisplay => AsSpan().ToString();
}