#if DEBUG
using System.IO;
using System.Text;
using Decomp.Core.IO;
using Xunit;

namespace Decomp.Tests;

public sealed class TokenizingFileReaderTests
{
    private static TokenizingFileReader CreateReader(string text, bool withBom = false)
    {
        var textBytes = Encoding.UTF8.GetBytes(text);
        var bytes = withBom
            ? [0xEF, 0xBB, 0xBF, .. textBytes]
            : textBytes;

        return TokenizingFileReader.FromBytes(bytes);
    }

    [Theory]
    [InlineData("0", 0u)]
    [InlineData("42", 42u)]
    [InlineData("+12345678", 12345678u)]
    [InlineData("4294967295", uint.MaxValue)]
    [InlineData("   \t\r\n  987654321  ", 987654321u)]
    public void ReadUInt32_ValidNumbers_ReturnsExpected(string input, uint expected)
    {
        using var reader = CreateReader(input);
        Assert.Equal(expected, reader.ReadUInt32());
    }

    [Theory]
    [InlineData("-1", -1)]
    [InlineData("-2147483648", int.MinValue)]
    [InlineData("2147483647", int.MaxValue)]
    [InlineData("  +123456789  ", 123456789)]
    public void ReadInt32_ValidNumbers_ReturnsExpected(string input, int expected)
    {
        using var reader = CreateReader(input);
        Assert.Equal(expected, reader.ReadInt32());
    }

    [Theory]
    [InlineData("1", 1UL)]
    [InlineData("123456789012345", 123456789012345UL)]   // 15 digits (SSSE3 shuffle path)
    [InlineData("1234567890123456", 1234567890123456UL)] // 16 digits (SSSE3 full path)
    [InlineData("18446744073709551615", ulong.MaxValue)] // 20 digits (SSSE3 full path + scalar tail for 4 digits)
    public void ReadUInt64_SimdBoundaries_ReturnsExpected(string input, ulong expected)
    {
        using var reader = CreateReader(input);
        Assert.Equal(expected, reader.ReadUInt64());
    }

    [Theory]
    [InlineData("-9223372036854775808", long.MinValue)]
    [InlineData("9223372036854775807", long.MaxValue)]
    [InlineData("  -2147483649  ", -2147483649L)]
    public void ReadInt64_SignedBoundaries_ReturnsExpected(string input, long expected)
    {
        using var reader = CreateReader(input);
        Assert.Equal(expected, reader.ReadInt64());
    }

    [Fact]
    public void Utf8Bom_IsSkippedAutomatically()
    {
        using var reader = CreateReader("12345 67890", withBom: true);
        Assert.Equal(12345, reader.ReadInt32());
        Assert.Equal(67890L, reader.ReadInt64());
    }

    [Fact]
    public void TokenizingFileReader_EmptyLinesAndSkipLine()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "First\r\n\r\nLast\r\n3\r\nline_1\r\nline_2\r\nline_3\r\n\r\n267\r\n");

            using var reader = new TokenizingFileReader(path);

            Assert.True(reader.ReadLexem(out string w1));
            Assert.Equal("First", w1);

            reader.SkipLine(); // should eat a tail of the string "First\r\n"
            reader.SkipLine(); // should eat the emply string "\r\n", not "Last"!

            Assert.True(reader.ReadLexem(out string w2));
            Assert.Equal("Last", w2);
            reader.SkipLine();

            var samplesCount = reader.ReadInt32();
            Assert.Equal(3, samplesCount);

            reader.SkipLine(); 
            for (var i = 0; i < samplesCount; i++)
                reader.SkipLine();

            var soundsCount = reader.ReadInt32();
            Assert.Equal(267, soundsCount);
        }
        finally
        {
            File.Delete(path);
        }
    }

}
#endif
