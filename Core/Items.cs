using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core
{
    public static class Items
    {
        public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
        {
            var inputPath = ctx.ResolveFullFilePath("item_kinds1.txt");
            if (!File.Exists(inputPath))
                return [];

            using var reader = new TokenizingFileReader(inputPath);
            reader.SkipLine(); // "itemsfile version 3"
            var count = reader.ReadInt32();

            var items = new byte[count][];
            for (var i = 0; i < count; i++)
            {
                if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                    break;

                var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // cut "itm_"
                items[i] = idSpan.ToArray();

                // skip name and plural
                reader.SkipLexem();
                reader.SkipLexem();

                var meshesCount = reader.ReadInt32();
                for (var m = 0; m < meshesCount * 2; m++)
                    reader.SkipLexem();

                // Skip 17 numerical parameters of the item
                for (var v = 0; v < 17; v++)
                    reader.SkipLexem();

                var factionsCount = reader.ReadInt32();
                for (var j = 0; j < factionsCount; j++)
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

        public static void WriteModifier(Utf8FileWriter writer, uint t, IReadOnlyList<string> imods)
        {
            if (t == 0xFFFFFFFF)
            {
                writer.Write("-1"u8);
                return;
            }

            if (t < (uint)imods.Count)
                writer.Write(imods[(int)t]);
            else
                writer.Write(t);
        }

        public static void WriteModifier(Utf8FileWriter writer, uint t, IReadOnlyList<byte[]> imods)
        {
            if (t == 0xFFFFFFFF)
            {
                writer.Write("-1"u8);
                return;
            }

            if (t < (uint)imods.Count)
                writer.Write(imods[(int)t]);
            else
                writer.Write(t);
        }

        public static void WriteModifier(DecompilationContext ctx, Utf8FileWriter writer, uint t) =>
            WriteModifier(writer, t, ctx.ItemModifiers);

        // ReSharper disable InconsistentNaming
        private const byte HORSE_TYPE = 0x01;
        private const byte GOODS_TYPE = 0x0B;
        private const byte BOW_TYPE = 0x08;
        private const byte CROSSBOW_TYPE = 0x09;
        private const byte PISTOL_TYPE = 0x10;
        private const byte MUSKET_TYPE = 0x11;
        private const byte SHIELD_TYPE = 0x07;
        private const byte HEAD_ARMOR_TYPE = 0x0C;
        private const byte BODY_ARMOR_TYPE = 0x0D;
        private const byte FOOT_ARMOR_TYPE = 0x0E;
        private const byte HAND_ARMOR_TYPE = 0x0F;
        // ReSharper restore InconsistentNaming

        public static void WriteType(Utf8FileWriter writer, ulong t)
        {
            var name = t switch
            {
                0 => "itp_type_zero"u8,
                1 => "itp_type_horse"u8,
                2 => "itp_type_one_handed_wpn"u8,
                3 => "itp_type_two_handed_wpn"u8,
                4 => "itp_type_polearm"u8,
                5 => "itp_type_arrows"u8,
                6 => "itp_type_bolts"u8,
                7 => "itp_type_shield"u8,
                8 => "itp_type_bow"u8,
                9 => "itp_type_crossbow"u8,
                10 => "itp_type_thrown"u8,
                11 => "itp_type_goods"u8,
                12 => "itp_type_head_armor"u8,
                13 => "itp_type_body_armor"u8,
                14 => "itp_type_foot_armor"u8,
                15 => "itp_type_hand_armor"u8,
                16 => "itp_type_pistol"u8,
                17 => "itp_type_musket"u8,
                18 => "itp_type_bullets"u8,
                19 => "itp_type_animal"u8,
                20 => "itp_type_book"u8,
                _ => default
            };

            if (!name.IsEmpty)
                writer.Write(name);
            else
                writer.Write(t);
        }

        private static ReadOnlySpan<byte> GetImodBitName(int bitIndex) => bitIndex switch
        {
            0 => "imodbit_plain"u8,
            1 => "imodbit_cracked"u8,
            2 => "imodbit_rusty"u8,
            3 => "imodbit_bent"u8,
            4 => "imodbit_chipped"u8,
            5 => "imodbit_battered"u8,
            6 => "imodbit_poor"u8,
            7 => "imodbit_crude"u8,
            8 => "imodbit_old"u8,
            9 => "imodbit_cheap"u8,
            10 => "imodbit_fine"u8,
            11 => "imodbit_well_made"u8,
            12 => "imodbit_sharp"u8,
            13 => "imodbit_balanced"u8,
            14 => "imodbit_tempered"u8,
            15 => "imodbit_deadly"u8,
            16 => "imodbit_exquisite"u8,
            17 => "imodbit_masterwork"u8,
            18 => "imodbit_heavy"u8,
            19 => "imodbit_strong"u8,
            20 => "imodbit_powerful"u8,
            21 => "imodbit_tattered"u8,
            22 => "imodbit_ragged"u8,
            23 => "imodbit_rough"u8,
            24 => "imodbit_sturdy"u8,
            25 => "imodbit_thick"u8,
            26 => "imodbit_hardened"u8,
            27 => "imodbit_reinforced"u8,
            28 => "imodbit_superb"u8,
            29 => "imodbit_lordly"u8,
            30 => "imodbit_lame"u8,
            31 => "imodbit_swaybacked"u8,
            32 => "imodbit_stubborn"u8,
            33 => "imodbit_timid"u8,
            34 => "imodbit_meek"u8,
            35 => "imodbit_spirited"u8,
            36 => "imodbit_champion"u8,
            37 => "imodbit_fresh"u8,
            38 => "imodbit_day_old"u8,
            39 => "imodbit_two_day_old"u8,
            40 => "imodbit_smelling"u8,
            41 => "imodbit_rotten"u8,
            42 => "imodbit_large_bag"u8,
            _ => default
        };

        public static void WriteImodBits(Utf8FileWriter writer, ulong imodBit)
        {
            ReadOnlySpan<ulong> imodConstants =
            [
                41876193280UL, 123731968UL, 704643236UL, 704643238UL, 8202UL,
                167772194UL, 24596UL, 155668UL, 262164UL, 270356UL, 655370UL,
                131082UL, 4398046511112UL, 4398046781448UL, 4398046519304UL,
                34360000512UL, 251658240UL, 6291486UL
            ];

            var hasAny = false;

            for (var i = 0; i < imodConstants.Length; i++)
            {
                var mask = imodConstants[i];
                if ((imodBit & mask) != mask)
                    continue;

                writer.Write(i switch
                {
                    0 => "imodbits_horse_basic"u8,
                    1 => "imodbits_cloth"u8,
                    2 => "imodbits_armor"u8,
                    3 => "imodbits_plate"u8,
                    4 => "imodbits_polearm"u8,
                    5 => "imodbits_shield"u8,
                    6 => "imodbits_sword"u8,
                    7 => "imodbits_sword_high"u8,
                    8 => "imodbits_axe"u8,
                    9 => "imodbits_pick"u8,
                    10 => "imodbits_bow"u8,
                    11 => "imodbits_crossbow"u8,
                    12 => "imodbits_missile"u8,
                    13 => "imodbits_thrown"u8,
                    14 => "imodbits_thrown_minus_heavy"u8,
                    15 => "imodbits_horse_good"u8,
                    16 => "imodbits_good"u8,
                    _ => "imodbits_bad"u8
                });

                imodBit ^= mask;
                hasAny = true;
                break;
            }

            var remaining = imodBit & 0x000007FFFFFFFFFFUL; // 43 bits (0..42)
            while (remaining != 0)
            {
                var bit = System.Numerics.BitOperations.TrailingZeroCount(remaining);
                remaining &= remaining - 1;

                var bitName = GetImodBitName(bit);
                if (bitName.IsEmpty)
                    continue;

                if (hasAny)
                    writer.Write((byte)'|');
                writer.Write(bitName);
                hasAny = true;
            }

            if (!hasAny)
                writer.Write("imodbits_none"u8);
        }

        public static void WriteMeshesImodBits(Utf8FileWriter writer, ulong meshBits)
        {
            var hasAny = false;
            var meshExtraBits = (meshBits & 0xFF00000000000000UL) >> 56;

            switch (meshExtraBits)
            {
                case 0x10:
                    writer.Write("ixmesh_inventory"u8);
                    hasAny = true;
                    break;
                case 0x20:
                    writer.Write("ixmesh_flying_ammo"u8);
                    hasAny = true;
                    break;
                case 0x30:
                    writer.Write("ixmesh_carry"u8);
                    hasAny = true;
                    break;
            }

            var remaining = meshBits & 0x000007FFFFFFFFFFUL; // 43 bits (0..42)
            while (remaining != 0)
            {
                var bit = System.Numerics.BitOperations.TrailingZeroCount(remaining);
                remaining &= remaining - 1;

                var bitName = GetImodBitName(bit);
                if (bitName.IsEmpty)
                    continue;

                if (hasAny)
                    writer.Write((byte)'|');
                writer.Write(bitName);
                hasAny = true;
            }

            if (!hasAny)
                writer.Write((byte)'0');
        }
        
        public static void WriteFlags(Utf8FileWriter writer, ulong flag, out byte itemType)
        {
            var hasAny = false;
            itemType = (byte)flag;

            var customKillInfo = (flag & 0x0700000000000000UL) >> 56;
            if (customKillInfo != 0)
            {
                writer.Write("custom_kill_info("u8);
                writer.Write(customKillInfo);
                writer.Write((byte)')');
                hasAny = true;
            }

            if (itemType is > 0 and < 0x15)
            {
                if (hasAny) writer.Write((byte)'|');
                WriteType(writer, itemType);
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

            var isArmor = itemType is HEAD_ARMOR_TYPE or BODY_ARMOR_TYPE or FOOT_ARMOR_TYPE or HAND_ARMOR_TYPE;

            ReadOnlySpan<ulong> itemFlagMasks =
            [
                0x0000000000001000UL, 0x0000000000002000UL, 0x0000000000004000UL, 0x0000000000008000UL,
                0x0000000000010000UL, 0x0000000000020000UL, 0x0000000000040000UL, 0x0000000000080000UL,
                0x0000000000100000UL, 0x0000000000200000UL, 0x0000000000400000UL, 0x0000000000800000UL,
                0x0000000001000000UL, 0x0000000001000000UL, 0x0000000002000000UL, 0x0000000004000000UL,
                0x0000000008000000UL, 0x0000000010000000UL, 0x0000000020000000UL, 0x0000000040000000UL,
                0x0000000080000000UL, 0x0000000100000000UL, 0x0000000400000000UL, 0x0000000800000000UL,
                0x0000001000000000UL, 0x0000002000000000UL, 0x0000004000000000UL, 0x0000100000000000UL,
                0x0000200000000000UL, 0x0000400000000000UL, 0x0000800000000000UL, 0x0001000000000000UL,
                0x0002000000000000UL, 0x0004000000000000UL, 0x0008000000000000UL, 0x0010000000000000UL,
                0x0020000000000000UL, 0x1000000000000000UL, 0x4000000000000000UL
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
                    case 3: writer.Write("itp_default_ammo"u8); break;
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
                    case 18:
                        writer.Write(isArmor ? "itp_civilian"u8 : "itp_next_item_as_melee"u8);
                        break;
                    case 19:
                        writer.Write(itemType switch
                        {
                            HEAD_ARMOR_TYPE => "itp_fit_to_head"u8,
                            BODY_ARMOR_TYPE => "itp_show_body"u8,
                            HAND_ARMOR_TYPE => "itp_show_left_hand"u8,
                            _ => "itp_offset_lance"u8
                        });
                        break;
                    case 20: writer.Write("itp_covers_head"u8); break;
                    case 21: writer.Write("itp_crush_through"u8); break;
                    case 22: writer.Write("itp_remove_item_on_use"u8); break;
                    case 23: writer.Write("itp_unbalanced"u8); break;
                    case 24: writer.Write("itp_covers_beard"u8); break;
                    case 25: writer.Write("itp_no_pick_up_from_ground"u8); break;
                    case 26: writer.Write("itp_can_knock_down"u8); break;
                    case 27: writer.Write("itp_extra_penetration"u8); break;
                    case 28: writer.Write("itp_has_bayonet"u8); break;
                    case 29: writer.Write("itp_cant_reload_while_moving"u8); break;
                    case 30: writer.Write("itp_ignore_gravity"u8); break;
                    case 31: writer.Write("itp_ignore_friction"u8); break;
                    case 32: writer.Write("itp_is_pike"u8); break;
                    case 33: writer.Write("itp_offset_musket"u8); break;
                    case 34: writer.Write("itp_no_blur"u8); break;
                    case 35: writer.Write("itp_cant_reload_while_moving_mounted"u8); break;
                    case 36: writer.Write("itp_has_upper_stab"u8); break;
                    case 37:
                        writer.Write(itemType == BODY_ARMOR_TYPE ? "itp_covers_hands"u8 : "itp_offset_mortschlag"u8);
                        break;
                    case 38: writer.Write("itp_offset_flip"u8); break;
                }
            }

            if (!hasAny)
                writer.Write((byte)'0');
        }

        public static void WriteCapabilities(Utf8FileWriter writer, ulong capacity)
        {
            var hasAny = false;

            const ulong dwCapsShootMask = 0x00000000000FF000UL;
            var shootName = (capacity & dwCapsShootMask) switch
            {
                0x0000000000001000UL => "itcf_shoot_bow"u8,
                0x0000000000002000UL => "itcf_shoot_javelin"u8,
                0x0000000000004000UL => "itcf_shoot_crossbow"u8,
                0x0000000000010000UL => "itcf_throw_stone"u8,
                0x0000000000020000UL => "itcf_throw_knife"u8,
                0x0000000000030000UL => "itcf_throw_axe"u8,
                0x0000000000040000UL => "itcf_throw_javelin"u8,
                0x0000000000070000UL => "itcf_shoot_pistol"u8,
                0x0000000000080000UL => "itcf_shoot_musket"u8,
                _ => default
            };

            if (!shootName.IsEmpty)
            {
                writer.Write(shootName);
                hasAny = true;
            }

            const ulong dwCapsCarryMask = 0x00000007F0000000UL;
            var carryName = (capacity & dwCapsCarryMask) switch
            {
                0x0000000010000000UL => "itcf_carry_sword_left_hip"u8,
                0x0000000020000000UL => "itcf_carry_axe_left_hip"u8,
                0x0000000030000000UL => "itcf_carry_dagger_front_left"u8,
                0x0000000040000000UL => "itcf_carry_dagger_front_right"u8,
                0x0000000050000000UL => "itcf_carry_quiver_front_right"u8,
                0x0000000060000000UL => "itcf_carry_quiver_back_right"u8,
                0x0000000070000000UL => "itcf_carry_quiver_right_vertical"u8,
                0x0000000080000000UL => "itcf_carry_quiver_back"u8,
                0x0000000090000000UL => "itcf_carry_revolver_right"u8,
                0x00000000A0000000UL => "itcf_carry_pistol_front_left"u8,
                0x00000000B0000000UL => "itcf_carry_bowcase_left"u8,
                0x00000000C0000000UL => "itcf_carry_mace_left_hip"u8,
                0x0000000100000000UL => "itcf_carry_axe_back"u8,
                0x0000000110000000UL => "itcf_carry_sword_back"u8,
                0x0000000120000000UL => "itcf_carry_kite_shield"u8,
                0x0000000130000000UL => "itcf_carry_round_shield"u8,
                0x0000000140000000UL => "itcf_carry_buckler_left"u8,
                0x0000000150000000UL => "itcf_carry_crossbow_back"u8,
                0x0000000160000000UL => "itcf_carry_bow_back"u8,
                0x0000000170000000UL => "itcf_carry_spear"u8,
                0x0000000180000000UL => "itcf_carry_board_shield"u8,
                0x0000000210000000UL => "itcf_carry_katana"u8,
                0x0000000220000000UL => "itcf_carry_wakizashi"u8,
                _ => default
            };

            if (!carryName.IsEmpty)
            {
                if (hasAny) writer.Write((byte)'|');
                writer.Write(carryName);
                hasAny = true;
            }

            const ulong dwCapsReloadMask = 0x000000F000000000UL;
            switch (capacity & dwCapsReloadMask)
            {
                case 0x0000007000000000UL:
                    if (hasAny) writer.Write((byte)'|');
                    writer.Write("itcf_reload_pistol"u8);
                    hasAny = true;
                    break;
                case 0x0000008000000000UL:
                    if (hasAny) writer.Write((byte)'|');
                    writer.Write("itcf_reload_musket"u8);
                    hasAny = true;
                    break;
            }

            ReadOnlySpan<ulong> constantMasks =
            [
                9223388529554358287UL, 9223388529554358286UL, 9223388529529192448UL, 9223635919737716976UL,
                9223635919670608127UL, 9223635919670608096UL, 9223635919670608110UL, 9223635919645442048UL,
                9223372036879941856UL, 4222124650663680UL,    4222124851990272UL,    4222124851987200UL,
                4222124851986688UL,    4222124650660096UL,    8725724303200000UL,    4222124650659840UL,
                201326848UL,           9223372036879941647UL, 9223372036879941646UL, 58265320179105984UL
            ];

            for (var i = 0; i < constantMasks.Length; i++)
            {
                var mask = constantMasks[i];
                if ((capacity & mask) != mask)
                    continue;

                if (hasAny) writer.Write((byte)'|');
                hasAny = true;

                switch (i)
                {
                    case 0: writer.Write("itc_longsword"u8); break;
                    case 1: writer.Write("itc_scimitar"u8); break;
                    case 2: writer.Write("itc_parry_onehanded"u8); break;
                    case 3: writer.Write("itc_greatsword"u8); break;
                    case 4: writer.Write("itc_bastardsword"u8); break;
                    case 5: writer.Write("itc_nodachi"u8); break;
                    case 6: writer.Write("itc_morningstar"u8); break;
                    case 7: writer.Write("itc_parry_two_handed"u8); break;
                    case 8: writer.Write("itc_cut_two_handed"u8); break;
                    case 9: writer.Write("itc_poleaxe"u8); break;
                    case 10: writer.Write("itc_staff"u8); break;
                    case 11: writer.Write("itc_cutting_spear"u8); break;
                    case 12: writer.Write("itc_spear"u8); break;
                    case 13: writer.Write("itc_pike"u8); break;
                    case 14: writer.Write("itc_guandao"u8); break;
                    case 15: writer.Write("itc_parry_polearm"u8); break;
                    case 16: writer.Write("itc_greatlance"u8); break;
                    case 17: writer.Write("itc_dagger"u8); break;
                    case 18: writer.Write("itc_cleaver"u8); break;
                    case 19: writer.Write("itc_musket_melee"u8); break;
                }
                capacity ^= mask;
            }

            ReadOnlySpan<ulong> flagMasks =
            [
                0x0000000000000001UL, 0x0000000000000002UL, 0x0000000000000004UL, 0x0000000000000008UL,
                0x0000000000000010UL, 0x0000000000000020UL, 0x0000000000000040UL, 0x0000000000000080UL,
                0x0000000000000100UL, 0x0000000000000200UL, 0x0000000000000400UL, 0x0000000000000800UL,
                0x0000000000100000UL, 0x0000000000200000UL, 0x0000000000400000UL, 0x0000000000800000UL,
                0x0000000001000000UL, 0x0000000004000000UL, 0x0000000008000000UL, 0x0000000800000000UL,
                0x0000010000000000UL, 0x0000020000000000UL, 0x0000040000000000UL, 0x0000080000000000UL,
                0x0000100000000000UL, 0x0000200000000000UL, 0x0000400000000000UL, 0x0000800000000000UL,
                0x0001000000000000UL, 0x0002000000000000UL, 0x0004000000000000UL, 0x0008000000000000UL,
                0x0010000000000000UL, 0x0020000000000000UL, 0x0040000000000000UL, 0x0080000000000000UL,
                0x8000000000000000UL
            ];

            for (var i = 0; i < flagMasks.Length; i++)
            {
                if ((capacity & flagMasks[i]) == 0)
                    continue;

                if (hasAny) writer.Write((byte)'|');
                hasAny = true;

                switch (i)
                {
                    case 0: writer.Write("itcf_thrust_onehanded"u8); break;
                    case 1: writer.Write("itcf_overswing_onehanded"u8); break;
                    case 2: writer.Write("itcf_slashright_onehanded"u8); break;
                    case 3: writer.Write("itcf_slashleft_onehanded"u8); break;
                    case 4: writer.Write("itcf_thrust_twohanded"u8); break;
                    case 5: writer.Write("itcf_overswing_twohanded"u8); break;
                    case 6: writer.Write("itcf_slashright_twohanded"u8); break;
                    case 7: writer.Write("itcf_slashleft_twohanded"u8); break;
                    case 8: writer.Write("itcf_thrust_polearm"u8); break;
                    case 9: writer.Write("itcf_overswing_polearm"u8); break;
                    case 10: writer.Write("itcf_slashright_polearm"u8); break;
                    case 11: writer.Write("itcf_slashleft_polearm"u8); break;
                    case 12: writer.Write("itcf_horseback_thrust_onehanded"u8); break;
                    case 13: writer.Write("itcf_horseback_overswing_right_onehanded"u8); break;
                    case 14: writer.Write("itcf_horseback_overswing_left_onehanded"u8); break;
                    case 15: writer.Write("itcf_horseback_slashright_onehanded"u8); break;
                    case 16: writer.Write("itcf_horseback_slashleft_onehanded"u8); break;
                    case 17: writer.Write("itcf_thrust_onehanded_lance"u8); break;
                    case 18: writer.Write("itcf_thrust_onehanded_lance_horseback"u8); break;
                    case 19: writer.Write("itcf_show_holster_when_drawn"u8); break;
                    case 20: writer.Write("itcf_parry_forward_onehanded"u8); break;
                    case 21: writer.Write("itcf_parry_up_onehanded"u8); break;
                    case 22: writer.Write("itcf_parry_right_onehanded"u8); break;
                    case 23: writer.Write("itcf_parry_left_onehanded"u8); break;
                    case 24: writer.Write("itcf_parry_forward_twohanded"u8); break;
                    case 25: writer.Write("itcf_parry_up_twohanded"u8); break;
                    case 26: writer.Write("itcf_parry_right_twohanded"u8); break;
                    case 27: writer.Write("itcf_parry_left_twohanded"u8); break;
                    case 28: writer.Write("itcf_parry_forward_polearm"u8); break;
                    case 29: writer.Write("itcf_parry_up_polearm"u8); break;
                    case 30: writer.Write("itcf_parry_right_polearm"u8); break;
                    case 31: writer.Write("itcf_parry_left_polearm"u8); break;
                    case 32: writer.Write("itcf_horseback_slash_polearm"u8); break;
                    case 33: writer.Write("itcf_overswing_spear"u8); break;
                    case 34: writer.Write("itcf_overswing_musket"u8); break;
                    case 35: writer.Write("itcf_thrust_musket"u8); break;
                    case 36: writer.Write("itcf_force_64_bits"u8); break;
                }
            }

            const ulong knownCapsMask =
                dwCapsShootMask | dwCapsCarryMask | dwCapsReloadMask |
                0x80FFFFFF0F100FFFUL;

            var unknownCaps = capacity & ~knownCapsMask;
            if (unknownCaps != 0)
            {
                if (hasAny) writer.Write((byte)'|');
                writer.WriteFormatted($"0x{unknownCaps:X16}");
                hasAny = true;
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

            reader.SkipLine(); // "itemsfile version 3"
            var count = reader.ReadInt32();
            var factionsTable = ctx.Factions;
            Span<int> factionBuffer = stackalloc int[64];

            for (var i = 0; i < count; i++)
            {
                if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                    break;

                var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // срезаем "itm_"
                reader.SkipLexem(); // skip second name (singular)
                reader.ReadLexem(out ReadOnlySpan<byte> itemName);

                writer.Write("  [\""u8);
                writer.Write(idSpan);
                writer.Write("\", \""u8);
                writer.WriteReplacedEscaped(itemName, (byte)'_', (byte)' ');
                writer.Write("\", ["u8);

                var meshesCount = reader.ReadInt32();
                for (var m = 0; m < meshesCount; m++)
                {
                    reader.ReadLexem(out ReadOnlySpan<byte> meshName);
                    var meshBits = reader.ReadUInt64();

                    writer.Write("(\""u8);
                    writer.Write(meshName);
                    writer.Write("\", "u8);
                    WriteMeshesImodBits(writer, meshBits);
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
                WriteCapabilities(writer, itemCaps);
                writer.Write((byte)',');

                var cost = reader.ReadInt32();
                var imodBits = reader.ReadUInt64();
                var weight = reader.ReadDouble();

                writer.Write(cost);
                writer.Write(", weight("u8);
                writer.Write(weight);
                writer.Write((byte)')');

                // 12 numeric item stats: 
                // 0:abundance, 1:head_armor, 2:body_armor, 3:leg_armor, 4:difficulty, 5:hit_points, 
                // 6:spd_rtng, 7:shoot_speed, 8:weapon_length, 9:max_ammo, 10:thrust_damage, 11:swing_damage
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
                            writer.Write((byte)')');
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
                            writer.Write((byte)')');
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
                            7 => itemType switch
                            {
                                HORSE_TYPE => "horse_speed"u8,
                                SHIELD_TYPE => "shield_height"u8,
                                _ => "shoot_speed"u8
                            },
                            8 => itemType == SHIELD_TYPE ? "shield_width"u8 : "weapon_length"u8,
                            _ => "max_ammo"u8
                        };

                        writer.Write(statName);
                        writer.Write((byte)'(');
                        writer.Write(val);
                        writer.Write((byte)')');
                    }
                }

                writer.Write(", "u8);
                WriteImodBits(writer, imodBits);

                var factionsCount = reader.ReadInt32();
                var itemFactions = factionsCount <= factionBuffer.Length
                    ? factionBuffer[..factionsCount] : new int[factionsCount];

                for (var f = 0; f < factionsCount; f++)
                    itemFactions[f] = reader.ReadInt32();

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

                if (factionsCount != 0)
                {
                    writer.Write(", ["u8);
                    for (var f = 0; f < factionsCount; f++)
                    {
                        var facIdx = itemFactions[f];
                        if ((uint)facIdx < (uint)factionsTable.Count)
                        {
                            writer.Write("fac_"u8);
                            writer.Write(factionsTable[facIdx]);
                        }
                        else
                        {
                            writer.Write(facIdx);
                        }

                        if (f != factionsCount - 1)
                            writer.Write((byte)',');
                    }
                    writer.WriteLine("]],"u8);
                }
                else
                {
                    writer.WriteLine("],"u8);
                }
            }

            writer.Write((byte)']');

            ctx.GenerateId("ID_items.py", ctx.Items, "itm"u8);
        }
    }
}
