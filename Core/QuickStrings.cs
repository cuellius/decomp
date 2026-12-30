using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class QuickStrings
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("quick_strings.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        var count = reader.ReadInt32();

        var quickStrings = new byte[count][];

        for (var i = 0; i < count; i++)
        {
            if (!reader.SkipLexem() || // skip "qstr_..."
                !reader.ReadLexem(out ReadOnlySpan<byte> rawText))
                break;

            if (rawText.IsEmpty)
            {
                quickStrings[i] = [];
                continue;
            }

            var quoteCount = rawText.Count((byte)'"');
            var result = GC.AllocateUninitializedArray<byte>(rawText.Length + quoteCount);

            if (quoteCount == 0)
            {
                rawText.CopyTo(result);
                result.AsSpan().Replace((byte)'_', (byte)' '); // SIMD-accelerated replacement without quotes
            }
            else
            {
                var pos = 0;
                foreach (var b in rawText)
                {
                    switch (b)
                    {
                        case (byte)'_':
                            result[pos++] = (byte)' ';
                            break;
                        case (byte)'"':
                            result[pos++] = (byte)'\\';
                            result[pos++] = (byte)'"';
                            break;
                        default:
                            result[pos++] = b;
                            break;
                    }
                }
            }

            quickStrings[i] = result;
        }

        return quickStrings;
    }
}