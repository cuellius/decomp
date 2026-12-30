using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Parties
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("parties.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "partiesfile version 1"
        var count = reader.ReadInt32();
        reader.SkipLexem(); // total parties / reserved

        var parties = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            // skip 3 items in the party header
            reader.SkipLexem();
            reader.SkipLexem();
            reader.SkipLexem();

            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 2 ? rawId[2..] : rawId; // cut "p_"
            parties[i] = idSpan.ToArray();

            // Skip: name, flags, menu, party_template, faction, personality(2), ai_bhvr(2), ai_target, x, y, 5 doubles (17 lexems)
            for (var j = 0; j < 17; j++)
                reader.SkipLexem();

            var recordsCount = reader.ReadInt32();
            for (var r = 0; r < recordsCount * 4; r++)
                reader.SkipLexem();

            reader.SkipLexem(); // angle
        }

        return parties;
    }

    public static void WriteFlags(DecompilationContext ctx, Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;

        var icon = flag & 0xFF;
        if (icon != 0)
        {
            var iconsList = ctx.MapIcons;
            if ((int)icon < iconsList.Count)
            {
                writer.Write("icon_"u8);
                writer.Write(iconsList[(int)icon]);
            }
            else
            {
                writer.Write(icon);
            }
            hasAny = true;
        }

        ReadOnlySpan<uint> flagMasks =
        [
            0x406400, 0x405400, 0x204400, 0x00000100, 0x00000200, 0x00000400,
            0x00001000, 0x00002000, 0x00004000, 0x00010000, 0x00020000, 0x00040000,
            0x00080000, 0x00100000, 0x00200000, 0x00400000, 0x02000000, 0x04000000,
            0x00008000
        ];

        for (var i = 0; i < flagMasks.Length; i++)
        {
            var mask = flagMasks[i];
            if ((flag & mask) != mask)
                continue;

            if (hasAny)
                writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("pf_town"u8); break;
                case 1: writer.Write("pf_castle"u8); break;
                case 2: writer.Write("pf_village"u8); break;
                case 3: writer.Write("pf_disabled"u8); break;
                case 4: writer.Write("pf_is_ship"u8); break;
                case 5: writer.Write("pf_is_static"u8); break;
                case 6: writer.Write("pf_label_medium"u8); break;
                case 7: writer.Write("pf_label_large"u8); break;
                case 8: writer.Write("pf_always_visible"u8); break;
                case 9: writer.Write("pf_default_behavior"u8); break;
                case 10: writer.Write("pf_auto_remove_in_town"u8); break;
                case 11: writer.Write("pf_quest_party"u8); break;
                case 12: writer.Write("pf_no_label"u8); break;
                case 13: writer.Write("pf_limit_members"u8); break;
                case 14: writer.Write("pf_hide_defenders"u8); break;
                case 15: writer.Write("pf_show_faction"u8); break;
                case 16: writer.Write("pf_dont_attack_civilians"u8); break;
                case 17: writer.Write("pf_civilian"u8); break;
                case 18: writer.Write("pf_dont_send_to_clients"u8); break;
            }
            flag ^= mask;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("parties.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_parties.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Parties);

        reader.SkipLine(); // "partiesfile version 1"
        var count = reader.ReadInt32();
        reader.SkipLexem();

        var parties = new byte[count][];
        var menusList = ctx.Menus;
        var ptempsList = ctx.PTemps;
        var factionsList = ctx.Factions;
        var troopsList = ctx.Troops;

        for (var i = 0; i < count; i++)
        {
            reader.SkipLexem();
            reader.SkipLexem();
            reader.SkipLexem();

            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawName))
                break;

            var idSpan = rawId.Length > 2 ? rawId[2..] : rawId;
            parties[i] = idSpan.ToArray();

            var flag = reader.ReadUInt32();

            writer.Write(" (\""u8);
            writer.Write(idSpan);
            writer.Write("\", \""u8);
            writer.WriteReplacedEscaped(rawName, (byte)'_', (byte)' ');
            writer.Write("\", "u8);
            WriteFlags(ctx, writer, flag);

            var menuIdx = reader.ReadInt32();
            writer.Write(", "u8);
            if (menuIdx == 0)
            {
                writer.Write("no_menu"u8);
            }
            else if ((uint)menuIdx < (uint)menusList.Count)
            {
                writer.Write("mnu_"u8);
                writer.Write(menusList[menuIdx]);
            }
            else
            {
                writer.Write(menuIdx);
            }

            var partyTemplateIdx = reader.ReadInt32();
            writer.Write(", "u8);
            if (partyTemplateIdx == 0)
            {
                writer.Write("pt_none"u8);
            }
            else if ((uint)partyTemplateIdx < (uint)ptempsList.Count)
            {
                writer.Write("pt_"u8);
                writer.Write(ptempsList[partyTemplateIdx]);
            }
            else
            {
                writer.Write(partyTemplateIdx);
            }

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

            var personality = reader.ReadInt32();
            reader.SkipLexem();
            writer.Write(", "u8);
            writer.Write(personality);

            var aiBehaviour = reader.ReadInt32();
            reader.SkipLexem();
            writer.Write(", "u8);
            switch (aiBehaviour)
            {
                case 0: writer.Write("ai_bhvr_hold"u8); break;
                case 1: writer.Write("ai_bhvr_travel_to_party"u8); break;
                case 2: writer.Write("ai_bhvr_patrol_location"u8); break;
                case 3: writer.Write("ai_bhvr_patrol_party"u8); break;
                case 4: writer.Write("ai_bhvr_attack_party"u8); break;
                case 5: writer.Write("ai_bhvr_avoid_party"u8); break;
                case 6: writer.Write("ai_bhvr_travel_to_point"u8); break;
                case 7: writer.Write("ai_bhvr_negotiate_party"u8); break;
                case 8: writer.Write("ai_bhvr_in_town"u8); break;
                case 9: writer.Write("ai_bhvr_travel_to_ship"u8); break;
                case 10: writer.Write("ai_bhvr_escort_party"u8); break;
                case 11: writer.Write("ai_bhvr_driven_by_party"u8); break;
                default: writer.Write(aiBehaviour); break;
            }

            var aiTargetParty = reader.ReadInt32();
            writer.Write(", "u8);
            writer.Write(aiTargetParty);

            var x = reader.ReadDouble();
            var y = reader.ReadDouble();
            writer.Write(", ("u8);
            writer.Write(x);
            writer.Write(", "u8);
            writer.Write(y);
            writer.Write("), ["u8);

            for (var k = 0; k < 5; k++)
                reader.SkipLexem();

            var recordsCount = reader.ReadInt32();
            for (var j = 0; j < recordsCount; j++)
            {
                var troopIdx = reader.ReadInt32();
                var numTroops = reader.ReadInt32();
                reader.SkipLexem();
                var memberFlag = reader.ReadInt32();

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
                writer.Write(numTroops);
                writer.Write(memberFlag == 1 ? ", pmf_is_prisoner)"u8 : ", 0)"u8);

                if (j != recordsCount - 1)
                    writer.Write((byte)',');
            }

            writer.Write((byte)']');

            var angle = reader.ReadDouble();
            if (Math.Abs(angle) > 0.0000001)
            {
                writer.Write(", "u8);
                writer.Write(Math.Round(angle * (180.0 / Math.PI)));
            }

            writer.WriteLine("),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_parties.py", parties, "p"u8);
        return parties;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);

    public static void WriteAiBehavior(Utf8FileWriter writer, int aiBehaviour)
    {
        switch (aiBehaviour)
        {
            case 0: writer.Write("ai_bhvr_hold"u8); break;
            case 1: writer.Write("ai_bhvr_travel_to_party"u8); break;
            case 2: writer.Write("ai_bhvr_patrol_location"u8); break;
            case 3: writer.Write("ai_bhvr_patrol_party"u8); break;
            case 4: writer.Write("ai_bhvr_attack_party"u8); break;
            case 5: writer.Write("ai_bhvr_avoid_party"u8); break;
            case 6: writer.Write("ai_bhvr_travel_to_point"u8); break;
            case 7: writer.Write("ai_bhvr_negotiate_party"u8); break;
            case 8: writer.Write("ai_bhvr_in_town"u8); break;
            case 9: writer.Write("ai_bhvr_travel_to_ship"u8); break;
            case 10: writer.Write("ai_bhvr_escort_party"u8); break;
            case 11: writer.Write("ai_bhvr_driven_by_party"u8); break;
            default: writer.Write(aiBehaviour); break;
        }
    }
}
