using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class InfoPages
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("info_pages.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "infopagesfile version 1"
        var count = reader.ReadInt32();

        var infoPages = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 3 ? rawId[3..] : rawId; // cut "ip_"
            infoPages[i] = idSpan.ToArray();
            reader.SkipLexem(); // title
            reader.SkipLexem(); // text
        }

        return infoPages;
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("info_pages.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_info_pages.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.InfoPages);

        reader.SkipLine(); // "infopagesfile version 1"
        var count = reader.ReadInt32();

        var infoPages = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawTitle) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawText))
                break;

            var idSpan = rawId.Length > 3 ? rawId[3..] : rawId;
            infoPages[i] = idSpan.ToArray();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", \""u8);
            writer.WriteReplacedEscaped(rawTitle, (byte)'_', (byte)' ');
            writer.Write("\", \""u8);
            writer.WriteReplacedEscaped(rawText, (byte)'_', (byte)' ');
            writer.WriteLine("\"),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_info_pages.py", infoPages, "ip"u8);
        return infoPages;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
