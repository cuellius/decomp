#if DEBUG
using Decomp.Core.DataStructures;
using Decomp.Core.IO;
using System;
using System.IO;
using System.Text.Unicode;
using Xunit;

namespace Decomp.Tests;

public sealed class Utf8WriterAndRoundTripTests
{
    [Fact]
    public void Utf8StringBuilder_BasicTypesAndFormatting_ProducesExpectedUtf8()
    {
        using var sb = new Utf8StringBuilder();

        sb.AppendLine("Hello, World!"u8);
        sb.Append(42).AppendLine();
        sb.Append(3.14159f, "F5").AppendLine();
        sb.Append(2.718281828, "F9").AppendLine();
        sb.Append(12345678901234567890UL).AppendLine();

        // Mix and match
        sb.Append("Value: "u8).Append(100).Append(", Pi: "u8).Append(3.14159, "F5").AppendLine();

        // Custom float & double formatting
        sb.Append(3.14159f, "F2").Append((byte)' ');
        sb.Append(3.14159f, "F4").Append((byte)' ');
        sb.Append(123.456789, "F2").Append((byte)' ');
        sb.Append(123.456789, "F6").AppendLine();

        // Zero-allocation UTF-8 interpolation (аналог WriteLineFormatted)
        if (Utf8.TryWrite(sb.GetSpan(256), $"Hex: 0x{0xDEADBEEF:X}, Right: {42,10}, ZeroPad: {42:D10}\n", out var written))
            sb.Advance(written);

        var text = sb.ToString();
        Assert.Contains("Hello, World!\n42\n3.14159\n2.718281828\n12345678901234567890\n", text);
        Assert.Contains("Value: 100, Pi: 3.14159\n", text);
        Assert.Contains("3.14 3.1416 123.46 123.456789\n", text);
        Assert.Contains("Hex: 0xDEADBEEF, Right:         42, ZeroPad: 0000000042\n", text);
    }

    [Fact]
    public void Utf8StringBuilder_CrossingMultiple64KbChunks_PreservesAllData()
    {
        using var sb = new Utf8StringBuilder();
        const int count = 20_000; // ~220 КБ текста -> гарантированно 4 чанка по 64 КБ

        for (var i = 0; i < count; i++)
        {
            sb.Append(i).Append((byte)' ');
        }

        using var reader = TokenizingFileReader.FromBytes(sb.ToArray());
        for (var i = 0; i < count; i++)
        {
            Assert.Equal(i, reader.ReadInt32());
        }
    }

    [Fact]
    public void Utf8FileWriter_And_TokenizingFileReader_FullRoundTrip()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"wmd_test_{Guid.NewGuid():N}.txt");
        try
        {
            using (var writer = new Utf8FileWriter(tempFile))
            {
                writer.WriteLine("module_scripts_test"u8);
                writer.WriteLine(int.MinValue);
                writer.WriteLine(uint.MaxValue);
                writer.WriteLine(long.MinValue);
                writer.WriteLine(ulong.MaxValue);
                writer.WriteLine(short.MinValue);
                writer.WriteLine(ushort.MaxValue);
                writer.WriteLine(sbyte.MinValue);
                writer.WriteNumberLine(byte.MaxValue);
                writer.Write(123.456789, "F6");
                writer.WriteLine();
            }

            Assert.True(File.Exists(tempFile));
            Assert.True(new FileInfo(tempFile).Length > 0);

            using var reader = new TokenizingFileReader(tempFile);
            Assert.True(reader.ReadLexem(out string header));
            Assert.Equal("module_scripts_test", header);
            Assert.Equal(int.MinValue, reader.ReadInt32());
            Assert.Equal(uint.MaxValue, reader.ReadUInt32());
            Assert.Equal(long.MinValue, reader.ReadInt64());
            Assert.Equal(ulong.MaxValue, reader.ReadUInt64());
            Assert.Equal(short.MinValue, (short)reader.ReadInt32());
            Assert.Equal(ushort.MaxValue, (ushort)reader.ReadUInt32());
            Assert.Equal(sbyte.MinValue, (sbyte)reader.ReadInt32());
            Assert.Equal(byte.MaxValue, (byte)reader.ReadUInt32());
            Assert.Equal(123.456789, reader.ReadDouble(), precision: 6);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void Reader_ReadLexemAndNumbers_ReturnsExpected()
    {
        using var sb = new Utf8StringBuilder();
        sb.AppendLine("Hello World 42 3.14159"u8);

        using var reader = TokenizingFileReader.FromBytes(sb.ToArray());

        Assert.True(reader.ReadLexem(out string s1));
        Assert.True(reader.ReadLexem(out string s2));
        var num = reader.ReadInt32();
        var pi = reader.ReadDouble();

        Assert.Equal("Hello", s1);
        Assert.Equal("World", s2);
        Assert.Equal(42, num);
        Assert.InRange(pi, 3.14, 3.15);
    }

    [Theory]
    [InlineData(true)]  // With a trailing \n after the third line
    [InlineData(false)] // Without a trailing \n after the third line (Test__TextReaderReadLine2)
    public void Reader_ReadLine_HandlesTrailingNewlineAndEof(bool trailingNewline)
    {
        using var sb = new Utf8StringBuilder();
        sb.AppendLine("Line 1"u8);
        sb.AppendLine("Line 2"u8);
        if (trailingNewline)
            sb.AppendLine("Line 3"u8);
        else
            sb.Append("Line 3"u8);

        using var reader = TokenizingFileReader.FromBytes(sb.ToArray());

        Assert.True(reader.ReadLine(out string line1));
        Assert.True(reader.ReadLine(out string line2));
        Assert.True(reader.ReadLine(out string line3));
        Assert.False(reader.ReadLine(out string _)); // Check EOF

        Assert.Equal("Line 1", line1);
        Assert.Equal("Line 2", line2);
        Assert.Equal("Line 3", line3);
    }

    [Fact]
    public void Reader_SignedAndUnsigned64_ReturnsExpected()
    {
        using var sb = new Utf8StringBuilder();
        sb.AppendLine("+123 -456"u8);

        using var reader = TokenizingFileReader.FromBytes(sb.ToArray());

        Assert.Equal(123L, reader.ReadInt64());
        Assert.Equal(-456L, reader.ReadInt64());
    }

    [Fact]
    public void Reader_DoubleParsing_ReturnsExpected()
    {
        using var sb = new Utf8StringBuilder();
        sb.AppendLine("123.456 789.012"u8);

        using var reader = TokenizingFileReader.FromBytes(sb.ToArray());

        Assert.Equal(123.456, reader.ReadDouble(), precision: 6);
        Assert.Equal(789.012, reader.ReadDouble(), precision: 6);
    }

    [Fact]
    public void Reader_EmptyLineInMiddle_ReturnsEmptyStringAndContinues()
    {
        using var sb = new Utf8StringBuilder();
        sb.AppendLine("First"u8);
        sb.AppendLine(""u8);
        sb.AppendLine("Last"u8);

        using var reader = TokenizingFileReader.FromBytes(sb.ToArray());

        Assert.True(reader.ReadLine(out string line1));
        Assert.True(reader.ReadLine(out string line2));
        Assert.True(reader.ReadLine(out string line3));
        Assert.False(reader.ReadLine(out string _));

        Assert.Equal("First", line1);
        Assert.Equal(string.Empty, line2);
        Assert.Equal("Last", line3);
    }

}
#endif
