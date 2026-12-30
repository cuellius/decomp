using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace Decomp.Core.Caribbean;

public static class Skins
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("skins.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "skins_file version 1"
        var count = reader.ReadInt32();

        var skins = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out skins[i]))
                break;

            // Skip 5 values (flags, body_mesh, calf_mesh, hand_mesh, head_mesh)
            for (var j = 0; j < 5; j++)
                reader.SkipLexem();

            var faceKeysCount = reader.ReadInt32();
            for (var j = 0; j < faceKeysCount * 6; j++)
                reader.SkipLexem();

            var meshesHairCount = reader.ReadInt32();
            for (var j = 0; j < meshesHairCount; j++)
                reader.SkipLexem();

            var meshesBeardCount = reader.ReadInt32();
            for (var j = 0; j < meshesBeardCount; j++)
                reader.SkipLexem();

            for (var j = 0; j < 2; j++)
            {
                var texturesCount = reader.ReadInt32();
                for (var t = 0; t < texturesCount; t++)
                    reader.SkipLexem();
            }

            var texturesFaceCount = reader.ReadInt32();
            for (var j = 0; j < texturesFaceCount; j++)
            {
                reader.SkipLexem(); // face texture name
                var colorsCount = reader.ReadInt32();
                var hairMatsCount = reader.ReadInt32();
                var hairColorsCount = reader.ReadInt32();
                reader.SkipLexem();

                var totalSkip = colorsCount + hairMatsCount + hairColorsCount;
                for (var k = 0; k < totalSkip; k++)
                    reader.SkipLexem();
            }

            var voicesCount = reader.ReadInt32();
            for (var v = 0; v < voicesCount * 2; v++)
                reader.SkipLexem();

            // skeleton, scale, psys1, psys2
            for (var j = 0; j < 4; j++)
                reader.SkipLexem();

            var constraintsCount = reader.ReadInt32();
            for (var j = 0; j < constraintsCount; j++)
            {
                reader.SkipLexem();
                reader.SkipLexem();
                var cCount = reader.ReadInt32();
                for (var c = 0; c < cCount * 2; c++)
                    reader.SkipLexem();
            }
        }

        return skins;
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("skins.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_skins.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Skins);

        reader.SkipLine(); // "skins_file version 1"
        var count = reader.ReadInt32();
        var skins = new byte[count][];
        var psysList = ctx.ParticleSystems;

        for (var s = 0; s < count; s++)
        {
            if (!reader.ReadLexem(out skins[s]))
                break;

            var skinFlags = reader.ReadInt32();
            reader.ReadLexem(out ReadOnlySpan<byte> bodyMesh);
            reader.ReadLexem(out ReadOnlySpan<byte> calfMesh);
            reader.ReadLexem(out ReadOnlySpan<byte> handMesh);
            reader.ReadLexem(out ReadOnlySpan<byte> headMesh);

            writer.Write("  (\n    \""u8);
            writer.Write(skins[s]);
            writer.Write("\", "u8);
            writer.Write(skinFlags);
            writer.WriteLine(","u8);

            writer.Write("    \""u8);
            writer.Write(bodyMesh);
            writer.Write("\", \""u8);
            writer.Write(calfMesh);
            writer.Write("\", \""u8);
            writer.Write(handMesh);
            writer.WriteLine("\","u8);

            writer.Write("    \""u8);
            writer.Write(headMesh);
            writer.WriteLine("\",\n    ["u8);

            // Face keys
            var faceKeysCount = reader.ReadInt32();
            for (var i = 0; i < faceKeysCount; i++)
            {
                reader.SkipLexem();
                var d1 = reader.ReadDouble();
                var d2 = reader.ReadDouble();
                var d3 = reader.ReadDouble();
                var d4 = reader.ReadDouble();
                reader.ReadLexem(out ReadOnlySpan<byte> rawText);

                writer.Write("      ("u8);
                writer.Write(d1);
                writer.Write(", "u8);
                writer.Write(d2);
                writer.Write(", "u8);
                writer.Write(d3);
                writer.Write(", "u8);
                writer.Write(d4);
                writer.Write(", \""u8);
                writer.WriteReplacedEscaped(rawText, (byte)'_', (byte)' ');
                writer.WriteLine("\"),"u8);
            }
            writer.WriteLine("    ],"u8);

            // Hair meshes
            var meshesHairCount = reader.ReadInt32();
            writer.Write("    ["u8);
            for (var i = 0; i < meshesHairCount; i++)
            {
                reader.ReadLexem(out ReadOnlySpan<byte> mesh);
                writer.Write((byte)'"');
                writer.Write(mesh);
                writer.Write((byte)'"');
                if (i != meshesHairCount - 1)
                    writer.Write(", "u8);
            }
            writer.WriteLine("],"u8);

            // Beard meshes
            var meshesBeardCount = reader.ReadInt32();
            writer.Write("    ["u8);
            for (var i = 0; i < meshesBeardCount; i++)
            {
                reader.ReadLexem(out ReadOnlySpan<byte> mesh);
                writer.Write((byte)'"');
                writer.Write(mesh);
                writer.Write((byte)'"');
                if (i != meshesBeardCount - 1)
                    writer.Write(", "u8);
            }
            writer.WriteLine("],"u8);

            // Hair & Beard textures
            for (var i = 0; i < 2; i++)
            {
                var texturesCount = reader.ReadInt32();
                writer.Write("    ["u8);
                for (var t = 0; t < texturesCount; t++)
                {
                    reader.ReadLexem(out ReadOnlySpan<byte> tex);
                    writer.Write((byte)'"');
                    writer.Write(tex);
                    writer.Write((byte)'"');
                    if (t != texturesCount - 1)
                        writer.Write(", "u8);
                }
                writer.WriteLine("],"u8);
            }

            // Face textures (Caribbean format)
            var texturesFaceCount = reader.ReadInt32();
            writer.WriteLine("    ["u8);
            for (var i = 0; i < texturesFaceCount; i++)
            {
                reader.ReadLexem(out ReadOnlySpan<byte> faceTex);
                writer.Write("      (\""u8);
                writer.Write(faceTex);
                writer.Write("\", "u8);

                var colorsCount = reader.ReadInt32();
                var hairMatsCount = reader.ReadInt32();
                var hairColorsCount = reader.ReadInt32();
                var dwColor = reader.ReadUInt32();

                writer.Write((byte)'[');
                for (var c = 0; c < colorsCount; c++)
                {
                    var skinColor = reader.ReadUInt64();
                    writer.WriteFormatted($"0x{skinColor:x}");
                    if (c != colorsCount - 1)
                        writer.Write(", "u8);
                }
                writer.Write("], "u8);

                for (var m = 0; m < hairMatsCount; m++)
                {
                    reader.ReadLexem(out ReadOnlySpan<byte> mat);
                    writer.Write("[\""u8);
                    writer.Write(mat);
                    writer.Write("\"], "u8);
                }

                writer.WriteFormatted($"0x{dwColor:x}, [");
                for (var c = 0; c < hairColorsCount; c++)
                {
                    var hairColor = reader.ReadUInt64();
                    writer.WriteFormatted($"0x{hairColor:x}");
                    if (c != hairColorsCount - 1)
                        writer.Write(", "u8);
                }
                writer.WriteLine("]),"u8);
            }
            writer.WriteLine("    ],"u8);

            // Voices
            var voicesCount = reader.ReadInt32();
            writer.Write("    ["u8);
            for (var v = 0; v < voicesCount; v++)
            {
                var voiceFlag = reader.ReadUInt32();
                writer.Write((byte)'(');
                switch (voiceFlag)
                {
                    case 0: writer.Write("voice_die"u8); break;
                    case 1: writer.Write("voice_hit"u8); break;
                    case 2: writer.Write("voice_grunt"u8); break;
                    case 3: writer.Write("voice_grunt_long"u8); break;
                    case 4: writer.Write("voice_yell"u8); break;
                    case 5: writer.Write("voice_warcry"u8); break;
                    case 6: writer.Write("voice_victory"u8); break;
                    case 7: writer.Write("voice_stun"u8); break;
                    default: writer.Write(voiceFlag); break;
                }

                reader.ReadLexem(out ReadOnlySpan<byte> soundName);
                writer.Write(", \""u8);
                writer.Write(soundName);
                writer.Write((byte)'"');
                writer.Write((byte)')');
                if (v != voicesCount - 1)
                    writer.Write((byte)',');
            }
            writer.WriteLine("],"u8);

            // Skeleton & scale
            reader.ReadLexem(out ReadOnlySpan<byte> skeletonName);
            reader.ReadLexem(out ReadOnlySpan<byte> scaleStr);
            writer.Write("    \""u8);
            writer.Write(skeletonName);
            writer.Write("\", "u8);
            writer.Write(scaleStr);
            writer.WriteLine(","u8);

            // Particle systems
            var psys1 = reader.ReadInt32();
            var psys2 = reader.ReadInt32();
            writer.Write("    "u8);
            if ((uint)psys1 < (uint)psysList.Count)
            {
                writer.Write("psys_"u8);
                writer.Write(psysList[psys1]);
            }
            else
            {
                writer.Write(psys1);
            }

            writer.Write(", "u8);
            if ((uint)psys2 < (uint)psysList.Count)
            {
                writer.Write("psys_"u8);
                writer.Write(psysList[psys2]);
            }
            else
            {
                writer.Write(psys2);
            }
            writer.WriteLine(","u8);

            // Constraints
            var constraintsCount = reader.ReadInt32();
            writer.Write("    ["u8);
            for (var i = 0; i < constraintsCount; i++)
            {
                var d1 = reader.ReadDouble();
                writer.Write("\n      ["u8);
                writer.Write(d1);
                writer.Write(", "u8);

                var op = reader.ReadInt32();
                switch (op)
                {
                    case 1:
                        writer.Write("comp_greater_than, "u8);
                        break;
                    case -1:
                        writer.Write("comp_less_than, "u8);
                        break;
                    default:
                        writer.Write(op);
                        writer.Write(", "u8);
                        break;
                }

                var pairsCount = reader.ReadInt32();
                for (var c = 0; c < pairsCount; c++)
                {
                    var dc1 = reader.ReadDouble();
                    var ic1 = reader.ReadInt32();
                    writer.Write((byte)'(');
                    writer.Write(dc1);
                    writer.Write(", "u8);
                    writer.Write(ic1);
                    writer.Write((byte)')');
                    if (c != pairsCount - 1)
                        writer.Write((byte)',');
                }
                writer.Write("],"u8);
            }
            writer.WriteLine("\n  ]),\n"u8);
        }

        writer.Write((byte)']');

        return skins;
    }
}