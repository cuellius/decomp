using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Factions
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("factions.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "factionsfile version 1"
        var count = reader.ReadInt32();

        var factions = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            if (rawId is [(byte)'0'])
            {
                if (!reader.ReadLexem(out rawId))
                    break;
            }

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            factions[i] = idSpan.ToArray();

            // Skip the name, flags, and color
            reader.SkipLexem();
            reader.SkipLexem();
            reader.SkipLexem();

            // Skip a row of the relationship matrix (containing 'count' numbers)
            for (var r = 0; r < count; r++)
                reader.SkipLexem();
        }

        return factions;
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("factions.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_factions.py");

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "factionsfile version 1"
        var count = reader.ReadInt32();

        var factions = new byte[count][];
        var names = new byte[count][];
        var flagsArray = new uint[count];
        var colors = new uint[count];
        var relations = new double[count * count];

        // 1. We quickly read the entire file in a single pass and populate an array of IDs.
        for (var f = 0; f < count; f++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            if (rawId is [(byte)'0'])
            {
                if (!reader.ReadLexem(out rawId))
                    break;
            }

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            factions[f] = idSpan.ToArray();

            reader.ReadLexem(out names[f]);

            flagsArray[f] = reader.ReadUInt32();
            colors[f] = reader.ReadUInt32();

            var rowOffset = f * count;
            for (var r = 0; r < count; r++)
                relations[rowOffset + r] = reader.ReadDouble();
        }

        // 2. We write `module_factions.py`.
        using var writer = new Utf8FileWriter(outputPath);
        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Factions);

        for (var f = 0; f < count; f++)
        {
            writer.Write("  (\""u8);
            writer.Write(factions[f]);
            writer.Write("\", \""u8);
            writer.WriteEscaped(names[f]);
            writer.Write("\", "u8);

            var dwFlags = flagsArray[f];
            var rating = (int)(dwFlags & 0xFF00) >> 8;
            var hasFlag = false;

            if (rating != 0)
            {
                writer.Write("max_player_rating("u8);
                writer.Write(100 - rating);
                writer.Write((byte)')');
                hasFlag = true;
            }

            if ((dwFlags & 1) != 0)
            {
                if (hasFlag)
                    writer.Write((byte)'|');
                writer.Write("ff_always_hide_label"u8);
                hasFlag = true;
            }

            if (!hasFlag)
                writer.Write((byte)'0');

            writer.Write(", 0.0, ["u8);

            var rowOffset = f * count;
            var firstRelation = true;
            for (var r = 0; r < count; r++)
            {
                var rRelation = relations[rowOffset + r];
                if (Math.Abs(rRelation) > 0.000001)
                {
                    if (!firstRelation)
                        writer.Write((byte)',');
                    firstRelation = false;

                    writer.Write("(\""u8);
                    writer.Write(factions[r]);
                    writer.Write("\", "u8);
                    writer.Write(rRelation);
                    writer.Write((byte)')');
                }
            }

            writer.Write("], []"u8);

            var dwColor = colors[f];
            if (dwColor != 0xAAAAAA)
            {
                writer.WriteFormatted($", 0x{dwColor:X}");
            }

            writer.WriteLine("),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_factions.py", factions, "fac"u8);
        return factions;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
