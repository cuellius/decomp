using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Unicode;
using Microsoft.Win32.SafeHandles;
using Decomp.Core.IO;

namespace Decomp.Core.DataStructures;

public sealed class Utf8StringBuilder : IBufferWriter<byte>, IDisposable
{
    private const int ChunkSize = 65536;

    private readonly List<(byte[] Buffer, int Count)> _completedChunks = [];
    private byte[] _current = ArrayPool<byte>.Shared.Rent(ChunkSize);
    private int _offset;

    public long Length { get; private set; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureCapacity(int required)
    {
        if (_current.Length - _offset >= required)
            return;

        FlushCurrentChunk(Math.Max(ChunkSize, required));
    }

    private void FlushCurrentChunk(int nextSize)
    {
        if (_offset > 0)
            _completedChunks.Add((_current, _offset));
        else
            ArrayPool<byte>.Shared.Return(_current);

        _current = ArrayPool<byte>.Shared.Rent(nextSize);
        _offset = 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Utf8StringBuilder Append(byte asciiByte)
    {
        EnsureCapacity(1);
        _current[_offset++] = asciiByte;
        Length++;
        return this;
    }

    public Utf8StringBuilder Append(ReadOnlySpan<byte> utf8Bytes)
    {
        if (utf8Bytes.IsEmpty) return this;

        if (utf8Bytes.Length <= ChunkSize)
        {
            EnsureCapacity(utf8Bytes.Length);
            utf8Bytes.CopyTo(_current.AsSpan(_offset));
            _offset += utf8Bytes.Length;
            Length += utf8Bytes.Length;
            return this;
        }

        while (!utf8Bytes.IsEmpty)
        {
            if (_offset == _current.Length)
                FlushCurrentChunk(ChunkSize);

            var toCopy = Math.Min(utf8Bytes.Length, _current.Length - _offset);
            utf8Bytes[..toCopy].CopyTo(_current.AsSpan(_offset));
            _offset += toCopy;
            Length += toCopy;
            utf8Bytes = utf8Bytes[toCopy..];
        }

        return this;
    }

    public Utf8StringBuilder Append(ReadOnlySpan<char> chars)
    {
        if (chars.IsEmpty) return this;

        var maxBytes = Encoding.UTF8.GetMaxByteCount(chars.Length);
        if (maxBytes <= ChunkSize)
        {
            EnsureCapacity(maxBytes);
            var written = Encoding.UTF8.GetBytes(chars, _current.AsSpan(_offset));
            _offset += written;
            Length += written;
            return this;
        }

        // For very long strings, we encode by parts
        var encoder = Encoding.UTF8.GetEncoder();
        var completed = false;
        while (!completed)
        {
            if (_current.Length - _offset < 4)
                FlushCurrentChunk(ChunkSize);

            encoder.Convert(chars, _current.AsSpan(_offset), flush: chars.Length <= (_current.Length - _offset) / 3, 
                out var charsUsed, out var bytesWritten, out completed);
            chars = chars[charsUsed..];
            _offset += bytesWritten;
            Length += bytesWritten;
        }

        return this;
    }

    public Utf8StringBuilder AppendLine() => Append((byte)'\n');

    public Utf8StringBuilder AppendLine(ReadOnlySpan<byte> utf8Bytes) =>
        Append(utf8Bytes).Append((byte)'\n');

    /* fast integer printing
       References: 
       1) Yilin Liu, cp-library, 
          URL: https://github.com/icekylinx/cp-library (MIT license) * /
       2) Paul Khuong, How to print integers really fast (with Open Source AppNexus code!) 
          URL: https://pvk.ca/Blog/2017/12/22/appnexus-common-framework-its-out-also-how-to-print-integers-faster/
    */

    private static readonly int[] DigitsTable = CreateDigitsTable();

    private static int[] CreateDigitsTable()
    {
        var res = new int[10000];
        for (var i = 0; i < 10000; i++)
        {
            int ch0 = '0' + i / 1000,
                ch1 = '0' + i / 100 % 10,
                ch2 = '0' + i / 10 % 10, 
                ch3 = '0' + i % 10;
            res[i] = ch0 | (ch1 << 8) | (ch2 << 16) | (ch3 << 24);
        }
        return res;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Append4Digits(int packed4)
    {
        Unsafe.WriteUnaligned(ref _current[_offset], packed4);
        _offset += 4;
        Length += 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Append8Digits(int high4, int low4)
    {
        // On little-endian systems, the first 4 bytes (high4) go into the lower 32 bits of the ulong,
        // and the second 4 bytes (low4) go into the upper 32 bits
        // (don't forget the (uint)high4 cast to avoid sign-extension!)

        var packed8 = (uint)high4 | ((ulong)(uint)low4 << 32);
        Unsafe.WriteUnaligned(ref _current[_offset], packed8);
        _offset += 8;
        Length += 8;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Append12Digits(int d0, int d1, int d2)
    {
        ref var dst = ref _current[_offset];
        Unsafe.WriteUnaligned(ref dst, (uint)d0 | ((ulong)(uint)d1 << 32));
        Unsafe.WriteUnaligned(ref Unsafe.Add(ref dst, 8), d2);
        _offset += 12;
        Length += 12;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Append16Digits(int d0, int d1, int d2, int d3)
    {
        ref var dst = ref _current[_offset];
        Unsafe.WriteUnaligned(ref dst, (uint)d0 | ((ulong)(uint)d1 << 32));
        Unsafe.WriteUnaligned(ref Unsafe.Add(ref dst, 8), (uint)d2 | ((ulong)(uint)d3 << 32));
        _offset += 16;
        Length += 16;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AppendTrimmed4Digits(int packed4)
    {
        var diff = ((uint)packed4 ^ 0x30303030u) | 0x01000000u;
        var bitShift = BitOperations.TrailingZeroCount(diff) & ~7;

        Unsafe.WriteUnaligned(ref _current[_offset], (uint)packed4 >> bitShift);
        var written = (32 - bitShift) >> 3;
        _offset += written;
        Length += written;
    }

    [SkipLocalsInit]
    public Utf8StringBuilder Append(ulong value)
    {
        EnsureCapacity(20); 
        ref var tableRef = ref MemoryMarshal.GetArrayDataReference(DigitsTable);

        if (value >= 10_000_000_000_000_000UL)
        {
            var (high, low64) = Math.DivRem(value, 100_000_000UL);
            var (highHigh64, highLow64) = Math.DivRem(high, 10000UL);
            var (top, mid) = Math.DivRem((uint)highHigh64, 10000u);
            var (lowHigh, lowLow) = Math.DivRem((uint)low64, 10000u);

            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, top));
            Append16Digits(Unsafe.Add(ref tableRef, mid), Unsafe.Add(ref tableRef, (int)highLow64),
                Unsafe.Add(ref tableRef, lowHigh), Unsafe.Add(ref tableRef, lowLow));
        }
        else if (value >= 1_000_000_000_000UL)
        {
            var (high64, low64) = Math.DivRem(value, 100_000_000UL);
            var (highHigh, highLow) = Math.DivRem((uint)high64, 10000u);
            var (lowHigh, lowLow) = Math.DivRem((uint)low64, 10000u);

            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, highHigh));
            Append12Digits(Unsafe.Add(ref tableRef, highLow), Unsafe.Add(ref tableRef, lowHigh),
                Unsafe.Add(ref tableRef, lowLow));
        }
        else if (value >= 100_000_000UL)
        {
            var (top, low64) = Math.DivRem(value, 100_000_000UL);
            var (lowHigh, lowLow) = Math.DivRem((uint)low64, 10000u);

            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, (int)top));
            Append8Digits(Unsafe.Add(ref tableRef, lowHigh), Unsafe.Add(ref tableRef, lowLow));
        }
        else if (value >= 10000UL)
        {
            var (high, low) = Math.DivRem((uint)value, 10000u);

            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, high));
            Append4Digits(Unsafe.Add(ref tableRef, low));
        }
        else
            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, (int)value));

        return this;
    }

    public Utf8StringBuilder Append(long value)
    {
        if (value < 0)
        {
            Append((byte)'-');
            Append(unchecked((ulong)~value + 1UL));
        }
        else
        {
            Append((ulong)value);
        }
        return this;
    }

    [SkipLocalsInit]
    public Utf8StringBuilder Append(uint value)
    {
        EnsureCapacity(10);
        ref var tableRef = ref MemoryMarshal.GetArrayDataReference(DigitsTable);

        if (value < 10000U)
        {
            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, value));
        }
        else if (value < 100_000_000U)
        {
            var (high, low) = Math.DivRem(value, 10000U);
            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, high));
            Append4Digits(Unsafe.Add(ref tableRef, low));
        }
        else
        {
            var (top, low) = Math.DivRem(value, 100_000_000U);
            var (lowHigh, lowLow) = Math.DivRem(low, 10000U);

            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, top));
            Append8Digits(Unsafe.Add(ref tableRef, lowHigh), Unsafe.Add(ref tableRef, lowLow));
        }

        return this;
    }


    public Utf8StringBuilder Append(int value)
    {
        if (value < 0)
        {
            Append((byte)'-');
            Append(unchecked((uint)~value) + 1U);
        }
        else
        {
            Append((uint)value);
        }

        return this;
    }

    [SkipLocalsInit]
    public Utf8StringBuilder Append(short value)
    {
        EnsureCapacity(7); 
        int x;
        if (value < 0)
        {
            _current[_offset++] = (byte)'-';
            Length++;
            x = -value;
        }
        else
            x = value;

        ref var tableRef = ref MemoryMarshal.GetArrayDataReference(DigitsTable);
        if (x >= 10000)
        {
            var (high, low) = Math.DivRem(x, 10000); // 'high' is within the range 1..3
            _current[_offset++] = (byte)('0' + high);
            Length++;
            Append4Digits(Unsafe.Add(ref tableRef, low));
        }
        else
        {
            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, x));
        }

        return this;
    }

    [SkipLocalsInit]
    public Utf8StringBuilder Append(ushort value)
    {
        EnsureCapacity(6);
        ref var tableRef = ref MemoryMarshal.GetArrayDataReference(DigitsTable);
        if (value >= 10000)
        {
            var (high, low) = Math.DivRem((int)value, 10000); // 'high' is within the range 1..6
            _current[_offset++] = (byte)('0' + high);
            Length++;
            Append4Digits(Unsafe.Add(ref tableRef, low));
        }
        else
        {
            AppendTrimmed4Digits(Unsafe.Add(ref tableRef, value));
        }

        return this;
    }

    [SkipLocalsInit]
    public Utf8StringBuilder AppendNumber(sbyte value)
    {
        EnsureCapacity(5);
        int x;
        if (value < 0)
        {
            _current[_offset++] = (byte)'-';
            Length++;
            x = -value;
        }
        else
        {
            x = value;
        }

        AppendTrimmed4Digits(DigitsTable[x]);
        return this;
    }

    public Utf8StringBuilder AppendNumber(byte value)
    {
        EnsureCapacity(4);
        AppendTrimmed4Digits(DigitsTable[value]);
        return this;
    }

    public Utf8StringBuilder Append(float value)
    {
        EnsureCapacity(24);
        if (!value.TryFormat(_current.AsSpan(_offset), out var written, provider: CultureInfo.InvariantCulture))
            return this;

        _offset += written;
        Length += written;
        return this;
    }

    public Utf8StringBuilder Append(double value)
    {
        EnsureCapacity(32);
        if (!value.TryFormat(_current.AsSpan(_offset), out var written, provider: CultureInfo.InvariantCulture))
            return this;

        _offset += written;
        Length += written;
        return this;
    }

    public Utf8StringBuilder Append(float value, ReadOnlySpan<char> format)
    {
        EnsureCapacity(32);
        if (!value.TryFormat(_current.AsSpan(_offset), out var written, format, CultureInfo.InvariantCulture))
        {
            EnsureCapacity(128);
            if (!value.TryFormat(_current.AsSpan(_offset), out written, format, CultureInfo.InvariantCulture))
                return this;
        }

        _offset += written;
        Length += written;
        return this;
    }

    public Utf8StringBuilder Append(double value, ReadOnlySpan<char> format)
    {
        EnsureCapacity(48);
        if (!value.TryFormat(_current.AsSpan(_offset), out var written, format, CultureInfo.InvariantCulture))
        {
            EnsureCapacity(512);
            if (!value.TryFormat(_current.AsSpan(_offset), out written, format, CultureInfo.InvariantCulture))
                return this;
        }

        _offset += written;
        Length += written;
        return this;
    }

    public Span<byte> GetSpan(int sizeHint = 0)
    {
        var required = Math.Max(sizeHint, 1);
        EnsureCapacity(required);
        return _current.AsSpan(_offset);
    }

    public Memory<byte> GetMemory(int sizeHint = 0)
    {
        var required = Math.Max(sizeHint, 1);
        EnsureCapacity(required);
        return _current.AsMemory(_offset);
    }

    public void Advance(int count)
    {
        if (count < 0 || _offset + count > _current.Length)
            throw new ArgumentOutOfRangeException(nameof(count));

        _offset += count;
        Length += count;
    }

    public Utf8StringBuilder AppendFormatted(
        [InterpolatedStringHandlerArgument("")] ref Utf8.TryWriteInterpolatedStringHandler handler)
    {
        return this;
    }

    public void WriteTo(SafeFileHandle handle)
    {
        long fileOffset = 0;
        foreach (var (buffer, count) in _completedChunks)
        {
            RandomAccess.Write(handle, buffer.AsSpan(0, count), fileOffset);
            fileOffset += count;
        }

        if (_offset > 0)
            RandomAccess.Write(handle, _current.AsSpan(0, _offset), fileOffset);
    }

    public byte[] ToArray()
    {
        var result = new byte[Length];
        var pos = 0;
        foreach (var (buffer, count) in _completedChunks)
        {
            buffer.AsSpan(0, count).CopyTo(result.AsSpan(pos));
            pos += count;
        }

        if (_offset > 0)
            _current.AsSpan(0, _offset).CopyTo(result.AsSpan(pos));

        return result;
    }

    public override string ToString() => Encoding.UTF8.GetString(ToArray());

    public void Dispose()
    {
        foreach (var (buffer, _) in _completedChunks)
            ArrayPool<byte>.Shared.Return(buffer);
        _completedChunks.Clear();

        if (_current is null) 
            return;

        ArrayPool<byte>.Shared.Return(_current);
        _current = null!;
    }

    public Utf8StringBuilder AppendReplaced(ReadOnlySpan<byte> utf8, byte oldByte, byte newByte)
    {
        if (utf8.IsEmpty)
            return this;

        var dest = GetSpan(utf8.Length);
        utf8.CopyTo(dest);
        dest[..utf8.Length].Replace(oldByte, newByte);
        Advance(utf8.Length);
        return this;
    }

    public Utf8StringBuilder AppendFormat(string format, params object[] args) =>
        Append(string.Format(CultureInfo.InvariantCulture, format, args).AsSpan());

    [InterpolatedStringHandler]
