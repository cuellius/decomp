using System;
using System.IO;
using System.Text;
using Decomp.Core.IO;

namespace Decomp.Core.WSE2;

public static class Wse2ShaderDecompiler
{
    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;
        ReadOnlySpan<uint> flagMasks =
        [
            0x20, 0x80, 0x100, 0x1000, 0x2000, 0x8000, 0x10000, 0x20000,
            0x40000, 0x100000, 0x200000, 0x400000, 0x800000, 0x1000000,
            0x20000000, 0x80000000
        ];

        for (var i = 0; i < flagMasks.Length; i++)
        {
            var mask = flagMasks[i];
            if ((flag & mask) == 0)
                continue;

            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("shf_specular_enable"u8); break;
                case 1: writer.Write("shf_static_lighting"u8); break;
                case 2: writer.Write("shf_has_reflections"u8); break;
                case 3: writer.Write("shf_preshaded"u8); break;
                case 4: writer.Write("shf_uses_instancing"u8); break;
                case 5: writer.Write("shf_biased"u8); break;
                case 6: writer.Write("shf_always_fail"u8); break;
                case 7: writer.Write("shf_special"u8); break;
                case 8: writer.Write("shf_uses_dot3"u8); break;
                case 9: writer.Write("shf_uses_diffuse_map"u8); break;
                case 10: writer.Write("shf_uses_diffuse_2_map"u8); break;
                case 11: writer.Write("shf_uses_normal_map"u8); break;
                case 12: writer.Write("shf_uses_specular_map"u8); break;
                case 13: writer.Write("shf_uses_environment_map"u8); break;
                case 14: writer.Write("shf_uses_hlsl"u8); break;
                case 15: writer.Write("shf_uses_skinning"u8); break;
            }
            flag ^= mask;
        }

        if (flag != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.WriteFormatted($"0x{flag:X8}");
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void WriteQuality(Utf8FileWriter writer, uint quality)
    {
        var hasAny = false;
        ReadOnlySpan<uint> qualityMasks = [0x1000, 0x2000, 0x4000];

        for (var i = 0; i < qualityMasks.Length; i++)
        {
            var mask = qualityMasks[i];
            if ((quality & mask) == 0)
                continue;

            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("shrf_lo_quality"u8); break;
                case 1: writer.Write("shrf_mid_quality"u8); break;
                case 2: writer.Write("shrf_hi_quality"u8); break;
            }
            quality ^= mask;
        }

        if (quality != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.WriteFormatted($"0x{quality:X8}");
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void Decompile(DecompilationContext ctx, string inputPath = null)
    {
        var brfPath = inputPath ?? ctx.ResolveFullFilePath("core_shaders.brf");
        using var reader = new BinaryReader(File.OpenRead(brfPath), Encoding.ASCII);
        using var writer = new Utf8FileWriter(Path.Combine(ctx.OutputDirectory, "resource_shaders.py"));

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.ImprovedShaders);

        // 6 + 4 = 10 for "rfver "
        // 4 for 1 (int32)
        // 6 + 4 = 10 for "shader"
        reader.SkipBytes(24);
        var shadersCount = reader.ReadInt32();

        for (var s = 0; s < shadersCount; s++)
        {
            reader.ReadAsciiString(out var name);
            var flags = reader.ReadUInt32();
            var quality = reader.ReadUInt32();
            reader.ReadAsciiString(out var technique);
            reader.ReadAsciiString(out var technique2);

            var alternativesCount = reader.ReadInt32();

            writer.Write("  (\""u8);
            writer.Write(name);
            writer.Write("\", \""u8);
            writer.Write(technique);
            writer.Write("\", \""u8);
            writer.Write(technique2);
            writer.Write("\", "u8);
            WriteFlags(writer, flags);
            writer.Write(", "u8);
            WriteQuality(writer, quality);
            writer.Write(", ["u8);

            for (var i = 0; i < alternativesCount; i++)
            {
                if (i > 0)
                    writer.Write((byte)',');
                writer.Write((byte)'"');
                writer.Write(reader.ReadAsciiString());
                writer.Write((byte)'"');
            }

            _ = reader.ReadInt32(); //FUCKING MAGIC! (skip magic/version field)
            writer.WriteLine("]),"u8);
        }

        writer.WriteLine("]"u8);
    }
}
