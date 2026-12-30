using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class MapIcons
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("map_icons.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "map_icons_file version 1"
        var count = reader.ReadInt32();

        var mapIcons = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out mapIcons[i]))
                break;

            // skip flags, mesh_name, scale, sound, x, y, z (7 lexems)
            for (var j = 0; j < 7; j++)
                reader.SkipLexem();

            var triggersCount = reader.ReadInt32();
            for (var t = 0; t < triggersCount; t++)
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
            }
        }

        return mapIcons;
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("map_icons.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_map_icons.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Icons);

        reader.SkipLine(); // "map_icons_file version 1"
        var count = reader.ReadInt32();
        var soundsList = ctx.Sounds;

        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawName))
                break;

            writer.Write("  (\""u8);
            writer.Write(rawName);
            writer.Write("\","u8);

            var flags = reader.ReadUInt32();
            writer.Write(flags == 1 ? " mcn_no_shadow,"u8 : " 0,"u8);

            reader.ReadLexem(out ReadOnlySpan<byte> meshName);
            writer.Write(" \""u8);
            writer.Write(meshName);
            writer.Write("\","u8);

            var scale = reader.ReadDouble();
            var soundIdx = reader.ReadInt32();
            var x = reader.ReadDouble();
            var y = reader.ReadDouble();
            var z = reader.ReadDouble();

            writer.Write((byte)' ');
            writer.Write(scale);
            writer.Write(", "u8);

            if (soundIdx != 0)
            {
                if ((uint)soundIdx < (uint)soundsList.Count)
                {
                    writer.Write("snd_"u8);
                    writer.Write(soundsList[soundIdx]);
                }
                else
                    writer.Write(soundIdx);
            }
            else
                writer.Write((byte)'0');

            writer.Write(", "u8);
            writer.Write(x);
            writer.Write(", "u8);
            writer.Write(y);
            writer.Write(", "u8);
            writer.Write(z);

            var triggersCount = reader.ReadInt32();
            if (triggersCount > 0)
            {
                writer.WriteLine(","u8);
                writer.WriteLine("  ["u8);
                for (var t = 0; t < triggersCount; t++)
                {
                    var interval = reader.ReadDouble();
                    writer.Write("    ("u8);
                    ctx.WriteTriggerParam(writer, interval);
                    writer.WriteLine(",["u8);

                    var recordsCount = reader.ReadInt32();
                    ctx.PrintStatement(reader, writer, recordsCount, "      "u8);

                    writer.WriteLine("    ]),"u8);
                }
                writer.Write("  ]"u8);
            }

            writer.WriteLine("),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_map_icons.py", ctx.MapIcons, "icon"u8);
    }
}
