using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.Operators;

namespace Decomp.Core
{
    public static class MissionTemplates
    {
        public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
        {
            var inputPath = ctx.ResolveFullFilePath("mission_templates.txt");
            if (!File.Exists(inputPath))
                return [];

            using var reader = new TokenizingFileReader(inputPath);
            reader.SkipLine(); // "missionsfile version 1"
            var count = reader.ReadInt32();

            var missionTemplates = new byte[count][];
            for (var i = 0; i < count; i++)
            {
                reader.SkipLexem(); // "mst_..."
                if (!reader.ReadLexem(out missionTemplates[i]))
                    break;

                // Skip flags, mission_type, description
                reader.SkipLexem();
                reader.SkipLexem();
                reader.SkipLexem();

                var spawnRecordsCount = reader.ReadInt32();
                for (var j = 0; j < spawnRecordsCount; j++)
                {
                    // Skip entry_no, spawn_flags, alter_flags, ai_flags, number_of_troops (5 lexems)
                    for (var s = 0; s < 5; s++)
                        reader.SkipLexem();

                    var itemsCount = reader.ReadInt32();
                    for (var k = 0; k < itemsCount; k++)
                        reader.SkipLexem();
                }

                var triggersCount = reader.ReadInt32();
                for (var t = 0; t < triggersCount; t++)
                {
                    // Skip check_interval, delay_interval, rearm_interval
                    reader.SkipLexem();
                    reader.SkipLexem();
                    reader.SkipLexem();

                    // Conditions & consequences (2 blocks of opcodes)
                    for (var b = 0; b < 2; b++)
                    {
                        var recordsCount = reader.ReadInt32();
                        for (var r = 0; r < recordsCount; r++)
                        {
                            reader.SkipLexem(); // opcode
                            var paramsCount = reader.ReadInt32();
                            for (var p = 0; p < paramsCount; p++)
                                reader.SkipLexem();
                        }
                    }
                }
            }

            return missionTemplates;
        }

        public static void WriteSpawnFlags(Utf8FileWriter writer, uint spawnFlag)
        {
            var hasAny = false;
            var team = (spawnFlag & 0x0000F000) >> 12;

            if (team == 8)
            {
                writer.Write("mtef_team_member_2"u8);
                hasAny = true;
            }
            else if (team != 0)
            {
                writer.Write("mtef_team_"u8);
                writer.Write(team - 1);
                hasAny = true;
            }

            ReadOnlySpan<uint> flagMasks =
            [
                0x00000001, 0x00000002, 0x00000004, 0x00000008,
                0x00000010, 0x00000040, 0x00000080, 0x00000100,
                0x00000200, 0x00000400, 0x00010000, 0x00020000,
                0x00040000, 0x00080000, 0x01000000, 0x02000000
            ];

            for (var i = 0; i < flagMasks.Length; i++)
            {
                if ((spawnFlag & flagMasks[i]) == 0)
                    continue;

                if (hasAny)
                    writer.Write((byte)'|');
                hasAny = true;

                switch (i)
                {
                    case 0: writer.Write("mtef_enemy_party"u8); break;
                    case 1: writer.Write("mtef_ally_party"u8); break;
                    case 2: writer.Write("mtef_scene_source"u8); break;
                    case 3: writer.Write("mtef_conversation_source"u8); break;
                    case 4: writer.Write("mtef_visitor_source"u8); break;
                    case 5: writer.Write("mtef_defenders"u8); break;
                    case 6: writer.Write("mtef_attackers"u8); break;
                    case 7: writer.Write("mtef_no_leader"u8); break;
                    case 8: writer.Write("mtef_no_companions"u8); break;
                    case 9: writer.Write("mtef_no_regulars"u8); break;
                    case 10: writer.Write("mtef_infantry_first"u8); break;
                    case 11: writer.Write("mtef_archers_first"u8); break;
                    case 12: writer.Write("mtef_cavalry_first"u8); break;
                    case 13: writer.Write("mtef_no_auto_reset"u8); break;
                    case 14: writer.Write("mtef_reverse_order"u8); break;
                    case 15: writer.Write("mtef_use_exact_number"u8); break;
                }
            }

            if (!hasAny)
                writer.Write((byte)'0');
        }

