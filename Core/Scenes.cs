using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace Decomp.Core;

public static class Scenes
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("scenes.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "scenesfile version 1"
        var count = reader.ReadInt32();

        var scenes = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            scenes[i] = idSpan.ToArray();

            // skip 10 fields of the scene header
            for (var j = 0; j < 10; j++)
                reader.SkipLexem();

            // skip passages
            var passagesCount = reader.ReadInt32();
            for (var j = 0; j < passagesCount; j++)
                reader.SkipLexem();

            // skip chests
            var chestTroopsCount = reader.ReadInt32();
            for (var j = 0; j < chestTroopsCount; j++)
                reader.SkipLexem();

            // skip terrain code
            reader.SkipLexem();
        }

        return scenes;
    }

    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        ReadOnlySpan<uint> flagMasks = [0x00000001, 0x00000002, 0x00000100, 0x00000200, 0x00000400, 0x00000800, 0x00001000];
        var hasAny = false;

        for (var i = 0; i < flagMasks.Length; i++)
        {
            if ((flag & flagMasks[i]) == 0)
                continue;

            if (hasAny)
                writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("sf_indoors"u8); break;
                case 1: writer.Write("sf_force_skybox"u8); break;
                case 2: writer.Write("sf_generate"u8); break;
                case 3: writer.Write("sf_randomize"u8); break;
                case 4: writer.Write("sf_auto_entry_points"u8); break;
                case 5: writer.Write("sf_no_horses"u8); break;
                case 6: writer.Write("sf_muddy_water"u8); break;
            }
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }
    
    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("scenes.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_scenes.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Scenes);

        reader.SkipLine(); // "scenesfile version 1"
        var count = reader.ReadInt32();

        var scenesList = ctx.Scenes;
        var troopsList = ctx.Troops;

        for (var s = 0; s < count; s++)
        {
            reader.SkipLexem(); // "scn_..."
            reader.ReadLexem(out ReadOnlySpan<byte> sceneName);

            writer.Write(" (\""u8);
            writer.Write(sceneName);
            writer.Write("\", "u8);

            var flag = reader.ReadUInt32();
            WriteFlags(writer, flag);

            reader.ReadLexem(out ReadOnlySpan<byte> meshName);
            reader.ReadLexem(out ReadOnlySpan<byte> bodyName);

            writer.Write(", \""u8);
            writer.Write(meshName);
            writer.Write("\", \""u8);
            writer.Write(bodyName);
            writer.Write("\", ("u8);

            var minX = reader.ReadDouble();
            var minY = reader.ReadDouble();
            writer.Write(minX);
            writer.Write(", "u8);
            writer.Write(minY);
            writer.Write("), ("u8);

            var maxX = reader.ReadDouble();
            var maxY = reader.ReadDouble();
            writer.Write(maxX);
            writer.Write(", "u8);
            writer.Write(maxY);
            writer.Write("), "u8);

            var waterLevel = reader.ReadDouble();
            reader.ReadLexem(out ReadOnlySpan<byte> terrainBorders);

            writer.Write(waterLevel);
            writer.Write(", \""u8);
            writer.Write(terrainBorders);
            writer.Write("\",["u8);

            var passagesCount = reader.ReadInt32();
            for (var i = 0; i < passagesCount; i++)
            {
                var targetScene = reader.ReadInt32();
                if (targetScene == 100000)
                {
                    writer.Write("\"exit\""u8);
                }
                else if ((uint)targetScene < (uint)scenesList.Count)
                {
                    writer.Write((byte)'"');
                    writer.Write(scenesList[targetScene]);
                    writer.Write((byte)'"');
                }
                else
                {
                    writer.Write(targetScene);
                }

                if (i < passagesCount - 1)
                    writer.Write(", "u8);
            }

            writer.Write("], ["u8);

            var chestTroopsCount = reader.ReadInt32();
            for (var i = 0; i < chestTroopsCount; i++)
            {
                var troopIdx = reader.ReadInt32();
                if ((uint)troopIdx < (uint)troopsList.Count)
                {
                    writer.Write((byte)'"');
                    writer.Write(troopsList[troopIdx]);
                    writer.Write((byte)'"');
                }
                else
                {
                    writer.Write(troopIdx);
                }

                if (i < chestTroopsCount - 1)
                    writer.Write(", "u8);
            }

            writer.Write((byte)']');

            if (reader.ReadLexem(out ReadOnlySpan<byte> terrainCode) && terrainCode is not [(byte)'0'])
            {
                writer.Write(", \""u8);
                writer.Write(terrainCode);
                writer.Write((byte)'"');
            }

            writer.WriteLine("),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_scenes.py", ctx.Scenes, "scn"u8);
    }
}
