using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace Decomp.Core;

public static class Animations
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("actions.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        var count = reader.ReadInt32();

        var animations = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out animations[i]))
                break;

            reader.SkipLexem(); // animFlags
            reader.SkipLexem(); // masterAnimFlags

            var sequencesCount = reader.ReadInt32();
            for (var s = 0; s < sequencesCount; s++)
                reader.SkipLine(); // The entire sequence (10 tokens) on a single line
        }

        return animations;
    }

    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        ReadOnlySpan<uint> flagMasks =
        [
            0x00000001, 0x00000002, 0x00000100, 0x00000200,
            0x00000400, 0x00000800, 0x00001000, 0x00002000,
            0x00004000, 0x00008000, 0x00010000, 0x00020000,
            0x00040000, 0x00080000, 0x00100000, 0x00200000,
            0x00000004
        ];

        var hasAny = false;
        var animLength = (flag & 0xFF000000) >> 24;
        if (animLength != 0)
        {
            flag ^= 0xFF000000;
            writer.Write("acf_anim_length("u8);
            writer.Write(animLength);
            writer.Write((byte)')');
            hasAny = true;
        }

        for (var f = 0; f < flagMasks.Length; f++)
        {
            if ((flag & flagMasks[f]) == 0)
                continue;

            if (hasAny)
                writer.Write((byte)'|');
            hasAny = true;

            switch (f)
            {
                case 0: writer.Write("acf_synch_with_horse"u8); break;
                case 1: writer.Write("acf_align_with_ground"u8); break;
                case 2: writer.Write("acf_enforce_lowerbody"u8); break;
                case 3: writer.Write("acf_enforce_rightside"u8); break;
                case 4: writer.Write("acf_enforce_all"u8); break;
                case 5: writer.Write("acf_lock_rotation"u8); break;
                case 6: writer.Write("acf_parallels_for_look_slope"u8); break;
                case 7: writer.Write("acf_lock_camera"u8); break;
                case 8: writer.Write("acf_displace_position"u8); break;
                case 9: writer.Write("acf_ignore_slope"u8); break;
                case 10: writer.Write("acf_thrust"u8); break;
                case 11: writer.Write("acf_right_cut"u8); break;
                case 12: writer.Write("acf_left_cut"u8); break;
                case 13: writer.Write("acf_overswing"u8); break;
                case 14: writer.Write("acf_rot_vertical_bow"u8); break;
                case 15: writer.Write("acf_rot_vertical_sword"u8); break;
                case 16: writer.Write("acf_apply_slope_for_human"u8); break;
            }
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void WriteMasterFlags(Utf8FileWriter writer, uint masterFlags)
    {
        var hasAny = false;
        var priority = masterFlags & 0xFF;

        var priorityName = priority switch
        {
            2 => "amf_priority_jump"u8,
            1 => "amf_priority_continue"u8,
            10 => "amf_priority_attack"u8,
            12 => "amf_priority_cancel"u8,
            14 => "amf_priority_defend"u8,
            15 => "amf_priority_defend_parry"u8,
            33 => "amf_priority_kick"u8,
            60 => "amf_priority_reload"u8,
            64 => "amf_priority_mount"u8,
            70 => "amf_priority_equip"u8,
            74 => "amf_priority_rear"u8,
            80 => "amf_priority_striked"u8,
            81 => "amf_priority_fall_from_horse"u8,
            95 => "amf_priority_die"u8,
            _ => default
        };

        if (!priorityName.IsEmpty)
        {
            writer.Write(priorityName);
            masterFlags ^= priority;
            hasAny = true;
        }

        var rider = masterFlags & 0xF000;
        var riderName = rider switch
        {
            0x00001000 => "amf_rider_rot_bow"u8,
            0x00002000 => "amf_rider_rot_throw"u8,
            0x00003000 => "amf_rider_rot_crossbow"u8,
            0x00004000 => "amf_rider_rot_pistol"u8,
            0x00005000 => "amf_rider_rot_overswing"u8,
            0x00006000 => "amf_rider_rot_thrust"u8,
            0x00007000 => "amf_rider_rot_swing_right"u8,
            0x00008000 => "amf_rider_rot_swing_left"u8,
            0x00009000 => "amf_rider_rot_couched_lance"u8,
            0x0000A000 => "amf_rider_rot_shield"u8,
            0x0000B000 => "amf_rider_rot_defend"u8,
            _ => default
        };

        if (!riderName.IsEmpty)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write(riderName);
            masterFlags ^= rider;
            hasAny = true;
        }

        ReadOnlySpan<uint> actionMasks =
        [
            0x00010000, 0x00100000, 0x00200000, 0x00400000,
            0x00800000, 0x01000000, 0x02000000, 0x04000000,
            0x08000000, 0x10000000, 0x20000000, 0x40000000,
            0x80000000
        ];

        for (var f = 0; f < actionMasks.Length; f++)
        {
            if ((masterFlags & actionMasks[f]) == 0)
                continue;

            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (f)
            {
                case 0: writer.Write("amf_start_instantly"u8); break;
                case 1: writer.Write("amf_use_cycle_period"u8); break;
                case 2: writer.Write("amf_use_weapon_speed"u8); break;
                case 3: writer.Write("amf_use_defend_speed"u8); break;
                case 4: writer.Write("amf_accurate_body"u8); break;
                case 5: writer.Write("amf_client_prediction"u8); break;
                case 6: writer.Write("amf_play"u8); break;
                case 7: writer.Write("amf_keep"u8); break;
                case 8: writer.Write("amf_restart"u8); break;
                case 9: writer.Write("amf_hide_weapon"u8); break;
                case 10: writer.Write("amf_client_owner_prediction"u8); break;
                case 11: writer.Write("amf_use_inertia"u8); break;
                case 12: writer.Write("amf_continue_to_next"u8); break;
            }
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void WriteSequenceFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;
        var sequenceBlend = flag & 0xFF;
        if (sequenceBlend != 0)
        {
            writer.Write("arf_blend_in_"u8);
            writer.Write(sequenceBlend - 1);
            hasAny = true;
        }

        ReadOnlySpan<uint> seqMasks =
        [
            0x00000100, 0x00000200, 0x01000000, 0x02000000,
            0x04000000, 0x10000000, 0x20000000, 0x40000000,
            0x80000000
        ];

        for (var f = 0; f < seqMasks.Length; f++)
        {
            if ((flag & seqMasks[f]) == 0)
                continue;

            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (f)
            {
                case 0: writer.Write("arf_make_walk_sound"u8); break;
                case 1: writer.Write("arf_make_custom_sound"u8); break;
                case 2: writer.Write("arf_two_handed_blade"u8); break;
                case 3: writer.Write("arf_lancer"u8); break;
                case 4: writer.Write("arf_stick_item_to_left_hand"u8); break;
                case 5: writer.Write("arf_cyclic"u8); break;
                case 6: writer.Write("arf_use_walk_progress"u8); break;
                case 7: writer.Write("arf_use_stand_progress"u8); break;
                case 8: writer.Write("arf_use_inv_walk_progress"u8); break;
            }
        }

        /* preserve unknown bits: fix from YaseenAlali/warband-decomp */
        var unknownBits = flag & ~0xF70003FFu;
        if (unknownBits != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.WriteFormatted($"0x{unknownBits:X8}");
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static float DecompileByte(byte bParam) => (float)Math.Round(bParam / 255.0, 2);

    public static void WriteUnPack2F(Utf8FileWriter writer, uint pack)
    {
        /* fix from YaseenAlali/warband-decomp */
        var d2 = DecompileByte((byte)((pack & 0xFF00) >> 8));
        var d1 = DecompileByte((byte)(pack & 0xFF));
        writer.Write("pack2f("u8);
        writer.Write(d1);
        writer.Write(", "u8);
        writer.Write(d2);
        writer.Write((byte)')');
    }

    public static void WriteUnPack4F(Utf8FileWriter writer, uint pack)
    {
        /* fix from YaseenAlali/warband-decomp */
        var d4 = DecompileByte((byte)((pack & 0xFF000000) >> 24));
        var d3 = DecompileByte((byte)((pack & 0xFF0000) >> 16));
        var d2 = DecompileByte((byte)((pack & 0xFF00) >> 8));
        var d1 = DecompileByte((byte)(pack & 0xFF));
        writer.Write("pack4f("u8);
        writer.Write(d1);
        writer.Write(", "u8);
        writer.Write(d2);
        writer.Write(", "u8);
        writer.Write(d3);
        writer.Write(", "u8);
        writer.Write(d4);
        writer.Write((byte)')');
    }

    public static void WritePack(Utf8FileWriter writer, uint pack)
    {
        switch (pack)
        {
            case 0:
                writer.Write((byte)'0');
                break;
            case <= 0xFFFF:
                WriteUnPack2F(writer, pack);
                break;
            default:
                WriteUnPack4F(writer, pack);
                break;
        }
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("actions.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_animations.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Animations);

        var count = reader.ReadInt32();
        var animations = new byte[count][];
        Span<double> dd = stackalloc double[5];
        for (var a = 0; a < count; a++)
        {
            if (!reader.ReadLexem(out animations[a]))
                break;
            var animFlags = reader.ReadUInt32();
            var masterAnimFlags = reader.ReadUInt32();
            writer.Write("  [\""u8);
            writer.Write(animations[a]);
            writer.Write("\", "u8);
            WriteFlags(writer, animFlags);
            writer.Write(", "u8);
            WriteMasterFlags(writer, masterAnimFlags);
            writer.WriteLine(","u8);
            var sequencesCount = reader.ReadInt32();
            for (var s = 0; s < sequencesCount; s++)
            {
                var duration = reader.ReadDouble();
                reader.ReadLexem(out ReadOnlySpan<byte> seqName);
                var beginFrame = reader.ReadInt32();
                var endingFrame = reader.ReadInt32();
                var seqFlags = reader.ReadUInt32();
                writer.Write("    ["u8);
                writer.Write(duration);
                writer.Write(", \""u8);
                writer.Write(seqName);
                writer.Write("\", "u8);
                writer.Write(beginFrame);
                writer.Write(", "u8);
                writer.Write(endingFrame);
                writer.Write(", "u8);
                WriteSequenceFlags(writer, seqFlags);
                var allZeroes = true;
                for (var d = 0; d < 5; d++)
                {
                    dd[d] = reader.ReadDouble();
                    if ((BitConverter.DoubleToInt64Bits(dd[d]) & long.MaxValue) != 0)
                        allZeroes = false;
                }
                if (!allZeroes)
                {
                    writer.Write(", "u8);
                    WritePack(writer, (uint)dd[0]);
                    writer.Write(", ("u8);
                    writer.Write(dd[1]);
                    writer.Write(", "u8);
                    writer.Write(dd[2]);
                    writer.Write(", "u8);
                    writer.Write(dd[3]);
                    writer.Write("), "u8);
                    writer.Write(dd[4]);
                }
                writer.WriteLine("],"u8);
            }
            writer.WriteLine("  ],"u8);
        }
        writer.Write((byte)']');
        ctx.GenerateId("ID_animations.py", animations, "anim"u8);
        return animations;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}