using System;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Flora
{
    public static bool IsTree(ulong flag) => (flag & 0x00400000UL) != 0;

    public static void WriteFlags(Utf8FileWriter writer, ulong flag)
    {
        var hasAny = false;
        var density = (uint)((flag & 0xFFFF00000000UL) >> 32);
        var lowFlags = (uint)(flag & 0xFFFFFFFFUL);
        var variant = (uint)(flag >> 48);

        if (density != 0)
        {
            writer.Write("density("u8);
            writer.Write(density);
            writer.Write((byte)')');
            hasAny = true;
        }

        if (variant != 0) //WSE2
        {
            if (hasAny)
                writer.Write((byte)'|');
            writer.Write("fkf_variant("u8);
            writer.Write(variant);
            writer.Write((byte)')');
            hasAny = true;
        }

        ReadOnlySpan<uint> flagMasks =
        [
            0x00000004, 0x00000008, 0x00000010, 0x00000020, 0x00000400,
            0x00000800, 0x00001000, 0x00002000, 0x00010000, 0x00020000,
            0x00040000, 0x00080000, 0x00100000, 0x00200000, 0x00400000,
            0x00800000, 0x01000000, 0x02000000, 0x04000000
        ];

        for (var i = 0; i < flagMasks.Length; i++)
        {
            if ((lowFlags & flagMasks[i]) == 0)
                continue;

            if (hasAny)
                writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("fkf_plain"u8); break;
                case 1: writer.Write("fkf_steppe"u8); break;
                case 2: writer.Write("fkf_snow"u8); break;
                case 3: writer.Write("fkf_desert"u8); break;
                case 4: writer.Write("fkf_plain_forest"u8); break;
                case 5: writer.Write("fkf_steppe_forest"u8); break;
                case 6: writer.Write("fkf_snow_forest"u8); break;
                case 7: writer.Write("fkf_desert_forest"u8); break;
                case 8: writer.Write("fkf_realtime_ligting"u8); break;
                case 9: writer.Write("fkf_point_up"u8); break;
                case 10: writer.Write("fkf_align_with_ground"u8); break;
                case 11: writer.Write("fkf_grass"u8); break;
                case 12: writer.Write("fkf_on_green_ground"u8); break;
                case 13: writer.Write("fkf_rock"u8); break;
                case 14: writer.Write("fkf_tree"u8); break;
                case 15: writer.Write("fkf_snowy"u8); break;
                case 16: writer.Write("fkf_guarantee"u8); break;
                case 17: writer.Write("fkf_speedtree"u8); break;
                case 18: writer.Write("fkf_has_colony_props"u8); break;
            }
            lowFlags ^= flagMasks[i];
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("flora_kinds.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_flora_kinds.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Flora);

        var count = reader.ReadInt32();
        for (var f = 0; f < count; f++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> id))
                break;

            var flag = reader.ReadUInt64();
            var numMeshes = reader.ReadInt32();

            writer.Write("  (\""u8);
            writer.Write(id);
            writer.Write("\", "u8);
            WriteFlags(writer, flag);
            writer.Write(", ["u8);

            if (IsTree(flag))
            {
                for (var m = 0; m < numMeshes; m++)
                {
                    reader.ReadLexem(out ReadOnlySpan<byte> meshName);
                    reader.ReadLexem(out ReadOnlySpan<byte> meshCollision);
                    reader.ReadLexem(out ReadOnlySpan<byte> altMeshName);
                    reader.ReadLexem(out ReadOnlySpan<byte> altCollision);

                    writer.Write("(\""u8);
                    writer.Write(meshName);
                    writer.Write("\", \""u8);
                    writer.Write(meshCollision);
                    writer.Write("\",(\""u8);
                    writer.Write(altMeshName);
                    writer.Write("\",\""u8);
                    writer.Write(altCollision);
                    writer.Write("\"))"u8);

                    if (m != numMeshes - 1)
                        writer.Write((byte)',');
                }
            }
            else
            {
                for (var m = 0; m < numMeshes; m++)
                {
                    reader.ReadLexem(out ReadOnlySpan<byte> meshName);
                    reader.ReadLexem(out ReadOnlySpan<byte> meshCollision);

                    writer.Write("[\""u8);
                    writer.Write(meshName);
                    writer.Write("\", \""u8);
                    writer.Write(meshCollision);
                    writer.Write("\"]"u8);

                    if (m != numMeshes - 1)
                        writer.Write((byte)',');
                }
            }

            writer.WriteLine("]),"u8);
        }

        writer.Write((byte)']');
    }
}
