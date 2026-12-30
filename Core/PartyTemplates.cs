using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class PartyTemplates
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("party_templates.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "partytemplatesfile version 1"
        var count = reader.ReadInt32();

        var ptemps = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 3 ? rawId[3..] : rawId; // cut "pt_"
            ptemps[i] = idSpan.ToArray();

            // Skip: name, flags, menu, faction, personality (5 tokens)
            for (var j = 0; j < 5; j++)
                reader.SkipLexem();

            // 6 unit stack slots (if troop == -1, only a single -1 value follows; otherwise, 4 values ​​follow)
            for (var s = 0; s < 6; s++)
            {
                var troopIdx = reader.ReadInt32();
                if (troopIdx == -1)
                    continue;

                reader.SkipLexem(); // min
                reader.SkipLexem(); // max
                reader.SkipLexem(); // memberFlag
            }
        }

        return ptemps;
    }

    public static void WriteFlags(DecompilationContext ctx, Utf8FileWriter writer, ulong flag)
    {
        var hasAny = false;
        var icon = (ushort)(flag & 0xFF);
        var carriesGoods = (ushort)((flag & 0x00FF000000000000UL) >> 48);
        var carriesGold = (ushort)((flag & 0xFF00000000000000UL) >> 56);

        if (icon != 0)
        {
            var iconsList = ctx.MapIcons;
            if (icon < iconsList.Count)
            {
                writer.Write("icon_"u8);
                writer.Write(iconsList[icon]);
            }
            else
            {
                writer.Write(icon);
            }
            hasAny = true;
        }

        if (carriesGoods != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("carries_goods("u8);
            writer.Write(carriesGoods);
            writer.Write((byte)')');
            hasAny = true;
        }

        if (carriesGold != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("carries_gold("u8);
            writer.Write(carriesGold);
            writer.Write((byte)')');
            hasAny = true;
        }

        ReadOnlySpan<uint> flagMasks =
        [
            0x00000100, 0x00000200, 0x00000400, 0x00001000, 0x00002000,
            0x00004000, 0x00010000, 0x00020000, 0x00040000, 0x00080000,
            0x00100000, 0x00200000, 0x00400000, 0x02000000, 0x04000000
        ];

        var lowFlags = (uint)flag;
        for (var i = 0; i < flagMasks.Length; i++)
        {
            if ((lowFlags & flagMasks[i]) == 0)
                continue;

            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("pf_disabled"u8); break;
                case 1: writer.Write("pf_is_ship"u8); break;
                case 2: writer.Write("pf_is_static"u8); break;
                case 3: writer.Write("pf_label_medium"u8); break;
                case 4: writer.Write("pf_label_large"u8); break;
                case 5: writer.Write("pf_always_visible"u8); break;
                case 6: writer.Write("pf_default_behavior"u8); break;
                case 7: writer.Write("pf_auto_remove_in_town"u8); break;
                case 8: writer.Write("pf_quest_party"u8); break;
                case 9: writer.Write("pf_no_label"u8); break;
                case 10: writer.Write("pf_limit_members"u8); break;
                case 11: writer.Write("pf_hide_defenders"u8); break;
                case 12: writer.Write("pf_show_faction"u8); break;
                case 13: writer.Write("pf_dont_attack_civilians"u8); break;
                case 14: writer.Write("pf_civilian"u8); break;
            }
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void WritePersonality(Utf8FileWriter writer, uint personality)
    {
        switch (personality)
        {
            case 0x89:
                writer.Write("soldier_personality"u8);
                return;
            case 0x07:
                writer.Write("merchant_personality"u8);
                return;
            case 0x0B:
                writer.Write("escorted_merchant_personality"u8);
                return;
            case 0x138:
                writer.Write("bandit_personality"u8);
                return;
        }

        var hasAny = false;
        if ((personality & 0x100) != 0)
        {
            writer.Write("banditness"u8);
            hasAny = true;
        }

        var courage = personality & 0xF;
        var aggressiveness = (personality & 0xF0) >> 4;

        if (courage is >= 4 and <= 15)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("courage_"u8);
            writer.Write(courage);
            hasAny = true;
        }

        if (aggressiveness is > 0 and <= 15)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("aggressiveness_"u8);
            writer.Write(aggressiveness);
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("party_templates.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_party_templates.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.PartyTemplates);

        reader.SkipLine(); // "partytemplatesfile version 1"
        var count = reader.ReadInt32();

        var ptemps = new byte[count][];
        var factionsList = ctx.Factions;
        var troopsList = ctx.Troops;

        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawName))
                break;

            var idSpan = rawId.Length > 3 ? rawId[3..] : rawId;
            ptemps[i] = idSpan.ToArray();

            var flag = reader.ReadUInt64();
            var menuIdx = reader.ReadInt32();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", \""u8);
            writer.Write(rawName);
            writer.Write("\", "u8);
            WriteFlags(ctx, writer, flag);
            writer.Write(", "u8);
            writer.Write(menuIdx);

            var factionIdx = reader.ReadInt32();
            writer.Write(", "u8);
            if ((uint)factionIdx < (uint)factionsList.Count)
            {
                writer.Write("fac_"u8);
                writer.Write(factionsList[factionIdx]);
            }
            else
            {
                writer.Write(factionIdx);
            }

            var personality = reader.ReadUInt32();
            writer.Write(", "u8);
            WritePersonality(writer, personality);
            writer.Write(", ["u8);

            var firstStack = true;
            for (var s = 0; s < 6; s++)
            {
                var troopIdx = reader.ReadInt32();
                if (troopIdx == -1)
                    continue;

                var minTroops = reader.ReadInt32();
                var maxTroops = reader.ReadInt32();
                var memberFlag = reader.ReadUInt32();

                if (!firstStack)
                    writer.Write((byte)',');
                firstStack = false;

                writer.Write((byte)'(');
                if ((uint)troopIdx < (uint)troopsList.Count)
                {
                    writer.Write("trp_"u8);
                    writer.Write(troopsList[troopIdx]);
                }
                else
                {
                    writer.Write(troopIdx);
                }

                writer.Write(", "u8);
                writer.Write(minTroops);
                writer.Write(", "u8);
                writer.Write(maxTroops);
                if (memberFlag == 1)
                    writer.Write(", pmf_is_prisoner"u8);
                writer.Write((byte)')');
            }

            writer.WriteLine("]),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_party_templates.py", ptemps, "pt"u8);
        return ptemps;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}