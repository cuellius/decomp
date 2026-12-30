using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class Presentations
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("presentations.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "presentationsfile version 1"
        var count = reader.ReadInt32();

        var presentations = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 6 ? rawId[6..] : rawId; // cut "prsnt_"
            presentations[i] = idSpan.ToArray();

            reader.SkipLexem(); // flags
            reader.SkipLexem(); // mesh

            var eventsCount = reader.ReadInt32();
            while (eventsCount > 0)
            {
                reader.SkipLexem(); // interval

                var recordsCount = reader.ReadInt32();
                for (var r = 0; r < recordsCount; r++)
                {
                    reader.SkipLexem(); // opcode
                    var paramsCount = reader.ReadInt32();
                    for (var p = 0; p < paramsCount; p++)
                        reader.SkipLexem();
                }

                eventsCount--;
            }
        }

        return presentations;
    }

    public static void WriteFlags(Utf8FileWriter writer, int flag)
    {
        switch (flag)
        {
            case 3:
                writer.Write("prsntf_read_only|prsntf_manual_end_only"u8);
                break;
            case 2:
                writer.Write("prsntf_manual_end_only"u8);
                break;
            case 1:
                writer.Write("prsntf_read_only"u8);
                break;
            default:
                writer.Write(flag);
                break;
        }
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("presentations.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_presentations.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Presentations);

        reader.SkipLine(); // "presentationsfile version 1"
        var count = reader.ReadInt32();
        var meshesList = ctx.Meshes;

        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 6 ? rawId[6..] : rawId;

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", "u8);

            var flag = reader.ReadInt32();
            WriteFlags(writer, flag);

            var meshIdx = reader.ReadInt32();
            writer.Write(", "u8);
            if ((uint)meshIdx < (uint)meshesList.Count)
            {
                writer.Write("mesh_"u8);
                writer.Write(meshesList[meshIdx]);
            }
            else
            {
                writer.Write(meshIdx);
            }

            writer.Write(",\n  [\n"u8);

            var triggersCount = reader.ReadInt32();
            for (var t = 0; t < triggersCount; t++)
            {
                var interval = reader.ReadDouble();
                writer.Write("    ("u8);
                ctx.WriteTriggerParam(writer, interval);
                writer.Write(",\n    [\n"u8);

                var recordsCount = reader.ReadInt32();
                if (recordsCount != 0)
                    ctx.PrintStatement(reader, writer, recordsCount, "      "u8);

                writer.Write("    ]),\n"u8);
            }

            writer.Write("  ]),\n\n"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_presentations.py", ctx.Presentations, "prsnt"u8);
    }
}
