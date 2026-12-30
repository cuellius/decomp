using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class Dialogs
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var path = ctx.ResolveFullFilePath("dialog_states.txt");
        return File.Exists(path) ? TokenizingFileReader.ReadAllLines(path) : [];
    }

    public static void WriteDialogStates(DecompilationContext ctx) =>
        ctx.GenerateIdMandatory("wse2_header_common_addon_dialog_states.py", ctx.DialogStates, "dlg"u8);

    public static void WriteDialogPartner(DecompilationContext ctx, Utf8FileWriter writer, uint dialogPartner)
    {
        var hasAny = false;

        var repeat = (dialogPartner & 0x00007000) >> 12;
        if (repeat != 0)
        {
            hasAny = true;
            switch (repeat - 1)
            {
                case 0: writer.Write("repeat_for_factions"u8); break;
                case 1: writer.Write("repeat_for_parties"u8); break;
                case 2: writer.Write("repeat_for_troops"u8); break;
                case 3: writer.Write("repeat_for_100"u8); break;
                case 4: writer.Write("repeat_for_1000"u8); break;
            }
        }

        ReadOnlySpan<int> partnerMasks = [0x00010000, 0x00020000, 0x00040000, 0x00080000];
        for (var i = 0; i < 4; i++)
        {
            if ((partnerMasks[i] & dialogPartner) == 0)
                continue;

            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("plyr"u8); break;
                case 1: writer.Write("party_tpl"u8); break;
                case 2: writer.Write("auto_proceed"u8); break;
                case 3: writer.Write("multi_line"u8); break;
            }
        }

        // ReSharper disable once InconsistentNaming
        const uint PARTY_TPL = 0x00020000;
        var partner = dialogPartner & 0x00000FFF;
        if (partner == 0x00000FFF)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("anyone"u8);
            hasAny = true;
        }
        else if (partner != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            if ((dialogPartner & PARTY_TPL) != 0)
            {
                var ptempsList = ctx.PTemps;
                if ((int)partner < ptempsList.Count)
                {
                    writer.Write("pt_"u8);
                    writer.Write(ptempsList[(int)partner]);
                }
                else
                {
                    writer.Write(partner);
                }
            }
            else
            {
                var troopsList = ctx.Troops;
                if ((int)partner < troopsList.Count)
                {
                    writer.Write("trp_"u8);
                    writer.Write(troopsList[(int)partner]);
                }
                else
                {
                    writer.Write(partner);
                }
            }
        }

        var other = (dialogPartner & 0xFFF00000) >> 20;
        if (other != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            var troopsList = ctx.Troops;
            if ((int)other < troopsList.Count)
            {
                writer.Write("other(trp_"u8);
                writer.Write(troopsList[(int)other]);
            }
            else
            {
                writer.Write("other("u8);
                writer.Write(other);
            }

            writer.Write((byte)')');
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("conversation.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_dialogs.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Dialogs);

        reader.SkipLine(); // "dialogsfile version 2"
        var count = reader.ReadInt32();
        var statesList = ctx.DialogStates;

        for (var t = 0; t < count; t++)
        {
            if (!reader.SkipLexem()) // dialog id ("dlga_...")
                break;

            var dialogPartner = reader.ReadUInt32();
            var startingState = reader.ReadInt32();

            writer.Write("  ["u8);
            WriteDialogPartner(ctx, writer, dialogPartner);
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
            writer.WriteReplacedEscaped(dialogText, (byte)'_', (byte)' ');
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

            if (reader.ReadLexem(out ReadOnlySpan<byte> voiceOver) && !voiceOver.SequenceEqual("NO_VOICEOVER"u8))
            {
                writer.Write(",\n    [\""u8);
                writer.Write(voiceOver);
                writer.Write("\"]"u8);
            }

            writer.WriteLine("],\n"u8);
        }

        writer.Write((byte)']');
    }
}