#pragma warning disable CA1034
    public readonly ref struct Utf8InterpolatedStringHandler
#pragma warning restore CA1034
    {
        private readonly Utf8StringBuilder _builder;

        internal Utf8InterpolatedStringHandler(int literalLength, int formattedCount, Utf8StringBuilder builder)
        {
            _builder = builder;
            if (literalLength > 0)
                _builder.EnsureCapacity(Math.Min(literalLength, ChunkSize));
        }

        internal Utf8InterpolatedStringHandler(int literalLength, int formattedCount, Utf8FileWriter writer)
            : this(literalLength, formattedCount, writer.Builder)
        {
        }

        public void AppendLiteral(string value) => _builder.Append(value.AsSpan());

        public void AppendFormatted(ReadOnlySpan<byte> value) => _builder.Append(value);
        public void AppendFormatted(ReadOnlySpan<char> value) => _builder.Append(value);
        public void AppendFormatted(string value) { if (value is not null) _builder.Append(value.AsSpan()); }

        public void AppendFormatted(int value) => _builder.Append(value);
        public void AppendFormatted(uint value) => _builder.Append(value);
        public void AppendFormatted(long value) => _builder.Append(value);
        public void AppendFormatted(ulong value) => _builder.Append(value);
        public void AppendFormatted(short value) => _builder.Append(value);
        public void AppendFormatted(ushort value) => _builder.Append(value);
        public void AppendFormatted(sbyte value) => _builder.Append(value);
        public void AppendFormatted(float value) => _builder.Append(value);
        public void AppendFormatted(double value) => _builder.Append(value);

        public void AppendFormatted<T>(T value, string format = null) where T : IUtf8SpanFormattable
        {
            var span = _builder.GetSpan(64);
            if (value.TryFormat(span, out var written, format, CultureInfo.InvariantCulture))
                _builder.Advance(written);
            else
            {
                span = _builder.GetSpan(256);
                if (value.TryFormat(span, out written, format, CultureInfo.InvariantCulture))
                    _builder.Advance(written);
            }
        }

        [SkipLocalsInit]
        public void AppendFormatted<T>(T value, int alignment, string format = null)
        {
            if (value is IUtf8SpanFormattable formattable)
            {
                Span<byte> temp = stackalloc byte[128];
                if (formattable.TryFormat(temp, out var written, format, CultureInfo.InvariantCulture))
                {
                    WriteAlignedUtf8(_builder, temp[..written], alignment);
                    return;
                }
            }

            var str = value?.ToString() ?? string.Empty;
            var maxBytes = Encoding.UTF8.GetMaxByteCount(str.Length);
            var strBytes = maxBytes <= 256 ? stackalloc byte[maxBytes] : new byte[maxBytes];
            var len = Encoding.UTF8.GetBytes(str, strBytes);
            WriteAlignedUtf8(_builder, strBytes[..len], alignment);
        }

        private static void WriteAlignedUtf8(Utf8StringBuilder builder, ReadOnlySpan<byte> utf8, int alignment)
        {
            var pad = Math.Abs(alignment) - utf8.Length;
            if (alignment > 0 && pad > 0)
            {
                var span = builder.GetSpan(pad);
                span[..pad].Fill((byte)' ');
                builder.Advance(pad);
            }

            builder.Append(utf8);

            if (alignment < 0 && pad > 0)
            {
                var span = builder.GetSpan(pad);
                span[..pad].Fill((byte)' ');
                builder.Advance(pad);
            }
        }
    }
}