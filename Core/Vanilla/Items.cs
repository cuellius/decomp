using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.Operators;

namespace Decomp.Core.Vanilla
{
    public static class Items
    {
        // ReSharper disable InconsistentNaming
        private const byte HORSE_TYPE = 0x01;
        private const byte GOODS_TYPE = 0x0B;
        private const byte BOW_TYPE = 0x08;
        private const byte CROSSBOW_TYPE = 0x09;
        private const byte PISTOL_TYPE = 0x10;
        private const byte MUSKET_TYPE = 0x11;
        // ReSharper restore InconsistentNaming

        public static IReadOnlyList<byte[]> GetIdFromFile(string fileName)
        {
            if (!File.Exists(fileName))
                return [];

            using var reader = new TokenizingFileReader(fileName);
            reader.SkipLine(); // "itemsfile version 2"
            var count = reader.ReadInt32();

            var items = new byte[count][];
            for (var i = 0; i < count; i++)
            {
                if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                    break;

                var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // срезаем "itm_"
                items[i] = idSpan.ToArray();

                reader.SkipLexem(); // name
                reader.SkipLexem(); // plural

                var meshesCount = reader.ReadInt32();
                for (var m = 0; m < meshesCount * 2; m++)
                    reader.SkipLexem();

                for (var v = 0; v < 17; v++)
                    reader.SkipLexem();

                var triggersCount = reader.ReadInt32();
                for (var t = 0; t < triggersCount; t++)
                {
                    reader.SkipLexem(); // interval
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

            return items;
        }

        public static void WriteFlags(Utf8FileWriter writer, ulong flag, out byte itemType)
        {
            var hasAny = false;
            itemType = (byte)flag;

            if (itemType is > 0 and < 0x15)
            {
                Core.Items.WriteType(writer, itemType);
                hasAny = true;
            }

            var attach = (uint)(flag & 0xF00);
            var attachName = attach switch
            {
                0x0100 => "itp_force_attach_left_hand"u8,
                0x0200 => "itp_force_attach_right_hand"u8,
                0x0300 => "itp_force_attach_left_forearm"u8,
                0x0F00 => "itp_attach_armature"u8,
                _ => default
            };

            if (!attachName.IsEmpty)
            {
                if (hasAny) writer.Write((byte)'|');
                writer.Write(attachName);
                hasAny = true;
            }

            ReadOnlySpan<ulong> itemFlagMasks =
            [
                0x00001000UL, 0x00002000UL, 0x00004000UL, 0x00008000UL, 0x00010000UL,
            0x00020000UL, 0x00040000UL, 0x00080000UL, 0x00100000UL, 0x00200000UL,
            0x00400000UL, 0x00800000UL, 0x01000000UL, 0x01000000UL, 0x02000000UL,
            0x04000000UL, 0x08000000UL, 0x10000000UL, 0x20000000UL, 0x40000000UL,
            0x80000000UL
            ];

            for (var i = 0; i < itemFlagMasks.Length; i++)
            {
                if ((flag & itemFlagMasks[i]) == 0)
                    continue;

                if (hasAny) writer.Write((byte)'|');
                hasAny = true;

                switch (i)
                {
                    case 0: writer.Write("itp_unique"u8); break;
                    case 1: writer.Write("itp_always_loot"u8); break;
                    case 2: writer.Write("itp_no_parry"u8); break;
                    case 3: writer.Write("itp_spear"u8); break;
                    case 4: writer.Write("itp_merchandise"u8); break;
                    case 5: writer.Write("itp_wooden_attack"u8); break;
                    case 6: writer.Write("itp_wooden_parry"u8); break;
                    case 7: writer.Write("itp_food"u8); break;
                    case 8: writer.Write("itp_cant_reload_on_horseback"u8); break;
                    case 9: writer.Write("itp_two_handed"u8); break;
                    case 10: writer.Write("itp_primary"u8); break;
                    case 11: writer.Write("itp_secondary"u8); break;
                    case 12: writer.Write("itp_covers_legs"u8); break;
                    case 13: writer.Write("itp_doesnt_cover_hair"u8); break;
                    case 14: writer.Write("itp_consumable"u8); break;
                    case 15: writer.Write("itp_bonus_against_shield"u8); break;
                    case 16: writer.Write("itp_penalty_with_shield"u8); break;
                    case 17: writer.Write("itp_cant_use_on_horseback"u8); break;
                    case 18: writer.Write("itp_civilian"u8); break;
                    case 19: writer.Write("itp_fit_to_head"u8); break;
                    case 20: writer.Write("itp_covers_head"u8); break;
                }
            }

            if (!hasAny)
                writer.Write((byte)'0');
        }
        
        public static void Decompile(DecompilationContext ctx)
        {
            var inputPath = ctx.ResolveFullFilePath("item_kinds1.txt");
            var outputPath = Path.Combine(ctx.OutputDirectory, "module_items.py");

            using var reader = new TokenizingFileReader(inputPath);
            using var writer = new Utf8FileWriter(outputPath);

            writer.WriteLine(Header.Standard);
            writer.WriteLine(Header.Items);

            reader.SkipLine(); // "itemsfile version 2"
            var count = reader.ReadInt32();

            for (var i = 0; i < count; i++)
            {
                if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                    break;

                var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // срезаем "itm_"
                reader.ReadLexem(out ReadOnlySpan<byte> itemName);
                reader.SkipLexem(); // skip second name (plural)

                writer.Write("  [\""u8);
                writer.Write(idSpan);
                writer.Write("\",\""u8);
                writer.Write(itemName);
                writer.Write("\", ["u8);

                var meshesCount = reader.ReadInt32();
                for (var m = 0; m < meshesCount; m++)
                {
                    reader.ReadLexem(out ReadOnlySpan<byte> meshName);
                    var meshBits = reader.ReadUInt64();

                    writer.Write("(\""u8);
                    writer.Write(meshName);
                    writer.Write("\", "u8);
                    Core.Items.WriteMeshesImodBits(writer, meshBits);
                    writer.Write((byte)')');

                    if (m != meshesCount - 1)
                        writer.Write((byte)',');
                }

                writer.Write("], "u8);

                //var itemFlags = reader.ReadUInt64();
                //var itemCaps = reader.ReadUInt64();
                var (itemFlags, itemCaps) = reader.ReadUInt64Pair();

                WriteFlags(writer, itemFlags, out var itemType);
                writer.Write(", "u8);
                Core.Items.WriteCapabilities(writer, itemCaps);
                writer.Write((byte)',');

                var cost = reader.ReadInt32();
                var imodBits = reader.ReadUInt64();
                var weight = reader.ReadDouble();

                writer.Write(cost);
                writer.Write(", weight("u8);
                writer.Write(weight);
                writer.Write((byte)')');

                for (var v = 0; v < 12; v++)
                {
                    var val = reader.ReadInt32();
                    if (val == 0)
                        continue;

                    writer.Write((byte)'|');

                    if (v >= 10)
                    {
                        var damage = val & 0xFF;
                        var damageType = (val - damage) >> 8;

                        if (itemType == HORSE_TYPE && v == 10 && damageType == 0)
                        {
                            writer.Write("horse_charge("u8);
                            writer.Write(damage);
                        }
                        else
                        {
                            writer.Write(v == 10 ? "thrust_damage("u8 : "swing_damage("u8);
                            writer.Write(damage);
                            writer.Write(", "u8);
                            writer.Write(damageType switch
                            {
                                0 => "cut"u8,
                                1 => "pierce"u8,
                                2 => "blunt"u8,
                                _ => default
                            });
                        }
                    }
                    else
                    {
                        var statName = v switch
                        {
                            0 => "abundance"u8,
                            1 => itemType == GOODS_TYPE ? "food_quality"u8 : "head_armor"u8,
                            2 => "body_armor"u8,
                            3 => itemType is BOW_TYPE or CROSSBOW_TYPE or MUSKET_TYPE or PISTOL_TYPE ? "accuracy"u8 : "leg_armor"u8,
                            4 => "difficulty"u8,
                            5 => "hit_points"u8,
                            6 => itemType == HORSE_TYPE ? "horse_maneuver"u8 : "spd_rtng"u8,
                            7 => itemType == HORSE_TYPE ? "horse_speed"u8 : "shoot_speed"u8,
                            8 => "weapon_length"u8,
                            _ => "max_ammo"u8
                        };

                        writer.Write(statName);
                        writer.Write((byte)'(');
                        writer.Write(val);
                    }

                    writer.Write((byte)')');
                }

                writer.Write(", "u8);
                Core.Items.WriteImodBits(writer, imodBits);

                var triggersCount = reader.ReadInt32();
                if (triggersCount != 0)
                {
                    writer.Write(", [\n    "u8);
                    for (var t = 0; t < triggersCount; t++)
                    {
                        var interval = reader.ReadDouble();
                        writer.Write((byte)'(');
                        ctx.WriteTriggerParam(writer, interval);
                        writer.WriteLine(", ["u8);

                        var recordsCount = reader.ReadInt32();
                        ctx.PrintStatement(reader, writer, recordsCount, "      "u8);

                        writer.Write("    ]),\n   "u8);
                    }
                    writer.Write((byte)']');
                }
                else
                {
                    writer.Write(", []"u8);
                }

                writer.WriteLine("],"u8);
            }

            writer.Write((byte)']');

            ctx.GenerateId("ID_items.py", ctx.Items, "itm"u8);
        }
    }
}
