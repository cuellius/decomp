using System;
using System.IO;
using System.Runtime.CompilerServices;
using Decomp.Core.DataStructures;

namespace Decomp.Core.IO;

public sealed class Utf8FileWriter : IDisposable
{
    private readonly string _path;
    private bool _disposed;

    public Utf8StringBuilder Builder { get; } = new();

    public Utf8FileWriter(string path)
    {
        _path = path;
    }

    public Utf8FileWriter Append(byte asciiByte) { Builder.Append(asciiByte); return this; }
    public Utf8FileWriter Append(ReadOnlySpan<byte> utf8Bytes) { Builder.Append(utf8Bytes); return this; }
    public Utf8FileWriter Append(ReadOnlySpan<char> chars) { Builder.Append(chars); return this; }
    public Utf8FileWriter AppendLine() { Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(ReadOnlySpan<byte> utf8Bytes) { Builder.AppendLine(utf8Bytes); return this; }
    public Utf8FileWriter AppendLine(ReadOnlySpan<char> chars) { Builder.Append(chars).AppendLine(); return this; }

    public Utf8FileWriter Append(sbyte value) { Builder.Append(value); return this; }
    public Utf8FileWriter AppendNumber(byte value) { Builder.AppendNumber(value); return this; }
    public Utf8FileWriter Append(short value) { Builder.Append(value); return this; }
    public Utf8FileWriter Append(ushort value) { Builder.Append(value); return this; }
    public Utf8FileWriter Append(int value) { Builder.Append(value); return this; }
    public Utf8FileWriter Append(uint value) { Builder.Append(value); return this; }
    public Utf8FileWriter Append(long value) { Builder.Append(value); return this; }
    public Utf8FileWriter Append(ulong value) { Builder.Append(value); return this; }
    public Utf8FileWriter Append(float value) { Builder.Append(value); return this; }
    public Utf8FileWriter Append(double value) { Builder.Append(value); return this; }

    public Utf8FileWriter AppendLine(sbyte value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendNumberLine(byte value) { Builder.AppendNumber(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(short value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(ushort value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(int value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(uint value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(long value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(ulong value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(float value) { Builder.Append(value); Builder.AppendLine(); return this; }
    public Utf8FileWriter AppendLine(double value) { Builder.Append(value); Builder.AppendLine(); return this; }

    public void Write(byte asciiByte) { Builder.Append(asciiByte); }
    public void Write(ReadOnlySpan<byte> utf8Bytes) { Builder.Append(utf8Bytes);  }
    public void Write(ReadOnlySpan<char> chars) { Builder.Append(chars); }
    public void WriteLine() { Builder.AppendLine(); }
    public void WriteLine(byte asciiByte) { Builder.Append(asciiByte); Builder.AppendLine(); }
    public void WriteLine(ReadOnlySpan<byte> utf8Bytes) { Builder.AppendLine(utf8Bytes); }
    public void WriteLine(ReadOnlySpan<char> chars) { Builder.Append(chars).AppendLine(); }

    public void Write(sbyte value) { Builder.Append(value); }
    public void WriteNumber(byte value) { Builder.AppendNumber(value); }
    public void Write(short value) { Builder.Append(value); }
    public void Write(ushort value) { Builder.Append(value); }
    public void Write(int value) { Builder.Append(value); }
    public void Write(uint value) { Builder.Append(value); }
    public void Write(long value) { Builder.Append(value); }
    public void Write(ulong value) { Builder.Append(value); }
    public void Write(float value) { Builder.Append(value); }
    public void Write(double value) { Builder.Append(value); }

    public void WriteLine(sbyte value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteNumberLine(byte value) { Builder.AppendNumber(value); Builder.AppendLine(); }
    public void WriteLine(short value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteLine(ushort value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteLine(int value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteLine(uint value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteLine(long value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteLine(ulong value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteLine(float value) { Builder.Append(value); Builder.AppendLine(); }
    public void WriteLine(double value) { Builder.Append(value); Builder.AppendLine(); }
    
    public void Write(float value, ReadOnlySpan<char> format) { Builder.Append(value, format); }
    public void Write(double value, ReadOnlySpan<char> format) { Builder.Append(value, format); }
    public void WriteLine(float value, ReadOnlySpan<char> format) { Builder.Append(value, format); Builder.AppendLine(); }
    public void WriteLine(double value, ReadOnlySpan<char> format) { Builder.Append(value, format); Builder.AppendLine(); }
    
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            using var handle = File.OpenHandle(_path, FileMode.Create, FileAccess.Write, FileShare.None,
                FileOptions.SequentialScan, preallocationSize: Builder.Length);

            Builder.WriteTo(handle);
        }
        finally
        {
            Builder.Dispose();
        }
    }

    public void Close() => Dispose();

    public Utf8FileWriter AppendReplaced(ReadOnlySpan<byte> utf8, byte oldByte, byte newByte)
    {
        Builder.AppendReplaced(utf8, oldByte, newByte); 
        return this;
    }

    public Utf8FileWriter AppendReplacedLine(ReadOnlySpan<byte> utf8, byte oldByte, byte newByte)
    {
        Builder.AppendReplaced(utf8, oldByte, newByte);
        Builder.Append((byte)'\n');
        return this;
    }

    public void WriteReplaced(ReadOnlySpan<byte> utf8, byte oldByte, byte newByte) =>
        Builder.AppendReplaced(utf8, oldByte, newByte);

    public void WriteReplacedLine(ReadOnlySpan<byte> utf8, byte oldByte, byte newByte)
    {
        Builder.AppendReplaced(utf8, oldByte, newByte);
        Builder.Append((byte)'\n');
    }

    public Utf8FileWriter AppendFormatted(
        [InterpolatedStringHandlerArgument("")] ref Utf8StringBuilder.Utf8InterpolatedStringHandler handler) => this;

    public Utf8FileWriter AppendLineFormatted(
        [InterpolatedStringHandlerArgument("")] ref Utf8StringBuilder.Utf8InterpolatedStringHandler handler)
    {
        Builder.AppendLine();
        return this;
    }

#pragma warning disable CA1822
    public void WriteFormatted(
#pragma warning restore CA1822
        [InterpolatedStringHandlerArgument("")] ref Utf8StringBuilder.Utf8InterpolatedStringHandler handler)
    { }

    public void WriteLineFormatted(
        [InterpolatedStringHandlerArgument("")] ref Utf8StringBuilder.Utf8InterpolatedStringHandler handler) =>
        Builder.AppendLine();

    public void WriteFormatted(string format, params object[] args) =>
        Builder.AppendFormat(format, args);

    public void WriteLineFormatted(string format, params object[] args)
    {
        Builder.AppendFormat(format, args);
        Builder.AppendLine();
    }

    public void WriteEscaped(ReadOnlySpan<byte> value)
    {
        int idx;
        while ((idx = value.IndexOf((byte)'"')) >= 0)
        {
            if (idx > 0)
                Write(value[..idx]);

            Write("\\\""u8);
            value = value[(idx + 1)..];
        }

        if (!value.IsEmpty)
            Write(value);
    }

    public void WriteReplacedEscaped(ReadOnlySpan<byte> value, byte oldByte, byte newByte)
    {
        int idx;
        while ((idx = value.IndexOfAny(oldByte, (byte)'"')) >= 0)
        {
            if (idx > 0)
                Write(value[..idx]);

            if (value[idx] == oldByte)
                Write(newByte);
            else
                Write("\\\""u8);

            value = value[(idx + 1)..];
        }

        if (!value.IsEmpty)
            Write(value);
    }
}
