using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Decomp.Core;

public static class IdWriter
{
    [Obsolete("Use GenerateId(this DecompilationContext ctx, string fileOut, IReadOnlyList<byte[]> content, [ReadOnlySpan<byte> prefix]) instead")]
    public static void GenerateId(this DecompilationContext ctx, string fileOut, IReadOnlyList<string> content, string prefix = "")
    {
        if (ctx.Options.NeedId != true || prefix is null || content is null)
            return;

        var outputPath = Path.Combine(ctx.OutputDirectory, fileOut);
        using var writer = new Utf8FileWriter(outputPath);

        var hasPrefix = prefix.Length > 0;
        var needUnderscore = hasPrefix && prefix[^1] != '_';

        var prefixUtf8 = hasPrefix ? Encoding.UTF8.GetBytes(prefix) : null;

        for (var i = 0; i < content.Count; i++)
        {
            if (hasPrefix)
            {
                writer.Write(prefixUtf8);
                if (needUnderscore)
                    writer.Write((byte)'_');
            }

            writer.Write(content[i]);
            writer.Write(" = "u8);
            writer.WriteLine(i);
        }
    }

    public static void GenerateId(this DecompilationContext ctx, string fileOut, IReadOnlyList<byte[]> content) => 
        GenerateId(ctx, fileOut, content, ""u8);

    public static void GenerateId(this DecompilationContext ctx, string fileOut, IReadOnlyList<byte[]> content, ReadOnlySpan<byte> prefix)
    {
        if (ctx.Options.NeedId != true)
            return;

        GenerateIdMandatory(ctx, fileOut, content, prefix);
    }

    public static void GenerateIdMandatory(this DecompilationContext ctx, string fileOut, IReadOnlyList<byte[]> content, ReadOnlySpan<byte> prefix)
    {
        if (content is null)
            return;

        var outputPath = Path.Combine(ctx.OutputDirectory, fileOut);
        using var writer = new Utf8FileWriter(outputPath);

        var hasPrefix = prefix.Length > 0;
        var needUnderscore = hasPrefix && prefix[^1] != '_';

        for (var i = 0; i < content.Count; i++)
        {
            if (hasPrefix)
            {
                writer.Write(prefix);
                if (needUnderscore)
                    writer.Write((byte)'_');
            }

            writer.Write(content[i]);
            writer.Write(" = "u8);
            writer.WriteLine(i);
        }
    }
}
