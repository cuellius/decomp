using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class Scripts
{
    public static IReadOnlyList<byte[]> InitializeVariables(DecompilationContext ctx)
    {
        var path = ctx.ResolveFullFilePath("variables.txt");
        return File.Exists(path) ? TokenizingFileReader.ReadAllLines(path) : [];
    }

    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("scripts.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "scriptsfile version 1"
        var count = reader.ReadInt32();

        var scripts = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out scripts[i]))
                break;

            reader.SkipLexem(); // reserved/max_locals

            var recordsCount = reader.ReadInt32();
            for (var r = 0; r < recordsCount; r++)
            {
                reader.SkipLexem(); // opcode
                var paramsCount = reader.ReadInt32();
                for (var p = 0; p < paramsCount; p++)
                    reader.SkipLexem();
            }
        }

        return scripts;
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("scripts.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_scripts.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Scripts);

        reader.SkipLine(); // "scriptsfile version 1"
        var count = reader.ReadInt32();

        for (var s = 0; s < count; s++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> scriptName))
                break;

            reader.SkipLexem(); // reserved/max_locals
            var recordsCount = reader.ReadInt32();

            writer.Write("  (\""u8);
            writer.Write(scriptName);
            writer.Write("\",\n  [\n"u8);

            ctx.PrintStatement(reader, writer, recordsCount, "    "u8);

            writer.Write("  ]),\n\n"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_scripts.py", ctx.Procedures, "script"u8);
    }
}
