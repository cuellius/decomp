#if DEBUG
using System;
using System.IO;
using System.Text;
using Decomp.Core.IO;
using Xunit;

namespace Decomp.Tests;

public class TokenizingFileReaderPairTests
{
    private static TokenizingFileReader CreateReader(string content)
    {
        var tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, content, Encoding.ASCII);
        return new TokenizingFileReader(tempFile);
    }

    [Theory]
    // 1. Fast path (len1 | len2) == 1 (one-digit numbers)
    [InlineData("0 0", 0UL, 0UL)]
    [InlineData("7\t9\r\n", 7UL, 9UL)]
    // 2. Various lengths up to 16 digits (ShuffleMasks check in both 128-bit lanes)
    [InlineData("1 12", 1UL, 12UL)]
    [InlineData("12345678 9", 12345678UL, 9UL)]
    [InlineData("00042 +007", 42UL, 7UL)]
    // 3. Exactly 16 digits (boundary of a 128-bit vector, extraDigits == 0)
    [InlineData("9999999999999999 1000000000000000", 9_999_999_999_999_999UL, 1_000_000_000_000_000UL)]
    // 4. Crossing the 16-digit threshold: 17, 18, 19, and 20 digits (testing AppendTrailingDigitsSwar)
    [InlineData("10000000000000000 12345678901234567", 10_000_000_000_000_000UL, 12_345_678_901_234_567UL)]
    [InlineData("123456789012345678 1234567890123456789", 123_456_789_012_345_678UL, 1_234_567_890_123_456_789UL)]
    [InlineData("18446744073709551615 0", ulong.MaxValue, 0UL)]
    [InlineData("1 18446744073709551615", 1UL, ulong.MaxValue)]
    [InlineData("18446744073709551615 18446744073709551615", ulong.MaxValue, ulong.MaxValue)]
    // 5. Incomplete pair at the end of the file and empty input
    [InlineData("12345", 12345UL, 0UL)]
    [InlineData("   \r\n\t  ", 0UL, 0UL)]
    // 6. Trailing characters after numbers (verifying that the cursor advances to the next whitespace)
    [InlineData("42.75 100abc 999", 42UL, 100UL)]
    public void ReadUInt64Pair_ParsesCorrectly(string input, ulong expectedFirst, ulong expectedSecond)
    {
        using var reader = CreateReader(input);
        var (first, second) = reader.ReadUInt64Pair();

        Assert.Equal(expectedFirst, first);
        Assert.Equal(expectedSecond, second);
    }

    [Fact]
    public void ReadUInt64Pair_MatchesSequentialReadUInt64_OnRandomData()
    {
        var rng = new Random(42);
        var sb = new StringBuilder();
        var expected = new (ulong First, ulong Second)[10_000];

        for (var i = 0; i < expected.Length; i++)
        {
            var a = NextRandomUInt64ByDigits(rng, rng.Next(1, 21));
            var b = NextRandomUInt64ByDigits(rng, rng.Next(1, 21));

            expected[i] = (a, b);
            sb.Append(a).Append(i % 2 == 0 ? ' ' : '\n').Append(b).Append('\n');
        }

        using var reader = CreateReader(sb.ToString());
        foreach (var t in expected)
        {
            var actual = reader.ReadUInt64Pair();
            Assert.Equal(t, actual);
        }
    }

    private static ulong NextRandomUInt64ByDigits(Random rng, int digits)
    {
        unchecked
        {
            if (digits == 20)
                return 10_000_000_000_000_000_000UL + (ulong)rng.NextInt64(0, 8_446_744_073_709_551_615L);

            var min = digits == 1 ? 0UL : (ulong)Math.Pow(10, digits - 1);
            var max = (ulong)Math.Pow(10, digits) - 1;

            long minLong = (long)min, maxLong = (long)max;
            return (ulong)rng.NextInt64(Math.Min(maxLong, minLong), Math.Max(maxLong, minLong));
        }
    }
}
#endif