        public static void WriteAlterFlags(Utf8FileWriter writer, uint alterFlag)
        {
            var hasAny = false;
            ReadOnlySpan<uint> constMasks = [0x000001FF, 0x000001BF, 0x000000BF, 0x0000000F];

            for (var i = 0; i < constMasks.Length; i++)
            {
                var mask = constMasks[i];
                if ((alterFlag & mask) != mask)
                    continue;

                writer.Write(i switch
                {
                    0 => "af_override_everything"u8,
                    1 => "af_override_all"u8,
                    2 => "af_override_all_but_horse"u8,
                    _ => "af_override_weapons"u8
                });

                alterFlag ^= mask;
                hasAny = true;
                break;
            }

            ReadOnlySpan<uint> flagMasks =
            [
                0x10000000, 0x00000200, 0x00000100, 0x00000080,
                0x00000040, 0x00000020, 0x00000010, 0x00000008,
                0x00000004, 0x00000002, 0x00000001
            ];

            for (var i = 0; i < flagMasks.Length; i++)
            {
                var mask = flagMasks[i];
                if ((alterFlag & mask) != mask)
                    continue;

                if (hasAny)
                    writer.Write((byte)'|');
                hasAny = true;

                switch (i)
                {
                    case 0: writer.Write("af_require_civilian"u8); break;
                    case 1: writer.Write("af_override_fullhelm"u8); break;
                    case 2: writer.Write("af_override_horse"u8); break;
                    case 3: writer.Write("af_override_gloves"u8); break;
                    case 4: writer.Write("af_override_foot"u8); break;
                    case 5: writer.Write("af_override_body"u8); break;
                    case 6: writer.Write("af_override_head"u8); break;
                    case 7: writer.Write("af_override_weapon_3"u8); break;
                    case 8: writer.Write("af_override_weapon_2"u8); break;
                    case 9: writer.Write("af_override_weapon_1"u8); break;
                    case 10: writer.Write("af_override_weapon_0"u8); break;
                }
                alterFlag ^= mask;
            }

            if (!hasAny)
                writer.Write((byte)'0');
        }

        public static void WriteFlags(Utf8FileWriter writer, uint flag)
        {
            var hasAny = false;
            ReadOnlySpan<uint> flagMasks = [0x00000001, 0x00000002, 0x00000010, 0x00000100, 0x00010000];

            for (var i = 0; i < flagMasks.Length; i++)
            {
                if ((flag & flagMasks[i]) == 0)
                    continue;

                if (hasAny)
                    writer.Write((byte)'|');
                hasAny = true;

                switch (i)
                {
                    case 0: writer.Write("mtf_arena_fight"u8); break;
                    case 1: writer.Write("mtf_battle_mode"u8); break;
                    case 2: writer.Write("mtf_commit_casualties"u8); break;
                    case 3: writer.Write("mtf_no_blood"u8); break;
                    case 4: writer.Write("mtf_synch_inventory"u8); break;
                }
            }

            if (!hasAny)
                writer.Write((byte)'0');
        }

