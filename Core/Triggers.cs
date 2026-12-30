using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class Triggers
{
    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("triggers.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_triggers.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Triggers);

        reader.SkipLine(); // "triggersfile version 1"
        var count = reader.ReadInt32();

        for (var t = 0; t < count; t++)
        {
            var checkInterval = reader.ReadDouble();
            var delayInterval = reader.ReadDouble();
            var reArmInterval = reader.ReadDouble();

            writer.Write("  ("u8);
            ctx.WriteTriggerParam(writer, checkInterval);
            writer.Write(", "u8);
            ctx.WriteTriggerParam(writer, delayInterval);
            writer.Write(", "u8);
            ctx.WriteTriggerParam(writer, reArmInterval);
            writer.Write(",["u8);

            var conditionRecords = reader.ReadInt32();
            if (conditionRecords != 0)
            {
                writer.WriteLine();
                ctx.PrintStatement(reader, writer, conditionRecords, "    "u8);
                writer.Write("  "u8);
            }

            writer.Write("],\n  ["u8);

            var consequenceRecords = reader.ReadInt32();
            if (consequenceRecords != 0)
            {
                writer.WriteLine();
                ctx.PrintStatement(reader, writer, consequenceRecords, "    "u8);
                writer.Write("  "u8);
            }

            writer.WriteLine("]),\n"u8);
        }

        writer.Write((byte)']');
    }
}