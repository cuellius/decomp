using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class SimpleTriggers
{
    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("simple_triggers.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_simple_triggers.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.SimpleTriggers);

        reader.SkipLine(); // "simple_triggers_file version 1"
        var count = reader.ReadInt32();

        for (var t = 0; t < count; t++)
        {
            var interval = reader.ReadDouble();
            writer.Write("  ("u8);
            ctx.WriteTriggerParam(writer, interval);
            writer.Write(",\n  ["u8);

            var recordsCount = reader.ReadInt32();
            if (recordsCount != 0)
            {
                writer.WriteLine();
                ctx.PrintStatement(reader, writer, recordsCount, "    "u8);
                writer.Write("  "u8);
            }

            writer.Write("]),\n\n"u8);
        }

        writer.Write((byte)']');
    }
}