using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace Decomp.Core;

public static class Strings
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("strings.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "stringsfile version 1"
        var count = reader.ReadInt32();

        var strings = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            strings[i] = idSpan.ToArray();

            // We skip the second token (the text of the line)
            reader.SkipLexem();
        }

        return strings;
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("strings.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_strings.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Strings);

        reader.ReadLine(out ReadOnlySpan<byte> _); // "stringsfile version 1"
        var count = reader.ReadInt32();

        var strings = new byte[count][];

        for (var s = 0; s < count; s++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawText))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            strings[s] = idSpan.ToArray();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", \""u8);
            writer.WriteReplacedEscaped(rawText, (byte)'_', (byte)' ');
            writer.WriteLine("\"),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_strings.py", strings, "str"u8);

        return strings;
    }

    // Retained for backward compatibility, in case it is called directly
    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}