        public static void Decompile(DecompilationContext ctx)
        {
            var inputPath = ctx.ResolveFullFilePath("mission_templates.txt");
            var outputPath = Path.Combine(ctx.OutputDirectory, "module_mission_templates.py");

            using var reader = new TokenizingFileReader(inputPath);
            using var writer = new Utf8FileWriter(outputPath);

            writer.WriteLine(Header.Standard);
            writer.WriteLine(Header.MissionTemplates);

            reader.SkipLine(); // "missionsfile version 1"
            var count = reader.ReadInt32();
            var itemsList = ctx.Items;

            for (var m = 0; m < count; m++)
            {
                if (!reader.SkipLexem()) // "mst_..."
                    break;

                reader.ReadLexem(out ReadOnlySpan<byte> missionName);
                var flag = reader.ReadUInt32();
                var type = reader.ReadInt32();
                reader.ReadLexem(out ReadOnlySpan<byte> description);

                writer.Write("  (\""u8);
                writer.Write(missionName);
                writer.Write("\", "u8);
                WriteFlags(writer, flag);
                writer.Write(", "u8);

                switch (type)
                {
                    case 8: writer.WriteLine("charge,"u8); break;
                    case 10: writer.WriteLine("charge_with_ally,"u8); break;
                    default:
                        writer.Write(type);
                        writer.WriteLine(","u8);
                        break;
                }

                writer.Write("  \""u8);
                writer.WriteReplacedEscaped(description, (byte)'_', (byte)' ');
                writer.WriteLine("\",\n  ["u8);

                var spawnRecordsCount = reader.ReadInt32();
                for (var i = 0; i < spawnRecordsCount; i++)
                {
                    var entryNo = reader.ReadInt32();
                    var spawnFlag = reader.ReadUInt32();
                    var alterFlag = reader.ReadUInt32();
                    var aiFlag = reader.ReadUInt32();
                    var troopsCount = reader.ReadInt32();
                    var itemsCount = reader.ReadInt32();

                    writer.Write("    ("u8);
                    writer.Write(entryNo);
                    writer.Write(", "u8);
                    WriteSpawnFlags(writer, spawnFlag);
                    writer.Write(", "u8);
                    WriteAlterFlags(writer, alterFlag);

                    if (aiFlag == 0x00000010)
                    {
                        writer.Write(", aif_start_alarmed"u8);
                    }
                    else
                    {
                        writer.Write(", "u8);
                        writer.Write(aiFlag);
                    }

                    writer.Write(", "u8);
                    writer.Write(troopsCount);
                    writer.Write(", ["u8);

                    for (var j = 0; j < itemsCount; j++)
                    {
                        var itemIdx = reader.ReadInt32();
                        if ((uint)itemIdx < (uint)itemsList.Count)
                        {
                            writer.Write("itm_"u8);
                            writer.Write(itemsList[itemIdx]);
                        }
                        else
                        {
                            writer.Write(itemIdx);
                        }

                        if (j != itemsCount - 1)
                            writer.Write((byte)',');
                    }

                    writer.WriteLine("]),"u8);
                }

                writer.WriteLine("  ],\n  ["u8);

                var triggersCount = reader.ReadInt32();
                for (var i = 0; i < triggersCount; i++)
                {
                    writer.Write("    ("u8);
                    for (var j = 0; j < 3; j++)
                    {
                        var interval = reader.ReadDouble();
                        ctx.WriteTriggerParam(writer, interval);
                        writer.Write(", "u8);
                    }

                    writer.Write("\n    ["u8);

                    var conditionRecords = reader.ReadInt32();
                    if (conditionRecords != 0)
                    {
                        writer.WriteLine();
                        ctx.PrintStatement(reader, writer, conditionRecords, "      "u8);
                        writer.Write("    "u8);
                    }

                    writer.Write("],\n    ["u8);

                    var consequenceRecords = reader.ReadInt32();
                    if (consequenceRecords != 0)
                    {
                        writer.WriteLine();
                        ctx.PrintStatement(reader, writer, consequenceRecords, "      "u8);
                        writer.Write("    "u8);
                    }

                    writer.Write("]),\n\n"u8);
                }

                writer.Write("  ]),\n\n"u8);
            }

            writer.Write((byte)']');

            ctx.GenerateId("ID_mission_templates.py", ctx.MissionTemplates, "mst"u8);
            ctx.GenerateId("ID_mission_templates.py", ctx.MissionTemplates, "mt"u8);
        }
    }
}
