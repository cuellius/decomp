using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core.Vanilla;

public static class Animations
{
    public static IReadOnlyList<byte[]> GetIdFromFile(string fileName)
    {
        if (!File.Exists(fileName))
            return [];

        using var reader = new TokenizingFileReader(fileName);
        var count = reader.ReadInt32();

        var animations = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out animations[i]))
                break;

            reader.SkipLexem(); // animFlags

            var sequencesCount = reader.ReadInt32();
            for (var s = 0; s < sequencesCount; s++)
            {
                // skip 10 lexems: duration, name, begin, end, flags, dd[0..4]
                for (var k = 0; k < 10; k++)
                    reader.SkipLexem();
            }
        }

        return animations;
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("actions.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_animations.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Animations);

        var count = reader.ReadInt32();
        var animations = new byte[count][];
        Span<double> dd = stackalloc double[5];

        for (var a = 0; a < count; a++)
        {
            if (!reader.ReadLexem(out animations[a]))
                break;

            var animFlags = reader.ReadUInt32();

            writer.Write("  [\""u8);
            writer.Write(animations[a]);
            writer.Write("\", "u8);
            Core.Animations.WriteFlags(writer, animFlags);
            writer.WriteLine(","u8);

            var sequencesCount = reader.ReadInt32();
            for (var s = 0; s < sequencesCount; s++)
            {
                var duration = reader.ReadDouble();
                reader.ReadLexem(out ReadOnlySpan<byte> seqName);
                var beginFrame = reader.ReadInt32();
                var endingFrame = reader.ReadInt32();
                var seqFlags = reader.ReadUInt32();

                writer.Write("    ["u8);
                writer.Write(duration);
                writer.Write(", \""u8);
                writer.Write(seqName);
                writer.Write("\", "u8);
                writer.Write(beginFrame);
                writer.Write(", "u8);
                writer.Write(endingFrame);
                writer.Write(", "u8);
                Core.Animations.WriteSequenceFlags(writer, seqFlags);

                var allZeroes = true;
                for (var d = 0; d < 5; d++)
                {
                    dd[d] = reader.ReadDouble();
                    if ((BitConverter.DoubleToInt64Bits(dd[d]) & long.MaxValue) != 0)
                        allZeroes = false;
                }

                if (!allZeroes)
                {
                    writer.Write(", "u8);
                    Core.Animations.WritePack(writer, (uint)dd[0]);
                    writer.Write(", ("u8);
                    writer.Write(dd[1]);
                    writer.Write(", "u8);
                    writer.Write(dd[2]);
                    writer.Write(", "u8);
                    writer.Write(dd[3]);
                    writer.Write("), "u8);
                    writer.Write(dd[4]);
                }

                writer.WriteLine("],"u8);
            }

            writer.WriteLine("  ],"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_animations.py", animations, "anim"u8);
        return animations;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
