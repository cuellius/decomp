using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class TableauMaterials
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("tableau_materials.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        var count = reader.ReadInt32();

        var tableaus = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // cut "tab_"
            tableaus[i] = idSpan.ToArray();

            // skip flags, sample_material_name, and 6 int-parameters (8 lexems)
            for (var j = 0; j < 8; j++)
                reader.SkipLexem();

            var recordsCount = reader.ReadInt32();
            for (var r = 0; r < recordsCount; r++)
            {
                reader.SkipLexem(); // opcode
                var paramsCount = reader.ReadInt32();
                for (var p = 0; p < paramsCount; p++)
                    reader.SkipLexem();
            }
        }

        return tableaus;
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("tableau_materials.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_tableau_materials.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.TableauMaterials);

        var count = reader.ReadInt32();

        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            var flags = reader.ReadUInt32();
            reader.ReadLexem(out ReadOnlySpan<byte> materialName);

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", "u8);
            writer.Write(flags);
            writer.Write(", \""u8);
            writer.Write(materialName);
            writer.Write("\", "u8);

            for (var j = 0; j < 6; j++)
            {
                writer.Write((byte)' ');
                writer.Write(reader.ReadInt32());
                writer.Write((byte)',');
            }

            writer.WriteLine("\n  ["u8);
            var recordsCount = reader.ReadInt32();
            ctx.PrintStatement(reader, writer, recordsCount, "    "u8);
            writer.WriteLine("  ]),\n"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_tableau_materials.py", ctx.Tableaus, "tableau"u8);
    }
}
