using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Text;

namespace Decomp.Core.IO;

public sealed class TokenizingFileReader : FileReaderBase
{
    private int _position;
    public ReadOnlySpan<byte> Data() => Buffer.AsSpan(_position, Length - _position);

    private TokenizingFileReader()
    {
    }

    public TokenizingFileReader(string path)
    {
        using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.SequentialScan);
        Length = checked((int)RandomAccess.GetLength(handle));

        Buffer = ArrayPool<byte>.Shared.Rent(Length + 32);
        RandomAccess.Read(handle, Buffer.AsSpan(0, Length), 0);
        Buffer.AsSpan(Length, 32).Clear();

        SkipUtf8Bom();
    }

    public static TokenizingFileReader FromBytes(ReadOnlySpan<byte> bytes)
    {
        var reader = new TokenizingFileReader
        {
            _position = 0,
            Length = bytes.Length,
            Buffer = ArrayPool<byte>.Shared.Rent(bytes.Length + 32)
        };

        bytes.CopyTo(reader.Buffer);
        reader.Buffer.AsSpan(bytes.Length, 32).Clear();
        reader.SkipUtf8Bom();
        return reader;
    }

    private void SkipUtf8Bom()
    {
        if (Length >= 3 && Buffer is [0xEF, 0xBB, 0xBF, ..])
            _position = 3;
    }
    
    [SkipLocalsInit]
    public bool ReadLine(out ReadOnlySpan<byte> line)
    {
        var span = Data();
        if (span.IsEmpty)
        {
            line = default;
            return false;
        }

        var idxOfNewline = span.IndexOfAny((byte)'\r', (byte)'\n');
        if (idxOfNewline >= 0)
        {
            line = span[..idxOfNewline];

            var matchedChar = span[idxOfNewline];
            _position += idxOfNewline + 1;

            if (matchedChar == '\r' && _position < Length && Buffer[_position] == '\n')
                _position++;

            return true;
        }

        _position = Length;
        line = span;
        return true;
    }

    public bool ReadLine(out byte[] line)
    {
        if (!ReadLine(out ReadOnlySpan<byte> result))
        {
            line = [];
            return false;
        }

        line = result.ToArray();
        return true;
    }

    public bool ReadLine(out string line)
    {
        if (!ReadLine(out ReadOnlySpan<byte> result))
        {
            line = string.Empty;
            return false;
        }

        line = Encoding.UTF8.GetString(result);
        return true;
    }

    [Obsolete("Consider ReadLine(out ReadOnlySpan<byte> line)")]
    public string ReadLine() => ReadLine(out string line) ? line : null;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsSpace(byte b) =>
        b is (byte)' ' or (byte)'\t' or (byte)'\n' or (byte)'\r' or (byte)'\f' or (byte)'\v';

    private static readonly SearchValues<byte> SpaceBytes = SearchValues.Create(" \t\n\r\f\v"u8);

    [SkipLocalsInit]
    public bool ReadLexem(out ReadOnlySpan<byte> lexem)
    {
        int pos = _position, len = Length;

        if (pos >= len)
        {
            lexem = default;
            return false;
        }

        var remaining = Buffer.AsSpan(pos, len - pos);
        var nonSpaceIdx = remaining.IndexOfAnyExcept(SpaceBytes);
        if (nonSpaceIdx < 0)
        {
            _position = len;
            lexem = default;
            return false;
        }

        pos += nonSpaceIdx;
        var tokenSpan = Buffer.AsSpan(pos, len - pos);
        var spaceIdx = tokenSpan.IndexOfAny(SpaceBytes);

        if (spaceIdx >= 0)
        {
            lexem = tokenSpan[..spaceIdx];
            _position = pos + spaceIdx;
        }
        else
        {
            lexem = tokenSpan;
            _position = len;
        }

        return true;
    }


    public bool ReadLexem(out byte[] lexem)
    {
        if (!ReadLexem(out ReadOnlySpan<byte> result))
        {
            lexem = [];
            return false;
        }

        lexem = result.ToArray();
        return true;
    }

    public bool ReadLexem(out string lexem)
    {
        if (!ReadLexem(out ReadOnlySpan<byte> result))
        {
            lexem = string.Empty;
            return false;
        }

        lexem = Encoding.UTF8.GetString(result);
        return true;
    }

    [Obsolete("Consider ReadLexem(out ReadOnlySpan<byte> lexem)")]
    public string ReadLexem() => ReadLexem(out string lexem) ? lexem : null;

    public double ReadDouble() => ReadLexem(out ReadOnlySpan<byte> lexem) 
        && double.TryParse(lexem, CultureInfo.InvariantCulture, out var d) ? d : 0;

    /* Integer parsing inspired by:
       1) Wojciech Muła, SWAR check if all chars are digits, 
          URL: http://0x80.pl/notesen/2016-12-21-swar-digits-validate.html (2-clause BSD license)
       2) Wojciech Muła, Parsing series of integers with SIMD, 
          URL: http://0x80.pl/notesen/2018-04-19-simd-parsing-int-sequences.html (2-clause BSD license)
       3) Yilin Liu, cp-library, 
          URL: https://github.com/icekylinx/cp-library (MIT license)
       4) Shangtong Wu, lc-opt: fast solutions to Library Checker problems,
          URL: https://github.com/7ue9ueue/lc-opt (MIT license) */

    private static ReadOnlySpan<ulong> Pow10 =>
    [
        1UL,
        10UL,
        100UL,
        1_000UL,
        10_000UL,
        100_000UL,
        1_000_000UL,
        10_000_000UL,
        100_000_000UL,
        1_000_000_000UL,
        10_000_000_000UL,
        100_000_000_000UL,
        1_000_000_000_000UL,
        10_000_000_000_000UL,
        100_000_000_000_000UL,
        1_000_000_000_000_000UL,
        10_000_000_000_000_000UL,
        100_000_000_000_000_000UL,
        1_000_000_000_000_000_000UL,
        10_000_000_000_000_000_000UL
    ];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    private static uint Parse8Digits(ulong v)
    {
        v = (v * 10 + (v >> 8)) & 0x00FF00FF00FF00FFUL;
        v = (v * 100 + (v >> 16)) & 0x0000FFFF0000FFFFUL;
        v = (v * 10000 + (v >> 32)) & 0x00000000FFFFFFFFUL;
        return (uint)v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    public int ReadInt32()
    {
        ref var rawReference = ref MemoryMarshal.GetReference(Buffer);
        int pos = _position, len = Length;

        while (pos < len && IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        if (pos >= len)
        {
            _position = len;
            return 0;
        }

        var negative = false;
        switch (Unsafe.Add(ref rawReference, pos))
        {
            case (byte)'+':
                pos++;
                break;
            case (byte)'-':
                pos++;
                negative = true;
                break;
        }

        var value = ReadUInt32Core(ref rawReference, ref pos, len);
        _position = pos;
        return negative ? -(int)value : (int)value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    public uint ReadUInt32()
    {
        ref var rawReference = ref MemoryMarshal.GetReference(Buffer);
        int pos = _position, len = Length;

        while (pos < len && IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        if (pos >= len)
        {
            _position = len;
            return 0;
        }

        if (Unsafe.Add(ref rawReference, pos) == (byte)'+')
            pos++;

        var value = ReadUInt32Core(ref rawReference, ref pos, len);
        _position = pos;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    private static uint ReadUInt32Core(ref byte baseRef, ref int pos, int len)
    {
        var v = Unsafe.ReadUnaligned<ulong>(ref Unsafe.Add(ref baseRef, pos)) ^ 0x3030303030303030UL;
        var nonDigits = ((v + 0x7676767676767676UL) | v) & 0x8080808080808080UL;

        if (nonDigits != 0)
        {
            var n = BitOperations.TrailingZeroCount(nonDigits) >> 3;
            var shortValue = n != 0 ? Parse8Digits(v << ((8 - n) << 3)) : 0;
            pos += n;

            while (pos < len && !IsSpace(Unsafe.Add(ref baseRef, pos)))
                pos++;

            return shortValue;
        }

        var value = Parse8Digits(v);
        pos += 8;

        while (pos < len && !IsSpace(Unsafe.Add(ref baseRef, pos)))
        {
            value = 10 * value + (uint)(Unsafe.Add(ref baseRef, pos) & 15);
            pos++;
        }

        return value;
    }

    private static readonly Vector128<byte> AsciiZero128 = Vector128.Create((byte)'0');
    private static readonly Vector128<sbyte> ScaleTen128 = Vector128.Create((short)0x010A).AsSByte();
    private static readonly Vector128<short> ScaleHundred128 = Vector128.Create(0x00010064).AsInt16();
    private static readonly Vector128<uint> ScaleTenThousands128 = Vector128.Create(10000u, 1u, 10000u, 1u);

    /*private static readonly byte[] ShuffleMasks = CreateShuffleMasks();
    private static byte[] CreateShuffleMasks()
    {
        var res = new byte[17 * 16];
        for (var i = 0; i <= 16; i++)
            for (var j = 0; j < 16; j++)
                res[i * 16 + j] = i + j < 16 ? (byte)0x80 : (byte)(i + j - 16);
        return res;
    }*/
    private static ReadOnlySpan<byte> ShuffleMasks =>
    [
        128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128,
        128, 128, 128, 128, 128, 128, 128, 128, 128, 0, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128,
        128, 0, 1, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 0, 1, 2, 128, 128, 128, 128, 128,
        128, 128, 128, 128, 128, 128, 128, 0, 1, 2, 3, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 0, 1, 2,
        3, 4, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 0, 1, 2, 3, 4, 5, 128, 128, 128, 128, 128, 128, 128,
        128, 128, 0, 1, 2, 3, 4, 5, 6, 128, 128, 128, 128, 128, 128, 128, 128, 0, 1, 2, 3, 4, 5, 6, 7, 128, 128, 128,
        128, 128, 128, 128, 0, 1, 2, 3, 4, 5, 6, 7, 8, 128, 128, 128, 128, 128, 128, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 128,
        128, 128, 128, 128, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 128, 128, 128, 128, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11,
        128, 128, 128, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 128, 128, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13,
        128, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15
    ];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    private static ulong Parse16Digits(Vector128<byte> digitChunk)
    {
        var step1 = Ssse3.MultiplyAddAdjacent(digitChunk, ScaleTen128); // (byte0 * 10) + (byte1 * 1) -> 8 x short
        var step2 = Sse2.MultiplyAddAdjacent(step1, ScaleHundred128); // (val0 * 100) + (val1 * 1) -> 4 x int
        var product = Sse2.Multiply(step2.AsUInt32(), ScaleTenThousands128); // Even 32-bit lanes * 10000 -> 2 x ulong
        var oddValues = Sse2.ShiftRightLogical(step2.AsUInt64(), 32); // Shift odd 32-bit lanes to the right by 32 bits
        var result = Sse2.Add(product, oddValues);
        ulong upper8 = result.GetElement(0), lower8 = result.GetElement(1);
        return upper8 * 100_000_000UL + lower8;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    private static ulong ReadUInt64Core(ref byte rawReference, ref int pos, int len)
    {
        ulong value;

        if (Ssse3.IsSupported)
        {
            var chunk = Vector128.LoadUnsafe(ref rawReference, (nuint)pos);
            var diff = Sse2.Subtract(chunk, AsciiZero128);

            var gtNine = Sse2.CompareGreaterThan(diff.AsSByte(), Vector128.Create((sbyte)9)).AsByte();
            var mask = (uint)Sse2.MoveMask(Sse2.Or(diff, gtNine));

            if (mask == 0)
            {
                value = Parse16Digits(diff);
                pos += 16;
            }
            else
            {
                var numDigits = BitOperations.TrailingZeroCount(mask);
                var shuffleMask = Vector128.LoadUnsafe(
                    ref MemoryMarshal.GetReference(ShuffleMasks),
                    (nuint)numDigits * 16);

                diff = Ssse3.Shuffle(diff, shuffleMask);
                value = Parse16Digits(diff);

                pos += numDigits;
                while (pos < len && !IsSpace(Unsafe.Add(ref rawReference, pos)))
                    pos++;

                return value;
            }
        }
        else
        {
            var v1 = Unsafe.ReadUnaligned<ulong>(ref Unsafe.Add(ref rawReference, pos)) ^ 0x3030303030303030UL;
            var nd1 = ((v1 + 0x7676767676767676UL) | v1) & 0x8080808080808080UL;

            if (nd1 != 0)
            {
                var n = BitOperations.TrailingZeroCount(nd1) >> 3;
                ulong shortValue = n != 0 ? Parse8Digits(v1 << ((8 - n) << 3)) : 0;
                pos += n;

                while (pos < len && !IsSpace(Unsafe.Add(ref rawReference, pos)))
                    pos++;

                return shortValue;
            }

            value = Parse8Digits(v1);
            pos += 8;

            var v2 = Unsafe.ReadUnaligned<ulong>(ref Unsafe.Add(ref rawReference, pos)) ^ 0x3030303030303030UL;
            var nd2 = ((v2 + 0x7676767676767676UL) | v2) & 0x8080808080808080UL;

            if (nd2 != 0)
            {
                var n = BitOperations.TrailingZeroCount(nd2) >> 3;
                if (n != 0)
                {
                    value = value * Pow10[n] + Parse8Digits(v2 << ((8 - n) << 3));
                    pos += n;
                }

                while (pos < len && !IsSpace(Unsafe.Add(ref rawReference, pos)))
                    pos++;

                return value;
            }

            value = value * 100_000_000UL + Parse8Digits(v2);
            pos += 8;
        }

        // Tail for numbers > 16 digits (17--20 characters)
        while (pos < len && !IsSpace(Unsafe.Add(ref rawReference, pos)))
        {
            value = 10 * value + (uint)(Unsafe.Add(ref rawReference, pos) & 15);
            pos++;
        }

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    public long ReadInt64()
    {
        ref var rawReference = ref MemoryMarshal.GetReference(Buffer);
        int pos = _position, len = Length;

        while (pos < len && IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        if (pos >= len)
        {
            _position = len;
            return 0;
        }

        var negative = false;
        switch (Unsafe.Add(ref rawReference, pos))
        {
            case (byte)'+':
                pos++;
                break;
            case (byte)'-':
                pos++;
                negative = true;
                break;
        }

        var value = ReadUInt64Core(ref rawReference, ref pos, len);
        _position = pos;
        return negative ? -(long)value : (long)value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    public ulong ReadUInt64()
    {
        ref var rawReference = ref MemoryMarshal.GetReference(Buffer);
        int pos = _position, len = Length;

        while (pos < len && IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        if (pos >= len)
        {
            _position = len;
            return 0;
        }

        if (Unsafe.Add(ref rawReference, pos) == (byte)'+')
            pos++;

        var value = ReadUInt64Core(ref rawReference, ref pos, len);
        _position = pos;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    public (ulong First, ulong Second) ReadUInt64Pair()
    {
        if (!Avx2.IsSupported)
            return (ReadUInt64(), ReadUInt64());

        ref var rawReference = ref MemoryMarshal.GetReference(Buffer);
        int pos = _position, end = Length;

        while (pos < end && IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        if (pos >= end)
        {
            _position = end;
            return (0, 0);
        }

        if (Unsafe.Add(ref rawReference, pos) == (byte)'+')
            pos++;

        int start1 = pos, len1 = ScanDigitCount(ref rawReference, pos, end);
        pos += len1;

        while (pos < end && !IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        while (pos < end && IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        if (pos >= end)
        {
            _position = start1;
            return (ReadUInt64(), 0);
        }

        if (Unsafe.Add(ref rawReference, pos) == (byte)'+')
            pos++;

        int start2 = pos, len2 = ScanDigitCount(ref rawReference, pos, end);
        pos += len2;

        while (pos < end && !IsSpace(Unsafe.Add(ref rawReference, pos)))
            pos++;

        _position = pos;

        if (len1 == 1 && len2 == 1)
            return ((uint)(Unsafe.Add(ref rawReference, start1) - (byte)'0'),
                    (uint)(Unsafe.Add(ref rawReference, start2) - (byte)'0'));

        var v1 = Vector128.LoadUnsafe(ref rawReference, (nuint)start1);
        var v2 = Vector128.LoadUnsafe(ref rawReference, (nuint)start2);
        var combined = Vector256.Create(v1, v2);

        ref var shuffleBase = ref MemoryMarshal.GetReference(ShuffleMasks);
        var mask1 = len1 >= 16
            ? Vector128.Create((byte)0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15)
            : Vector128.LoadUnsafe(ref shuffleBase, (nuint)len1 * 16);
        var mask2 = len2 >= 16
            ? Vector128.Create((byte)0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15)
            : Vector128.LoadUnsafe(ref shuffleBase, (nuint)len2 * 16);

        var digits = Avx2.And(Avx2.Shuffle(combined, Vector256.Create(mask1, mask2)), Vector256.Create((byte)0x0F));

        var w16 = Avx2.MultiplyAddAdjacent(digits, Vector256.Create((short)0x010A).AsSByte());
        var w32 = Avx2.MultiplyAddAdjacent(w16, Vector256.Create(0x0001_0064).AsInt16());
        var p16 = Avx2.PackUnsignedSaturate(w32, w32);
        var w64 = Avx2.MultiplyAddAdjacent(p16.AsInt16(), Vector256.Create(0x0001_2710).AsInt16());
        var values = Avx2.Add(
            Avx2.Multiply(w64.AsUInt32(), Vector256.Create(100_000_000u)),
            Avx2.ShiftRightLogical(w64.AsUInt64(), 32));

        ulong res1 = values.GetElement(0), res2 = values.GetElement(2);

        if (len1 > 16)
            res1 = AppendTrailingDigitsSwar(res1, ref Unsafe.Add(ref rawReference, start1 + 16), (uint)(len1 - 16));
        if (len2 > 16)
            res2 = AppendTrailingDigitsSwar(res2, ref Unsafe.Add(ref rawReference, start2 + 16), (uint)(len2 - 16));

        return (res1, res2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    private static int ScanDigitCount(ref byte rawReference, int pos, int end)
    {
        var chunk = Vector128.LoadUnsafe(ref rawReference, (nuint)pos);
        var diff = Sse2.Subtract(chunk, AsciiZero128);
        var gtNine = Sse2.CompareGreaterThan(diff.AsSByte(), Vector128.Create((sbyte)9)).AsByte();
        var mask = (uint)Sse2.MoveMask(Sse2.Or(diff, gtNine));
        if (mask != 0)
            return Math.Min(BitOperations.TrailingZeroCount(mask), end - pos);

        var count = 16;
        while (pos + count < end && (uint)(Unsafe.Add(ref rawReference, pos + count) - (byte)'0') <= 9u)
            count++;
        return count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SkipLocalsInit]
    private static ulong AppendTrailingDigitsSwar(ulong head16, ref byte tailStart, uint extraDigits)
    {
        var word = Unsafe.ReadUnaligned<uint>(ref tailStart);
        extraDigits = Math.Min(extraDigits, 4u);
        word = (word & 0x0F0F0F0Fu) << ((int)(4u - extraDigits) * 8);
        word = (word * 10 + (word >> 8)) & 0x00FF00FFu;
        ulong tail = (word * 100 + (word >> 16)) & 0xFFFFu;
        return head16 * Pow10[(int)extraDigits] + tail;
    }

    public bool SkipLine() => ReadLine(out ReadOnlySpan<byte> _);
    public bool SkipLexem() => ReadLexem(out ReadOnlySpan<byte> _);

    public static IReadOnlyList<byte[]> ReadAllLines(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var lines = new List<byte[]>();

        using var sr = new TokenizingFileReader(path);
        while (sr.ReadLine(out ReadOnlySpan<byte> line))
            lines.Add(line.ToArray());

        return lines;
    }
}

