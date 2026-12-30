using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Decomp.Core.IO;

namespace Decomp.Core.Operators;

public static class StatementWriter
{
    public static void WriteParameter(this DecompilationContext ctx, Utf8FileWriter writer, ulong parameter)
    {
        var tag = (parameter & 0xFF00000000000000UL) >> 56;
        var index = (int)parameter;

        switch (tag)
        {
            case 1:
                writer.Write("reg"u8);
                writer.Write(index);
                break;
            case 2:
                if ((uint)index < (uint)ctx.Variables.Count)
                {
                    writer.Write("\"$"u8);
                    writer.Write(ctx.Variables[index]);
                    writer.Write((byte)'"');
                }
                else
                {
                    writer.WriteFormatted($"0x{parameter:x16}");
                }

                break;
            case 3: WriteTaggedIdentifier(writer, "str_"u8, ctx.Strings, index, parameter); break;
            case 4: WriteTaggedIdentifier(writer, "itm_"u8, ctx.Items, index, parameter); break;
            case 5: WriteTaggedIdentifier(writer, "trp_"u8, ctx.Troops, index, parameter); break;
            case 6: WriteTaggedIdentifier(writer, "fac_"u8, ctx.Factions, index, parameter); break;
            case 7: WriteTaggedIdentifier(writer, "qst_"u8, ctx.Quests, index, parameter); break;
            case 8: WriteTaggedIdentifier(writer, "pt_"u8, ctx.PTemps, index, parameter); break;
            case 9: WriteTaggedIdentifier(writer, "p_"u8, ctx.Parties, index, parameter); break;
            case 10: WriteTaggedIdentifier(writer, "scn_"u8, ctx.Scenes, index, parameter); break;
            case 11: WriteTaggedIdentifier(writer, "mt_"u8, ctx.MissionTemplates, index, parameter); break;
            case 12: WriteTaggedIdentifier(writer, "mnu_"u8, ctx.Menus, index, parameter); break;
            case 13: WriteTaggedIdentifier(writer, "script_"u8, ctx.Procedures, index, parameter); break;
            case 14: WriteTaggedIdentifier(writer, "psys_"u8, ctx.ParticleSystems, index, parameter); break;
            case 15: WriteTaggedIdentifier(writer, "spr_"u8, ctx.SceneProps, index, parameter); break;
            case 16: WriteTaggedIdentifier(writer, "snd_"u8, ctx.Sounds, index, parameter); break;
            case 17:
                writer.Write("\":var"u8);
                writer.Write(index);
                writer.Write((byte)'"');
                break;
            case 18: WriteTaggedIdentifier(writer, "icon_"u8, ctx.MapIcons, index, parameter); break;
            case 19: WriteTaggedIdentifier(writer, "skl_"u8, ctx.Skills, index, parameter); break;
            case 20: WriteTaggedIdentifier(writer, "mesh_"u8, ctx.Meshes, index, parameter); break;
            case 21: WriteTaggedIdentifier(writer, "prsnt_"u8, ctx.Presentations, index, parameter); break;
            case 22:
                if ((uint)index < (uint)ctx.QuickStrings.Count)
                {
                    writer.Write("\"@"u8);
                    writer.Write(ctx.QuickStrings[index]);
                    writer.Write((byte)'"');
                }
                else
                {
                    writer.WriteFormatted($"0x{parameter:x16}");
                }

                break;
            case 23: WriteTaggedIdentifier(writer, "track_"u8, ctx.Music, index, parameter); break;
            case 24: WriteTaggedIdentifier(writer, "tableau_"u8, ctx.Tableaus, index, parameter); break;
            case 25: WriteTaggedIdentifier(writer, "anim_"u8, ctx.Animations, index, parameter); break;
            default:
                writer.Write(parameter);
                break;
        }
    }

    private static void WriteTaggedIdentifier(Utf8FileWriter writer, ReadOnlySpan<byte> prefix,
        IReadOnlyList<string> list, int index, ulong rawParam)
    {
        if ((uint)index < (uint)list.Count)
        {
            writer.Write((byte)'"');
            writer.Write(prefix);
            writer.Write(list[index]);
            writer.Write((byte)'"');
        }
        else
            writer.WriteFormatted($"0x{rawParam:x16}");
    }

