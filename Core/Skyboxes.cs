using System;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Skyboxes
{
    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        var time = flag & 0xF;
        var clouds = (flag & 0xF0) >> 4;
        var shadow = flag & 0xF0000000;

        switch (time)
        {
            case 3: writer.Write("sf_mask|"u8); break;
            case 2: writer.Write("sf_night|"u8); break;
            case 1: writer.Write("sf_dawn|"u8); break;
            case 0: writer.Write("sf_day|"u8); break;
        }

        writer.Write("sf_clouds_"u8);
        writer.Write(clouds);

        switch (shadow)
        {
            case 0x10000000:
                writer.Write("|sf_no_shadows"u8);
                break;
            case 0x20000000:
                writer.Write("|sf_HDR"u8);
                break;
            case 0x30000000:
                writer.Write("|sf_no_shadows|sf_HDR"u8);
                break;
        }
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("skyboxes.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_skyboxes.py");
        // ReSharper restore StringLiteralTypo

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Skyboxes);

        var count = reader.ReadInt32();
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> id))
                break;

            var flags = reader.ReadUInt32();

            writer.Write("  (\""u8);
            writer.Write(id);
            writer.Write("\", "u8);
            WriteFlags(writer, flags);
            writer.Write((byte)',');

            for (var j = 0; j < 3; j++)
            {
                writer.Write((byte)' ');
                writer.Write(reader.ReadDouble());
                writer.Write((byte)',');
            }

            reader.ReadLexem(out ReadOnlySpan<byte> meshName);
            writer.Write(" \""u8);
            writer.Write(meshName);
            writer.Write("\","u8);

            for (var j = 0; j < 3; j++)
            {
                var v0 = reader.ReadDouble();
                var v1 = reader.ReadDouble();
                var v2 = reader.ReadDouble();

                writer.Write(" ("u8);
                writer.Write(v0);
                writer.Write(", "u8);
                writer.Write(v1);
                writer.Write(", "u8);
                writer.Write(v2);
                writer.Write("),"u8);
            }

            var tailFloat = reader.ReadDouble();
            var tailHex = reader.ReadUInt32();

            writer.Write(" ("u8);
            writer.Write(tailFloat);
            writer.WriteLineFormatted($", 0x{tailHex:X8})),");
        }

        writer.Write((byte)']');
    }
}
