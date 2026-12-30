using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core.Vanilla;

public static class Sounds
{
    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("sounds.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_sounds.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Sounds);

        reader.SkipLine(); // "soundsfile version 2"

        var samplesCount = reader.ReadInt32();
        var samples = new byte[samplesCount][];
        for (var s = 0; s < samplesCount; s++)
        {
            reader.ReadLexem(out samples[s]);
            reader.SkipLine(); 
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
            Core.Sounds.WriteFlags(writer, flag);
            writer.Write(", ["u8);

            var listCount = reader.ReadInt32();
            for (var l = 0; l < listCount; l++)
            {
                var sampleIdx = reader.ReadInt32();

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