    private static void WriteTaggedIdentifier(Utf8FileWriter writer, ReadOnlySpan<byte> prefix,
        IReadOnlyList<byte[]> list, int index, ulong rawParam)
    {
        if ((uint)index < (uint)list.Count)
        {
            writer.Write((byte)'"');
            writer.Write(prefix);
            writer.Write(list[index]);
            writer.Write((byte)'"');
        }
        else
            writer.WriteFormatted($"0x{rawParam:x16}");
    }

    public static void WriteTriggerParam(this DecompilationContext ctx, Utf8FileWriter writer, double dblParam)
    {
        var name = (int)dblParam switch
        {
            -2 => "ti_on_game_start"u8,
            -5 => "ti_simulate_battle"u8,
            -6 => "ti_on_party_encounter"u8,
            -8 => "ti_question_answered"u8,
            -15 => "ti_server_player_joined"u8,
            -16 => "ti_on_multiplayer_mission_end"u8,
            -19 => "ti_before_mission_start"u8,
            -20 => "ti_after_mission_start"u8,
            -21 => "ti_tab_pressed"u8,
            -22 => "ti_inventory_key_pressed"u8,
            -23 => "ti_escape_pressed"u8,
            -24 => "ti_battle_window_opened"u8,
            -25 => "ti_on_agent_spawn"u8,
            -26 => "ti_on_agent_killed_or_wounded"u8,
            -27 => "ti_on_agent_knocked_down"u8,
            -28 => "ti_on_agent_hit"u8,
            -29 => "ti_on_player_exit"u8,
            -30 => "ti_on_leave_area"u8,
            -40 => "ti_on_scene_prop_init"u8,
            -42 => "ti_on_scene_prop_hit"u8,
            -43 => "ti_on_scene_prop_destroy"u8,
            -44 => "ti_on_scene_prop_use"u8,
            -45 => "ti_on_scene_prop_is_animating"u8,
            -46 => "ti_on_scene_prop_animation_finished"u8,
            -47 => "ti_on_scene_prop_start_use"u8,
            -48 => "ti_on_scene_prop_cancel_use"u8,
            -50 => "ti_on_init_item"u8,
            -51 => "ti_on_weapon_attack"u8,
            -52 => "ti_on_missile_hit"u8,
            -53 => "ti_on_item_picked_up"u8,
            -54 => "ti_on_item_dropped"u8,
            -55 => "ti_on_agent_mount"u8,
            -56 => "ti_on_agent_dismount"u8,
            -57 => "ti_on_item_wielded"u8,
            -58 => "ti_on_item_unwielded"u8,
            -60 => "ti_on_presentation_load"u8,
            -61 => "ti_on_presentation_run"u8,
            -62 => "ti_on_presentation_event_state_change"u8,
            -63 => "ti_on_presentation_mouse_enter_leave"u8,
            -64 => "ti_on_presentation_mouse_press"u8,
            -70 => "ti_on_init_map_icon"u8,
            -71 => "ti_on_order_issued"u8,
            -75 => "ti_on_switch_to_map"u8,
            -76 => "ti_scene_prop_deformation_finished"u8,
            -80 => "ti_on_shield_hit"u8,
            -100 => "ti_on_scene_prop_stepped_on"u8,
            -101 => "ti_on_init_missile"u8,
            -102 => "ti_on_agent_turn"u8,
            -103 => ctx.Options.Mode == Mode.WarbandScriptEnhancer450 ? "ti_on_agent_blocked"u8 : "ti_on_shield_hit"u8,
            -104 => "ti_on_missile_dive"u8,
            -105 => "ti_on_agent_start_reloading"u8,
            -106 => "ti_on_agent_end_reloading"u8,
            -107 => "ti_on_shield_penetrated"u8,
            -108 => "ti_on_scene_prop_is_deforming"u8,
            -109 => "ti_on_agent_fill_collision_capsule"u8,
            -110 => "ti_on_agent_fill_movement_capsule"u8,
            -111 => "ti_on_agent_block_crushed"u8,
            -112 => "ti_on_agent_routed"u8,
            -113 => "ti_on_agent_footstep_sound_played"u8,
            -114 => "ti_on_cheat_detected"u8,
            100000000 => "ti_once"u8,
            _ => default
        };

        if (!name.IsEmpty)
            writer.Write(name);
        else
            writer.Write(dblParam);
    }

