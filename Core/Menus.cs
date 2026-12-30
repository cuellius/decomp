using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class Menus
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("menus.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "menusfile version 1"
        var count = reader.ReadInt32();

        var menus = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 5 ? rawId[5..] : rawId; // cut "menu_"
            menus[i] = idSpan.ToArray();

            // skip flags, menuText, meshName
            reader.SkipLexem();
            reader.SkipLexem();
            reader.SkipLexem();

            var recordsCount = reader.ReadInt32();
            for (var r = 0; r < recordsCount; r++)
            {
                reader.SkipLexem(); // opcode
                var paramsCount = reader.ReadInt32();
                for (var p = 0; p < paramsCount; p++)
                    reader.SkipLexem();
            }

            var optionsCount = reader.ReadInt32();
            for (var j = 0; j < optionsCount; j++)
            {
                reader.SkipLexem(); // option id ("mno_...")

                recordsCount = reader.ReadInt32();
                for (var r = 0; r < recordsCount; r++)
                {
                    reader.SkipLexem(); // opcode
                    var paramsCount = reader.ReadInt32();
                    for (var p = 0; p < paramsCount; p++)
                        reader.SkipLexem();
                }

                reader.SkipLexem(); // option text

                recordsCount = reader.ReadInt32();
                for (var r = 0; r < recordsCount; r++)
                {
                    reader.SkipLexem(); // opcode
                    var paramsCount = reader.ReadInt32();
                    for (var p = 0; p < paramsCount; p++)
                        reader.SkipLexem();
                }

                reader.SkipLexem(); // door name
            }
        }

        return menus;
    }

    public static void WriteFlags(Utf8FileWriter writer, ulong flag)
    {
        var hasAny = false;
        var menuFlag = (uint)(flag & 0x00000000FFFFFFFFUL);
        var menuColor = (uint)(flag >> 32);

        if (menuColor != 0)
        {
            writer.WriteFormatted($"menu_text_color(0x{menuColor:X8})");
            hasAny = true;
        }

        ReadOnlySpan<uint> flagMasks = [0x00000001, 0x00000010, 0x00000100, 0x00000200, 0x00001000];
        for (var f = 0; f < flagMasks.Length; f++)
        {
            if ((menuFlag & flagMasks[f]) == 0)
                continue;

            if (hasAny)
                writer.Write((byte)'|');
            hasAny = true;

            switch (f)
            {
                case 0: writer.Write("mnf_join_battle"u8); break;
                case 1: writer.Write("mnf_auto_enter"u8); break;
                case 2: writer.Write("mnf_enable_hot_keys"u8); break;
                case 3: writer.Write("mnf_disable_all_keys"u8); break;
                case 4: writer.Write("mnf_scale_picture"u8); break;
            }
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("menus.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_game_menus.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Menus);

        reader.SkipLine(); // "menusfile version 1"
        var count = reader.ReadInt32();

        for (var m = 0; m < count; m++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawMenuId))
                break;

            var menuIdSpan = rawMenuId.Length > 5 ? rawMenuId[5..] : rawMenuId;
            var menuFlags = reader.ReadUInt64();

            writer.Write("  (\""u8);
            writer.Write(menuIdSpan);
            writer.Write("\", "u8);
            WriteFlags(writer, menuFlags);
            writer.WriteLine(","u8);

            reader.ReadLexem(out ReadOnlySpan<byte> menuText);
            writer.Write("    \""u8);
            writer.WriteReplacedEscaped(menuText, (byte)'_', (byte)' ');
            writer.WriteLine("\","u8);

            reader.ReadLexem(out ReadOnlySpan<byte> meshName);
            writer.Write("    \""u8);
            writer.Write(meshName);
            writer.WriteLine("\","u8);

            var recordsCount = reader.ReadInt32();
            if (recordsCount != 0)
            {
                writer.WriteLine("    ["u8);
                ctx.PrintStatement(reader, writer, recordsCount, "      "u8);
                writer.WriteLine("    ],"u8);
            }
            else
            {
                writer.WriteLine("    [],"u8);
            }

            var optionsCount = reader.ReadInt32();
            writer.WriteLine("    ["u8);

            for (var i = 0; i < optionsCount; i++)
            {
                reader.ReadLexem(out ReadOnlySpan<byte> rawOptionId);
                var optionIdSpan = rawOptionId.Length > 4 ? rawOptionId[4..] : rawOptionId; // cut "mno_"

                writer.Write("      (\""u8);
                writer.Write(optionIdSpan);
                writer.WriteLine("\","u8);

                recordsCount = reader.ReadInt32();
                if (recordsCount != 0)
                {
                    writer.WriteLine("      ["u8);
                    ctx.PrintStatement(reader, writer, recordsCount, "        "u8);
                    writer.WriteLine("      ],"u8);
                }
                else
                {
                    writer.WriteLine("      [],"u8);
                }

                reader.ReadLexem(out ReadOnlySpan<byte> optionText);
                writer.Write("      \""u8);
                writer.WriteReplacedEscaped(optionText, (byte)'_', (byte)' ');
                writer.WriteLine("\","u8);

                recordsCount = reader.ReadInt32();
                if (recordsCount != 0)
                {
                    writer.WriteLine("      ["u8);
                    ctx.PrintStatement(reader, writer, recordsCount, "        "u8);
                    writer.WriteLine("      ]"u8);
                }
                else
                {
                    writer.WriteLine("      []"u8);
                }

                reader.ReadLexem(out ReadOnlySpan<byte> doorName);
                if (doorName is not [(byte)'.'])
                {
                    writer.Write(",\n      \""u8);
                    writer.Write(doorName);
                    writer.WriteLine("\""u8);
                }

                writer.Write("      ),\n"u8);

                if (optionsCount - i - 1 != 0)
                    writer.WriteLine();
            }

            writer.WriteLine("    ],"u8);

            if (optionsCount == 0)
                writer.WriteLine("    [],"u8);

            writer.WriteLine("  ),\n"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_menus.py", ctx.Menus, "menu"u8);
    }
}