using System;
using System.Buffers;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Decomp.Core.IO;

public static class BinaryReaderExtensions
{
    [SkipLocalsInit]
    public static string ReadAsciiString(this BinaryReader reader)
    {
        var length = reader.ReadInt32();
        switch (length)
        {
            case <= 0:
                return string.Empty;
            case <= 512:
            {
                Span<byte> stackBuffer = stackalloc byte[length];
                reader.ReadExactly(stackBuffer);
                return Encoding.Latin1.GetString(stackBuffer);
            }
            default:
            {
                var rented = ArrayPool<byte>.Shared.Rent(length);
                try
                {
                    var slice = rented.AsSpan(0, length);
                    reader.ReadExactly(slice);
                    return Encoding.Latin1.GetString(slice);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(rented);
                }
            }
        }
    }

    [SkipLocalsInit]
    public static void ReadAsciiString(this BinaryReader reader, out byte[] result)
    {
        var length = reader.ReadInt32();
        result = length <= 0 ? [] : reader.ReadBytes(length);
    }

    [SkipLocalsInit]
    public static void SkipBytes(this BinaryReader reader, int count)
    {
        if (count <= 0)
            return;

        if (reader.BaseStream.CanSeek)
        {
            reader.BaseStream.Seek(count, SeekOrigin.Current);
            return;
        }

        Span<byte> scratch = stackalloc byte[256];
        var remaining = count;
        while (remaining > 0)
        {
            var toRead = Math.Min(remaining, scratch.Length);
            reader.ReadExactly(scratch[..toRead]);
            remaining -= toRead;
        }
    }
}