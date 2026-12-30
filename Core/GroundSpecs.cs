using System;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class GroundSpecs
{
    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;

        if ((flag & 1) != 0)
        {
            writer.Write("gtf_overlay"u8);
            hasAny = true;
        }
        if ((flag & 2) != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("gtf_dusty"u8);
            hasAny = true;
        }
        if ((flag & 4) != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("gtf_has_color"u8);
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("ground_specs.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_ground_specs.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.GroundSpecs);

        while (reader.ReadLexem(out ReadOnlySpan<byte> id))
        {
            var flag = reader.ReadUInt32();
            if (!reader.ReadLexem(out ReadOnlySpan<byte> material))
                break;

            var uvScale = reader.ReadDouble();
            if (!reader.ReadLexem(out ReadOnlySpan<byte> multitexMaterialName))
                break;

            var c1 = reader.ReadDouble();
            var c2 = reader.ReadDouble();
            var c3 = reader.ReadDouble();

            writer.Write("  (\""u8);
            writer.Write(id);
            writer.Write("\", "u8);
            WriteFlags(writer, flag);
            writer.Write(", \""u8);
            writer.Write(material);
            writer.Write("\", "u8);
            writer.Write(uvScale);
            writer.Write(", \""u8);
            writer.Write(multitexMaterialName);
            writer.Write("\", ("u8);
            writer.Write(c1);
            writer.Write(", "u8);
            writer.Write(c2);
            writer.Write(", "u8);
            writer.Write(c3);
            writer.WriteLine(")),"u8);
        }

        writer.Write((byte)']');
    }
}