    public static void WriteTriggerParam(this DecompilationContext ctx, Utf8FileWriter writer, ulong ui64Param) =>
        WriteTriggerParam(ctx, writer, unchecked((long)ui64Param));

    public static void WriteTriggerParam(this DecompilationContext ctx, Utf8FileWriter writer, long i64Param)
    {
        if (IsExactDouble(i64Param))
            WriteTriggerParam(ctx, writer, (double)i64Param);
        else
            writer.Write(unchecked((ulong)i64Param));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsExactDouble(long i64Param) => i64Param is >= -(1L << 53) and <= 1L << 53;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteIndentation(Utf8FileWriter writer, int indentation)
    {
        var spaces = Math.Max(indentation, 0) << 1;
        if (spaces == 0)
            return;

        var span = writer.Builder.GetSpan(spaces);
        span[..spaces].Fill((byte)' ');
        writer.Builder.Advance(spaces);
    }

    public static void PrintStatement(this DecompilationContext ctx, TokenizingFileReader reader, Utf8FileWriter writer,
        int recordsCount, ReadOnlySpan<byte> defaultIndentation)
    {
        var indentations = 0;

        for (var r = 0; r < recordsCount; r++)
        {
            var opCode = reader.ReadInt64();

            var hasNeg = (opCode & 0x80000000L) != 0;
            if (hasNeg)
                opCode ^= 0x80000000L;

            var hasThisOrNext = (opCode & 0x40000000L) != 0;
            if (hasThisOrNext)
                opCode ^= 0x40000000L;

            var rawCode = (int)(opCode & 0xFFFF);
            var op = ctx.FindOperator(rawCode);

            // (try_begin, try_for_range, try_for_agents etc.)
            var isBlockOpen = opCode is 4 or 6 or 7 or 11 or 12 or 15 or 16 or 17 or 18;
            if (isBlockOpen)
                indentations++;
            else if (opCode == 3) // try_end
                indentations--;

            var currentIndent = isBlockOpen || opCode == 5 // 5 = else_try
                ? indentations - 1 : indentations;

            WriteIndentation(writer, currentIndent);
            writer.Write(defaultIndentation);
            writer.Write((byte)'(');

            if (hasNeg && opCode is >= 30 and <= 32)
            {
                if (hasThisOrNext)
                    writer.Write("this_or_next|"u8);

                writer.Write(opCode switch
                {
                    30 => "lt"u8,
                    31 => "neq"u8,
                    _ => "le"u8
                });
            }
            else
            {
                if (hasNeg)
                    writer.Write("neg|"u8);
                if (hasThisOrNext)
                    writer.Write("this_or_next|"u8);

                writer.Write(op.Value);
            }

            var paramsCount = reader.ReadInt32();
            for (var p = 0; p < paramsCount; p++)
            {
                reader.ReadLexem(out ReadOnlySpan<byte> rawParam);
                writer.Write(", "u8);
                ctx.WriteParameter(writer, op, p, rawParam);
            }

            writer.WriteLine("),"u8);
        }
    }

    public static void WriteKey(Utf8FileWriter writer, ulong keyCode)
    {
        var name = keyCode switch
        {
            0x02 => "key_1"u8,
            0x03 => "key_2"u8,
            0x04 => "key_3"u8,
            0x05 => "key_4"u8,
            0x06 => "key_5"u8,
            0x07 => "key_6"u8,
            0x08 => "key_7"u8,
            0x09 => "key_8"u8,
            0x0A => "key_9"u8,
            0x0B => "key_0"u8,
            0x1E => "key_a"u8,
            0x30 => "key_b"u8,
            0x2E => "key_c"u8,
            0x20 => "key_d"u8,
            0x12 => "key_e"u8,
            0x21 => "key_f"u8,
            0x22 => "key_g"u8,
            0x23 => "key_h"u8,
            0x17 => "key_i"u8,
            0x24 => "key_j"u8,
            0x25 => "key_k"u8,
            0x26 => "key_l"u8,
            0x32 => "key_m"u8,
            0x31 => "key_n"u8,
            0x18 => "key_o"u8,
            0x19 => "key_p"u8,
            0x10 => "key_q"u8,
            0x13 => "key_r"u8,
            0x1F => "key_s"u8,
            0x14 => "key_t"u8,
            0x16 => "key_u"u8,
            0x2F => "key_v"u8,
            0x11 => "key_w"u8,
            0x2D => "key_x"u8,
            0x15 => "key_y"u8,
            0x2C => "key_z"u8,
            0x52 => "key_numpad_0"u8,
            0x4F => "key_numpad_1"u8,
            0x50 => "key_numpad_2"u8,
            0x51 => "key_numpad_3"u8,
            0x4B => "key_numpad_4"u8,
            0x4C => "key_numpad_5"u8,
            0x4D => "key_numpad_6"u8,
            0x47 => "key_numpad_7"u8,
            0x48 => "key_numpad_8"u8,
            0x49 => "key_numpad_9"u8,
            0x45 => "key_num_lock"u8,
            0xB5 => "key_numpad_slash"u8,
            0x37 => "key_numpad_multiply"u8,
            0x4A => "key_numpad_minus"u8,
            0x4E => "key_numpad_plus"u8,
            0x9C => "key_numpad_enter"u8,
            0x53 => "key_numpad_period"u8,
            0xD2 => "key_insert"u8,
            0xD3 => "key_delete"u8,
            0xC7 => "key_home"u8,
            0xCF => "key_end"u8,
            0xC9 => "key_page_up"u8,
            0xD1 => "key_page_down"u8,
            0xC8 => "key_up"u8,
            0xD0 => "key_down"u8,
            0xCB => "key_left"u8,
            0xCD => "key_right"u8,
            0x3B => "key_f1"u8,
            0x3C => "key_f2"u8,
            0x3D => "key_f3"u8,
            0x3E => "key_f4"u8,
            0x3F => "key_f5"u8,
            0x40 => "key_f6"u8,
            0x41 => "key_f7"u8,
            0x42 => "key_f8"u8,
            0x43 => "key_f9"u8,
            0x44 => "key_f10"u8,
            0x57 => "key_f11"u8,
            0x58 => "key_f12"u8,
            0x39 => "key_space"u8,
            0x01 => "key_escape"u8,
            0x1C => "key_enter"u8,
            0x0F => "key_tab"u8,
            0x0E => "key_back_space"u8,
            0x1A => "key_open_braces"u8,
            0x1B => "key_close_braces"u8,
            0x33 => "key_comma"u8,
            0x34 => "key_period"u8,
            0x35 => "key_slash"u8,
            0x2B => "key_back_slash"u8,
            0x0D => "key_equals"u8,
            0x0C => "key_minus"u8,
            0x27 => "key_semicolon"u8,
            0x28 => "key_apostrophe"u8,
            0x29 => "key_tilde"u8,
            0x3A => "key_caps_lock"u8,
            0x2A => "key_left_shift"u8,
            0x36 => "key_right_shift"u8,
            0x1D => "key_left_control"u8,
            0x9D => "key_right_control"u8,
            0x38 => "key_left_alt"u8,
            0xB8 => "key_right_alt"u8,
            0xE0 => "key_left_mouse_button"u8,
            0xE1 => "key_right_mouse_button"u8,
            0xE2 => "key_middle_mouse_button"u8,
            0xE3 => "key_mouse_button_4"u8,
            0xE4 => "key_mouse_button_5"u8,
            0xE5 => "key_mouse_button_6"u8,
            0xE6 => "key_mouse_button_7"u8,
            0xE7 => "key_mouse_button_8"u8,
            0xEE => "key_mouse_scroll_up"u8,
            0xEF => "key_mouse_scroll_down"u8,
            0xF0 => "key_xbox_a"u8,
            0xF1 => "key_xbox_b"u8,
            0xF2 => "key_xbox_x"u8,
            0xF3 => "key_xbox_y"u8,
            0xF4 => "key_xbox_dpad_up"u8,
            0xF5 => "key_xbox_dpad_down"u8,
            0xF6 => "key_xbox_dpad_right"u8,
            0xF7 => "key_xbox_dpad_left"u8,
            0xF8 => "key_xbox_start"u8,
            0xF9 => "key_xbox_back"u8,
            0xFA => "key_xbox_rbumber"u8,
            0xFB => "key_xbox_lbumber"u8,
            0xFC => "key_xbox_ltrigger"u8,
            0xFD => "key_xbox_rtrigger"u8,
            0xFE => "key_xbox_rstick"u8,
            0xFF => "key_xbox_lstick"u8,
            _ => default
        };

        if (!name.IsEmpty)
            writer.Write(name);
        else
            writer.WriteFormatted($"0x{keyCode:x}");
    }

    public static void WriteGameKey(Utf8FileWriter writer, ulong keyCode)
    {
        var name = keyCode switch
        {
            0 => "gk_move_forward"u8,
            1 => "gk_move_backward"u8,
            2 => "gk_move_left"u8,
            3 => "gk_move_right"u8,
            4 => "gk_action"u8,
            5 => "gk_jump"u8,
            6 => "gk_attack"u8,
            7 => "gk_defend"u8,
            8 => "gk_kick"u8,
            9 => "gk_toggle_weapon_mode"u8,
            10 => "gk_equip_weapon_1"u8,
            11 => "gk_equip_weapon_2"u8,
            12 => "gk_equip_weapon_3"u8,
            13 => "gk_equip_weapon_4"u8,
            14 => "gk_equip_primary_weapon"u8,
            15 => "gk_equip_secondary_weapon"u8,
            16 => "gk_drop_weapon"u8,
            17 => "gk_sheath_weapon"u8,
            18 => "gk_leave"u8,
            19 => "gk_zoom"u8,
            20 => "gk_view_char"u8,
            21 => "gk_cam_toggle"u8,
            22 => "gk_view_orders"u8,
            23 => "gk_order_1"u8,
            24 => "gk_order_2"u8,
            25 => "gk_order_3"u8,
            26 => "gk_order_4"u8,
            27 => "gk_order_5"u8,
            28 => "gk_order_6"u8,
            29 => "gk_everyone_hear"u8,
            30 => "gk_infantry_hear"u8,
            31 => "gk_archers_hear"u8,
            32 => "gk_cavalry_hear"u8,
            33 => "gk_group3_hear"u8,
            34 => "gk_group4_hear"u8,
            35 => "gk_group5_hear"u8,
            36 => "gk_group6_hear"u8,
            37 => "gk_group7_hear"u8,
            38 => "gk_group8_hear"u8,
            39 => "gk_reverse_order_group"u8,
            40 => "gk_everyone_around_hear"u8,
            41 => "gk_mp_message_all"u8,
            42 => "gk_mp_message_team"u8,
            43 => "gk_character_window"u8,
            44 => "gk_inventory_window"u8,
            45 => "gk_party_window"u8,
            46 => "gk_quests_window"u8,
            47 => "gk_game_log_window"u8,
            48 => "gk_quick_save"u8,
            49 => "gk_crouch"u8,
            50 => "gk_order_7"u8,
            51 => "gk_order_8"u8,
            _ => default
        };

        if (!name.IsEmpty)
            writer.Write(name);
        else
            writer.WriteFormatted($"0x{keyCode:x}");
    }

    public static void WriteTextFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;
        ReadOnlySpan<uint> flagMasks =
        [
            0x00000004, 0x00000008, 0x00000010,
            0x00000800, 0x00001000, 0x00002000,
            0x00008000, 0x00010000, 0x00020000,
            0x00040000, 0x00080000
        ];

        for (var i = 0; i < flagMasks.Length; i++)
        {
            if ((flag & flagMasks[i]) == 0)
                continue;

            if (hasAny)
                writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("tf_left_align"u8); break;
                case 1: writer.Write("tf_right_align"u8); break;
                case 2: writer.Write("tf_center_justify"u8); break;
                case 3: writer.Write("tf_double_space"u8); break;
                case 4: writer.Write("tf_vertical_align_center"u8); break;
                case 5: writer.Write("tf_scrollable"u8); break;
                case 6: writer.Write("tf_single_line"u8); break;
                case 7: writer.Write("tf_with_outline"u8); break;
                case 8: writer.Write("tf_scrollable_style_2"u8); break;
                case 9: writer.Write("tf_scrollable_horizontal"u8); break;
                case 10: writer.Write("tf_scrollable_horizontal_style_2"u8); break;
            }
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void WriteCharacterAttribute(Utf8FileWriter writer, ulong attribute)
    {
        switch (attribute)
        {
            case 0:
                writer.Write("ca_strength"u8);
                break;
            case 1:
                writer.Write("ca_agility"u8);
                break;
            case 2:
                writer.Write("ca_intelligence"u8);
                break;
            case 3:
                writer.Write("ca_charisma"u8);
                break;
            default:
                writer.Write(attribute);
                break;
        }
    }

    public static void WriteWeaponProficiency(Utf8FileWriter writer, ulong proficiency)
    {
        switch (proficiency)
        {
            case 0:
                writer.Write("wpt_one_handed_weapon");
                break;
            case 1:
                writer.Write("wpt_two_handed_weapon");
                break;
            case 2:
                writer.Write("wpt_polearm");
                break;
            case 3:
                writer.Write("wpt_archery");
                break;
            case 4:
                writer.Write("wpt_crossbow");
                break;
            case 5:
                writer.Write("wpt_throwing");
                break;
            case 6:
                writer.Write("wpt_firearm");
                break;
            default:
                writer.Write(proficiency);
                break;
        }
    }

    public static void WriteInventorySlot(Utf8FileWriter writer, ulong slot)
    {
        switch (slot)
        {
            case 0: writer.Write("ek_item_0"u8); break;
            case 1: writer.Write("ek_item_1"u8); break;
            case 2: writer.Write("ek_item_2"u8); break;
            case 3: writer.Write("ek_item_3"u8); break;
            case 4: writer.Write("ek_head"u8); break;
            case 5: writer.Write("ek_body"u8); break;
            case 6: writer.Write("ek_foot"u8); break;
            case 7: writer.Write("ek_gloves"u8); break;
            case 8: writer.Write("ek_horse"u8); break;
            case 9: writer.Write("ek_food"u8); break;
            default: writer.Write(slot); break;
        }
    }

    public static void WriteTooltip(Utf8FileWriter writer, ulong t)
    {
        var name = t switch
        {
            1 => "tooltip_agent"u8,
            2 => "tooltip_horse"u8,
            3 => "tooltip_my_horse"u8,
            5 => "tooltip_container"u8,
            6 => "tooltip_door"u8,
            7 => "tooltip_item"u8,
            8 => "tooltip_leave_area"u8,
            9 => "tooltip_prop"u8,
            10 => "tooltip_destructible_prop"u8,
            _ => default
        };

        if (!name.IsEmpty)
            writer.Write(name);
        else
            writer.Write(t);
    }

    public static void WriteColor(Utf8FileWriter writer, ulong color)
    {
        switch (color)
        {
            case <= 0xFFFFFFFFUL and > 0x00FFFFFFUL:
                writer.WriteFormatted($"0x{color:X8}");
                break;
            case <= 0x00FFFFFFUL:
                writer.WriteFormatted($"0x{color:X6}");
                break;
            default:
                writer.WriteFormatted($"0x{color:X}");
                break;
        }
    }

    public static void WriteAlpha(Utf8FileWriter writer, ulong alpha)
    {
        if (alpha <= 0xFFUL)
            writer.WriteFormatted($"0x{alpha:X2}");
        else
            writer.WriteFormatted($"0x{alpha:X}");
    }

    public static void WriteSortMode(Utf8FileWriter writer, ulong sm)
    {
        switch (sm)
        {
            case 0x0:
                writer.Write((byte)'0');
                break;
            case 0x1:
                writer.Write("sort_f_desc"u8);
                break;
            case 0x10:
                writer.Write("sort_f_ci"u8);
                break;
            case 0x11:
                writer.Write("sort_f_ci | sort_f_desc"u8);
                break;
            default:
                writer.Write(sm);
                break;
        }
    }

    public static void WriteBodyMetaMesh(Utf8FileWriter writer, ulong bmm)
    {
        switch (bmm)
        {
            case 0: writer.Write("bmm_head"u8); break;
            case 1: writer.Write("bmm_beard"u8); break;
            case 2: writer.Write("bmm_hair"u8); break;
            case 3: writer.Write("bmm_helmet"u8); break;
            case 4: writer.Write("bmm_armor"u8); break;
            case 5: writer.Write("bmm_trousers"u8); break;
            case 6: writer.Write("bmm_left_foot"u8); break;
            case 7: writer.Write("bmm_right_foot"u8); break;
            case 8: writer.Write("bmm_armature"u8); break;
            case 9: writer.Write("bmm_item_1"u8); break;
            case 10: writer.Write("bmm_item_2"u8); break;
            case 11: writer.Write("bmm_item_3"u8); break;
            case 12: writer.Write("bmm_item_4"u8); break;
            case 13: writer.Write("bmm_missile_1"u8); break;
            case 14: writer.Write("bmm_missile_2"u8); break;
            case 15: writer.Write("bmm_missile_3"u8); break;
            case 16: writer.Write("bmm_missile_4"u8); break;
            case 17: writer.Write("bmm_carry_1"u8); break;
            case 18: writer.Write("bmm_carry_2"u8); break;
            case 19: writer.Write("bmm_carry_3"u8); break;
            case 20: writer.Write("bmm_carry_4"u8); break;
            case 21: writer.Write("bmm_unknown_2"u8); break;
            case 22: writer.Write("bmm_left_hand"u8); break;
            case 23: writer.Write("bmm_right_hand"u8); break;
            case 24: writer.Write("bmm_left_bracer"u8); break;
            case 25: writer.Write("bmm_right_bracer"u8); break;
            case 26: writer.Write("bmm_banner"u8); break;
            case 27: writer.Write("bmm_name"u8); break;
            default: writer.Write(bmm); break;
        }
    }

    public static void WriteAttackDirection(Utf8FileWriter writer, ulong t)
    {
        switch (t)
        {
            case 0:
                writer.Write("atk_thrust"u8);
                break;
            case 1:
                writer.Write("atk_right_swing"u8);
                break;
            case 2:
                writer.Write("atk_left_swing"u8);
                break;
            case 3:
                writer.Write("atk_overhead"u8);
                break;
            default:
                writer.Write(t);
                break;
        }
    }

    public static void WriteAntiCheatOption(Utf8FileWriter writer, ulong t)
    {
        switch (t)
        {
            case 0: writer.Write("aco_mode"u8); break;
            case 1: writer.Write("aco_kick_on_detection"u8); break;
            case 2: writer.Write("aco_exempt_admins"u8); break;
            case 3: writer.Write("aco_auto_temp_ban_seconds"u8); break;
            case 4: writer.Write("aco_report_cooldown"u8); break;
            case 10: writer.Write("aco_validate_seed"u8); break;
            case 11: writer.Write("aco_server_authoritative_seed"u8); break;
            case 12: writer.Write("aco_seed_mismatch_max"u8); break;
            case 20: writer.Write("aco_detect_aim_snap"u8); break;
            case 21: writer.Write("aco_aim_snap_deg_per_sec"u8); break;
            case 22: writer.Write("aco_aim_snap_correlation_ms"u8); break;
            case 23: writer.Write("aco_aim_snap_max_count"u8); break;
            case 24: writer.Write("aco_aim_snap_window"u8); break;
            case 30: writer.Write("aco_detect_time_skew"u8); break;
            case 31: writer.Write("aco_max_time_skew_ratio"u8); break;
            case 32: writer.Write("aco_time_skew_windows"u8); break;
            case 33: writer.Write("aco_time_skew_window_span"u8); break;
            case 40: writer.Write("aco_detect_spread_luck"u8); break;
            case 41: writer.Write("aco_spread_window_shots"u8); break;
            case 42: writer.Write("aco_spread_luck_mean"u8); break;
            case 50: writer.Write("aco_detect_attack_cadence"u8); break;
            case 51: writer.Write("aco_max_melee_attacks"u8); break;
            case 52: writer.Write("aco_max_ranged_attacks"u8); break;
            case 53: writer.Write("aco_attack_cadence_window"u8); break;
            case 60: writer.Write("aco_detect_auto_block"u8); break;
            case 61: writer.Write("aco_auto_block_samples"u8); break;
            case 62: writer.Write("aco_auto_block_match_rate"u8); break;
            case 63: writer.Write("aco_auto_block_reaction_ms"u8); break;
            case 64: writer.Write("aco_auto_block_feint_window_ms"u8); break;
            case 65: writer.Write("aco_auto_block_feint_follows"u8); break;
            case 66: writer.Write("aco_auto_block_view_cone"u8); break;
            case 67: writer.Write("aco_auto_block_offscreen_min"u8); break;
            case 70: writer.Write("aco_detect_auto_attack"u8); break;
            case 71: writer.Write("aco_auto_attack_samples"u8); break;
            case 72: writer.Write("aco_auto_attack_open_rate"u8); break;
            case 73: writer.Write("aco_auto_attack_reaction_ms"u8); break;
            case 74: writer.Write("aco_auto_attack_feint_window_ms"u8); break;
            case 75: writer.Write("aco_auto_attack_feint_follows"u8); break;
            case 76: writer.Write("aco_auto_attack_chamber_rate"u8); break;
            case 77: writer.Write("aco_auto_attack_chamber_min"u8); break;
            case 80: writer.Write("aco_detect_aim_lead"u8); break;
            case 81: writer.Write("aco_aim_lead_cone"u8); break;
            case 82: writer.Write("aco_aim_lead_max_range"u8); break;
            case 83: writer.Write("aco_aim_lead_hard_shots"u8); break;
            case 84: writer.Write("aco_aim_lead_hard_difficulty"u8); break;
            case 85: writer.Write("aco_aim_lead_max_err"u8); break;
            case 86: writer.Write("aco_aim_lead_flat_ratio"u8); break;
            default: writer.Write(t); break;
        }
    }

    public static void WriteAntiCheatStatistic(Utf8FileWriter writer, ulong t)
    {
        switch (t)
        {
            case 0: writer.Write("acs_detections"u8); break;
            case 1: writer.Write("acs_seed_mismatches"u8); break;
            case 2: writer.Write("acs_time_skew_ratio"u8); break;
            case 3: writer.Write("acs_time_skew_windows"u8); break;
            case 4: writer.Write("acs_max_aim_speed"u8); break;
            case 5: writer.Write("acs_aim_snaps"u8); break;
            case 6: writer.Write("acs_spread_mean"u8); break;
            case 7: writer.Write("acs_spread_shots"u8); break;
            case 8: writer.Write("acs_melee_attacks_in_window"u8); break;
            case 9: writer.Write("acs_ranged_attacks_in_window"u8); break;
            case 10: writer.Write("acs_autoblock_samples"u8); break;
            case 11: writer.Write("acs_autoblock_match"u8); break;
            case 12: writer.Write("acs_autoblock_reaction_ms"u8); break;
            case 13: writer.Write("acs_autoblock_feint_follows"u8); break;
            case 14: writer.Write("acs_autoblock_offscreen"u8); break;
            case 15: writer.Write("acs_autoattack_samples"u8); break;
            case 16: writer.Write("acs_autoattack_open_rate"u8); break;
            case 17: writer.Write("acs_autoattack_reaction_ms"u8); break;
            case 18: writer.Write("acs_autoattack_feint_follows"u8); break;
            case 19: writer.Write("acs_autoattack_chambers"u8); break;
            case 20: writer.Write("acs_autoattack_chamber_rate"u8); break;
            case 21: writer.Write("acs_aimlead_hard_shots"u8); break;
            case 22: writer.Write("acs_aimlead_err_deg"u8); break;
            case 23: writer.Write("acs_aimlead_flat_ratio"u8); break;
            case 24: writer.Write("acs_time_skew_max"u8); break;
            case 25: writer.Write("acs_time_skew_stall"u8); break;
            default: writer.Write(t); break;
        }
    }
}