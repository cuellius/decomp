using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Postfx
{
    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        // ReSharper disable StringLiteralTypo
        var inputPath = ctx.ResolveFullFilePath("postfx.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_postfx.py");
        // ReSharper restore StringLiteralTypo

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Postfx);

        reader.SkipLine(); // "postfx_paramsfile version 1"
        var count = reader.ReadInt32();
        var postfxList = new byte[count][];

        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // cut "pfx_"
            postfxList[i] = idSpan.ToArray();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write((byte)'"');

            var flag = reader.ReadUInt32();
            if (flag == 1)
            {
                writer.Write(", fxf_highhdr"u8);
            }
            else
            {
                writer.Write(", "u8);
                writer.Write(flag);
            }

            var opType = reader.ReadInt32();
            writer.Write(", "u8);
            writer.Write(opType);
            writer.Write((byte)',');

            for (var p = 0; p < 3; p++)
            {
                var d1 = reader.ReadDouble();
                var d2 = reader.ReadDouble();
                var d3 = reader.ReadDouble();
                var d4 = reader.ReadDouble();

                writer.Write(" ["u8);
                writer.Write(d1);
                writer.Write(", "u8);
                writer.Write(d2);
                writer.Write(", "u8);
                writer.Write(d3);
                writer.Write(", "u8);
                writer.Write(d4);
                writer.Write((byte)']');
                if (p < 2)
                    writer.Write((byte)',');
            }

            writer.WriteLine("),"u8);
        }

        writer.Write((byte)']');

        // ReSharper disable once StringLiteralTypo
        ctx.GenerateId("ID_postfx_params.py", postfxList, "pfx"u8);
        return postfxList;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
