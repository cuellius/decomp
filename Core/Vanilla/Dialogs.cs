using System;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core.Vanilla;

public static class Dialogs
{
    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("conversation.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_dialogs.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Dialogs);

        reader.SkipLine(); // "dialogsfile version 1"
        var count = reader.ReadInt32();
        var statesList = ctx.DialogStates;

        for (var t = 0; t < count; t++)
        {
            if (!reader.SkipLexem()) // dialog id ("dlga_...")
                break;

            var dialogPartner = reader.ReadUInt32();
            var startingState = reader.ReadInt32();

            writer.Write("  ["u8);
            Core.Dialogs.WriteDialogPartner(ctx, writer, dialogPartner);
            writer.Write(", "u8);

            if ((uint)startingState < (uint)statesList.Count)
            {
                writer.Write((byte)'"');
                writer.Write(statesList[startingState]);
                writer.Write((byte)'"');
            }
            else
            {
                writer.Write(startingState);
            }

            writer.Write(",\n    ["u8);

            var conditionsCount = reader.ReadInt32();
            if (conditionsCount != 0)
            {
                writer.WriteLine();
                ctx.PrintStatement(reader, writer, conditionsCount, "      "u8);
                writer.WriteLine("    ],"u8);
            }
            else
            {
                writer.WriteLine("],"u8);
            }

            reader.ReadLexem(out ReadOnlySpan<byte> dialogText);
            writer.Write("    \""u8);
            writer.WriteReplaced(dialogText, (byte)'_', (byte)' ');
            writer.WriteLine("\","u8);

            var endingState = reader.ReadInt32();
            writer.Write("    "u8);
            if ((uint)endingState < (uint)statesList.Count)
            {
                writer.Write((byte)'"');
                writer.Write(statesList[endingState]);
                writer.Write((byte)'"');
            }
            else
            {
                writer.Write(endingState);
            }

            writer.Write(",\n    ["u8);

            var consequencesCount = reader.ReadInt32();
            if (consequencesCount != 0)
            {
                writer.WriteLine();
                ctx.PrintStatement(reader, writer, consequencesCount, "      "u8);
                writer.Write("    ]"u8);
            }
            else
            {
                writer.Write((byte)']');
            }

            writer.WriteLine("],\n"u8);
        }

        writer.Write((byte)']');
    }
}
