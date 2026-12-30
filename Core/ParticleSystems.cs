using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class ParticleSystems
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("particle_systems.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "particle_systemsfile version 1"
        var count = reader.ReadInt32();

        var particleSystems = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 5 ? rawId[5..] : rawId; // срезаем "psys_"
            particleSystems[i] = idSpan.ToArray();

            for (var j = 0; j < 37; j++)
                reader.SkipLexem();
        }

        return particleSystems;
    }

    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;

        if ((flag & 0x00000001) != 0) { writer.Write("psf_forced"u8); hasAny = true; }
        if ((flag & 0x00000002) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_always_emit"u8); hasAny = true; }
        if ((flag & 0x00000004) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_ignore_degrade_distance"u8); hasAny = true; }
        if ((flag & 0x00000010) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_global_emit_dir"u8); hasAny = true; }
        if ((flag & 0x00000020) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_emit_at_water_level"u8); hasAny = true; }

        /* correct processing psf_billboard_2d, psf_billboard_3d, and psf_billboard_drop: fix from YaseenAlali/warband-decomp */
        switch (flag & 0x00000300)
        {
            case 0x00000100:
                if (hasAny) writer.Write((byte)'|');
                writer.Write("psf_billboard_2d"u8);
                hasAny = true;
                break;
            case 0x00000200:
                if (hasAny) writer.Write((byte)'|');
                writer.Write("psf_billboard_3d"u8);
                hasAny = true;
                break;
            case 0x00000300:
                if (hasAny) writer.Write((byte)'|');
                writer.Write("psf_billboard_drop"u8);
                hasAny = true;
                break;
        }

        if ((flag & 0x00000400) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_turn_to_velocity"u8); hasAny = true; }
        if ((flag & 0x00001000) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_randomize_rotation"u8); hasAny = true; }
        if ((flag & 0x00002000) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_randomize_size"u8); hasAny = true; }
        if ((flag & 0x00010000) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_2d_turbulance"u8); hasAny = true; }
        if ((flag & 0x00020000) != 0) { if (hasAny) writer.Write((byte)'|'); writer.Write("psf_next_effect_is_lod"u8); hasAny = true; }

        var unknownBits = flag & ~0x00033733u;
        if (unknownBits != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.WriteFormatted($"0x{unknownBits:X8}");
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("particle_systems.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_particle_systems.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.ParticleSystems);

        reader.SkipLine(); // "particle_systemsfile version 1"
        var count = reader.ReadInt32();
        var particleSystems = new byte[count][];

        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 5 ? rawId[5..] : rawId;
            particleSystems[i] = idSpan.ToArray();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", "u8);

            var flag = reader.ReadUInt32();
            WriteFlags(writer, flag);

            reader.ReadLexem(out ReadOnlySpan<byte> meshName);
            writer.Write(", \""u8);
            writer.Write(meshName);
            writer.Write("\",\n   "u8);

            for (var j = 0; j < 6; j++)
            {
                writer.Write((byte)' ');
                writer.Write(reader.ReadDouble());
                writer.Write((byte)',');
            }
            writer.WriteLine();

            for (var j = 0; j < 5; j++)
            {
                var d0 = reader.ReadDouble();
                var d1 = reader.ReadDouble();
                writer.Write("    ("u8);
                writer.Write(d0);
                writer.Write(", "u8);
                writer.Write(d1);
                writer.Write("),"u8);

                d0 = reader.ReadDouble();
                d1 = reader.ReadDouble();
                writer.Write(" ("u8);
                writer.Write(d0);
                writer.Write(", "u8);
                writer.Write(d1);
                writer.WriteLine("),"u8);
            }

            for (var k = 0; k < 2; k++)
            {
                var v0 = reader.ReadDouble();
                var v1 = reader.ReadDouble();
                var v2 = reader.ReadDouble();
                writer.Write("    ("u8);
                writer.Write(v0);
                writer.Write(", "u8);
                writer.Write(v1);
                writer.Write(", "u8);
                writer.Write(v2);
                writer.WriteLine("),"u8);
            }

            var tail0 = reader.ReadDouble();
            var tail1 = reader.ReadDouble();
            var tail2 = reader.ReadDouble();

            writer.Write("    "u8);
            writer.Write(tail0);
            writer.WriteLine(","u8);
            writer.Write("    "u8);
            writer.Write(tail1);
            writer.Write(", "u8);
            writer.Write(tail2);
            writer.WriteLine("\n  ),\n"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_particle_systems.py", particleSystems, "psys"u8);
        return particleSystems;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
