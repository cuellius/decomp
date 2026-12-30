using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Sounds
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("sounds.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "soundsfile version 3"

        var samplesCount = reader.ReadInt32();
        for (var i = 0; i < 2 * samplesCount; i++)
            reader.SkipLexem(); // skip sample ("sample.ogg flags")

        var soundsCount = reader.ReadInt32();
        var sounds = new byte[soundsCount][];

        for (var i = 0; i < soundsCount; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // cut "snd_"
            sounds[i] = idSpan.ToArray();
            reader.SkipLine();
        }

        return sounds;
    }

    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;

        if ((flag & 0x00100000) != 0)
        {
            writer.Write("sf_always_send_via_network"u8);
            hasAny = true;
            flag ^= 0x00100000;
        }

        if ((flag & 0x01000000) != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("sf_use_next_for_far"u8);
            hasAny = true;
            flag ^= 0x01000000;
        }

        var priority = (flag & 0xF0) >> 4;
        var vol = (flag & 0xF00) >> 8;

        if ((flag & 1) != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("sf_2d"u8);
            hasAny = true;
        }
        if ((flag & 2) != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("sf_looping"u8);
            hasAny = true;
        }
        if ((flag & 4) != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("sf_start_at_random_pos"u8);
            hasAny = true;
        }
        if ((flag & 8) != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("sf_stream_from_hd"u8);
            hasAny = true;
        }

        if (priority != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("sf_priority_"u8);
            writer.Write(priority);
            hasAny = true;
        }

        if (vol != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("sf_vol_"u8);
            writer.Write(vol);
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("sounds.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_sounds.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Sounds);

        reader.SkipLine(); // "soundsfile version 3"

        var samplesCount = reader.ReadInt32();
        var samples = new byte[samplesCount][];
        for (var s = 0; s < samplesCount; s++)
        {
            reader.ReadLexem(out samples[s]);
            reader.SkipLine(); // skip sample flags at the end of the line 
        }

        var soundsCount = reader.ReadInt32();
        var sounds = new byte[soundsCount][];

        for (var s = 0; s < soundsCount; s++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            sounds[s] = idSpan.ToArray();

            var flag = reader.ReadUInt32();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", "u8);
            WriteFlags(writer, flag);
            writer.Write(", ["u8);

            var listCount = reader.ReadInt32();
            for (var l = 0; l < listCount; l++)
            {
                var sampleIdx = reader.ReadInt32();
                reader.SkipLexem(); // skip reserved 0

                if ((uint)sampleIdx < (uint)samples.Length)
                {
                    writer.Write((byte)'"');
                    writer.Write(samples[sampleIdx]);
                    writer.Write((byte)'"');
                }
                else
                {
                    writer.Write(sampleIdx);
                }

                if (l < listCount - 1)
                    writer.Write(", "u8);
            }

            writer.WriteLine("]),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_sounds.py", sounds, "snd"u8);
        return sounds;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
