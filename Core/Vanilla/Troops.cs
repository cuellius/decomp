using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core.Vanilla;

public static class Troops
{
    public static IReadOnlyList<byte[]> GetIdFromFile(string fileName)
    {
        if (!File.Exists(fileName))
            return [];

        using var reader = new TokenizingFileReader(fileName);
        reader.SkipLine(); // "troopsfile version 1"
        var count = reader.ReadInt32();

        var troops = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // срезаем "trp_"
            troops[i] = idSpan.ToArray();

            for (var j = 0; j < 162; j++)
                reader.SkipLexem();
        }

        return troops;
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("troops.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_troops.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Troops);

        var skinsList = ctx.Skins;
        for (var s = 0; s < skinsList.Count; s++)
        {
            writer.Write("tf_"u8);
            writer.Write(skinsList[s]);
            writer.Write(" = "u8);
            writer.WriteLine(s);
        }
        writer.WriteLine("\ntroops = ["u8);

        reader.SkipLine(); // "troopsfile version 1"
        var count = reader.ReadInt32();

        var troops = new byte[count][];
        var upgrades = new List<(int TroopIdx, int Up1, int Up2)>(count / 2);
        Span<int> wp = stackalloc int[7];

        var factionsList = ctx.Factions;
        var itemsList = ctx.Items;
        var skillsList = ctx.Skills;

        for (var t = 0; t < count; t++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawName) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawPlural))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            troops[t] = idSpan.ToArray();

            writer.Write("  [\""u8);
            writer.Write(idSpan);
            writer.Write("\", \""u8);
            writer.WriteReplaced(rawName, (byte)'_', (byte)' ');
            writer.Write("\", \""u8);
            writer.WriteReplaced(rawPlural, (byte)'_', (byte)' ');
            writer.Write("\", "u8);

            var flag = reader.ReadUInt32();
            Core.Troops.WriteFlags(ctx, writer, flag);
            writer.Write(", "u8);

            var scene = reader.ReadUInt32();
            if (scene == 0)
                writer.Write((byte)'0');
            else
                Core.Troops.WriteScene(ctx, writer, scene);

            reader.ReadLexem(out ReadOnlySpan<byte> reserved);
            writer.Write(", "u8);
            writer.Write(reserved);
            writer.Write(", "u8);

            var factionIdx = reader.ReadInt32();
            if (factionIdx > 0 && factionIdx < factionsList.Count)
            {
                writer.Write("fac_"u8);
                writer.Write(factionsList[factionIdx]);
            }
            else
            {
                writer.Write(factionIdx);
            }

            writer.WriteLine(","u8);

            var up1 = reader.ReadInt32();
            var up2 = reader.ReadInt32();
            if (up1 != 0)
                upgrades.Add((t, up1, up2));

            // Inventory (64 slots, each containing 2 numbers: item_id and item_modifier/0)
            writer.Write("  ["u8);
            var firstItem = true;
            for (var i = 0; i < 64; i++)
            {
                var itemIdx = reader.ReadInt32();
                reader.SkipLexem(); // skip 0

                if (itemIdx == -1)
                    continue;

                if (!firstItem)
                    writer.Write((byte)',');
                firstItem = false;

                if ((uint)itemIdx < (uint)itemsList.Count)
                {
                    writer.Write("itm_"u8);
                    writer.Write(itemsList[itemIdx]);
                }
                else
                {
                    writer.Write(itemIdx);
                }
            }
            writer.WriteLine("],"u8);

            // Attributes & Level
            var str = reader.ReadInt32();
            var agi = reader.ReadInt32();
            var intl = reader.ReadInt32();
            var cha = reader.ReadInt32();
            var lvl = reader.ReadInt32();

            writer.Write("  strength("u8);
            writer.Write(str);
            writer.Write(")|agility("u8);
            writer.Write(agi);
            writer.Write(")|intellect("u8);
            writer.Write(intl);
            writer.Write(")|charisma("u8);
            writer.Write(cha);
            writer.Write(")|level("u8);
            writer.Write(lvl);
            writer.Write("), "u8);

            // Weapon proficiencies (7 numbers)
            for (var i = 0; i < 7; i++)
                wp[i] = reader.ReadInt32();

            if (wp[0] == wp[1] && wp[1] == wp[2] && wp[2] == wp[3] && wp[3] == wp[4] && wp[4] == wp[5])
            {
                writer.Write("wp("u8);
                writer.Write(wp[0]);
            }
            else if (wp[0] == wp[1] && wp[1] == wp[2])
            {
                writer.Write("wpe("u8);
                writer.Write(wp[0]);
                writer.Write((byte)',');
                writer.Write(wp[3]);
                writer.Write((byte)',');
                writer.Write(wp[4]);
                writer.Write((byte)',');
                writer.Write(wp[5]);
            }
            else
            {
                writer.Write("wpex("u8);
                writer.Write(wp[0]);
                writer.Write((byte)',');
                writer.Write(wp[1]);
                writer.Write((byte)',');
                writer.Write(wp[2]);
                writer.Write((byte)',');
                writer.Write(wp[3]);
                writer.Write((byte)',');
                writer.Write(wp[4]);
                writer.Write((byte)',');
                writer.Write(wp[5]);
            }

            writer.Write((byte)')');

            if (wp[6] != 0)
            {
                writer.Write("|wp_firearm("u8);
                writer.Write(wp[6]);
                writer.Write((byte)')');
            }
            writer.Write(", "u8);

            // Skills (6 DWORDs of 8 nibbles each = 48 skills)
            var hasKnow = false;
            for (var x = 0; x < 6; x++)
            {
                var dword = reader.ReadUInt32();
                if (dword == 0)
                    continue;

                for (var q = 0; q < 8; q++)
                {
                    var level = 0xF & (dword >> (q << 2));
                    var skillIdx = (x << 3) + q;
                    if (level != 0 && (uint)skillIdx < (uint)skillsList.Count)
                    {
                        if (hasKnow)
                            writer.Write((byte)'|');
                        hasKnow = true;

                        writer.Write("knows_"u8);
                        writer.Write(skillsList[skillIdx]);
                        writer.Write((byte)'_');
                        writer.Write(level);
                    }
                }
            }

            if (!hasKnow)
                writer.Write((byte)'0');

            // Face keys (2 x 4 UInt64)
            ulong f10 = reader.ReadUInt64(), f11 = reader.ReadUInt64(), f12 = reader.ReadUInt64(), f13 = reader.ReadUInt64();
            ulong f20 = reader.ReadUInt64(), f21 = reader.ReadUInt64(), f22 = reader.ReadUInt64(), f23 = reader.ReadUInt64();

            writer.WriteLineFormatted($",0x{f10:x16}{f11:x16}{f12:x16}{f13:x16}, 0x{f20:x16}{f21:x16}{f22:x16}{f23:x16}],");
        }

        writer.WriteLine((byte)']');

        foreach (var (troopIdx, up1, up2) in upgrades)
        {
            if (up2 != 0)
            {
                writer.Write("upgrade2(troops,"u8);
                WriteTroopRef(writer, troops, troopIdx);
                writer.Write((byte)',');
                WriteTroopRef(writer, troops, up1);
                writer.Write((byte)',');
                WriteTroopRef(writer, troops, up2);
            }
            else
            {
                writer.Write("upgrade(troops,"u8);
                WriteTroopRef(writer, troops, troopIdx);
                writer.Write((byte)',');
                WriteTroopRef(writer, troops, up1);
            }

            writer.WriteLine(")"u8);
        }

        ctx.GenerateId("ID_troops.py", troops, "trp"u8);
        return troops;

        // We print upgrade / upgrade2 based on the already fully assembled troops[] array.
        static void WriteTroopRef(Utf8FileWriter w, IReadOnlyList<byte[]> allTroops, int id)
        {
            if ((uint)id < (uint)allTroops.Count)
            {
                w.Write((byte)'"');
                w.Write(allTroops[id]);
                w.Write((byte)'"');
            }
            else
            {
                w.Write(id);
            }
        }
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
