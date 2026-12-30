using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Quests
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("quests.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "questsfile version 1"
        var count = reader.ReadInt32();

        var quests = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            quests[i] = idSpan.ToArray();
            reader.SkipLine(); // Skip the remainder of the quest line
        }

        return quests;
    }

    public static void WriteFlags(Utf8FileWriter writer, int flag)
    {
        switch (flag)
        {
            case 0x00000001:
                writer.Write("qf_show_progression"u8);
                break;
            case 0x00000002:
                writer.Write("qf_random_quest"u8);
                break;
            case 0x00000003:
                writer.Write("qf_show_progression|qf_random_quest"u8);
                break;
            default:
                writer.Write(flag);
                break;
        }
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("quests.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_quests.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Quests);

        reader.SkipLine(); // "questsfile version 1"
        var count = reader.ReadInt32();

        var quests = new byte[count][];

        for (var q = 0; q < count; q++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawName))
                break;

            var flags = reader.ReadInt32();

            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawDesc))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            quests[q] = idSpan.ToArray();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", \""u8);
            writer.WriteReplacedEscaped(rawName, (byte)'_', (byte)' ');
            writer.Write("\", "u8);
            WriteFlags(writer, flags);
            writer.Write(", \""u8);
            writer.WriteReplacedEscaped(rawDesc, (byte)'_', (byte)' ');
            writer.WriteLine("\"),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_quests.py", quests, "qst"u8);
        return quests;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
