using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public static class SceneProps
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("scene_props.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        reader.SkipLine(); // "scene_propsfile version 1"
        var count = reader.ReadInt32();

        var sceneProps = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId; // cut "spr_"
            sceneProps[i] = idSpan.ToArray();

            // skip flags, reserved(0), mesh_name, collision_name
            for (var j = 0; j < 4; j++)
                reader.SkipLexem();

            var triggersCount = reader.ReadInt32();
            while (triggersCount > 0)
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

                triggersCount--;
            }
        }

        return sceneProps;
    }

    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;

        var hitPoints = (flag >> 20) & 0xFF;
        if (hitPoints != 0)
        {
            writer.Write("spr_hit_points("u8);
            writer.Write(hitPoints);
            writer.Write((byte)')');
            hasAny = true;
        }

        var useTime = (flag >> 28) & 0xFF;
        if (useTime != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.Write("spr_use_time("u8);
            writer.Write(useTime);
            writer.Write((byte)')');
            hasAny = true;
        }

        ReadOnlySpan<uint> flagMasks =
        [
            0x0000000D, 0x0000000C, 0x0000000B, 0x0000000A, 0x00000009, 0x00000008,
            0x00000005, 0x00000100, 0x00000200, 0x00000400, 0x00000800, 0x00001000,
            0x00002000, 0x00004000, 0x00008000, 0x00010000, 0x00020000, 0x00040000,
            0x00080000, 0x00100000, 0x00200000, 0x01000000, 0x02000000, 0x10000000
        ];

        for (var i = 0; i < flagMasks.Length; i++)
        {
            var mask = flagMasks[i];
            if ((flag & mask) != mask)
                continue;

            flag ^= mask;
            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("sokf_type_player_limiter"u8); break;
                case 1: writer.Write("sokf_type_barrier3d"u8); break;
                case 2: writer.Write("sokf_type_ladder"u8); break;
                case 3: writer.Write("sokf_type_barrier_leave"u8); break;
                case 4: writer.Write("sokf_type_barrier"u8); break;
                case 5: writer.Write("sokf_type_ai_limiter"u8); break;
                case 6: writer.Write("sokf_type_container"u8); break;
                case 7: writer.Write("sokf_add_fire"u8); break;
                case 8: writer.Write("sokf_add_smoke"u8); break;
                case 9: writer.Write("sokf_add_light"u8); break;
                case 10: writer.Write("sokf_show_hit_point_bar"u8); break;
                case 11: writer.Write("sokf_place_at_origin"u8); break;
                case 12: writer.Write("sokf_dynamic"u8); break;
                case 13: writer.Write("sokf_invisible"u8); break;
                case 14: writer.Write("sokf_destructible"u8); break;
                case 15: writer.Write("sokf_moveable"u8); break;
                case 16: writer.Write("sokf_face_player"u8); break;
                case 17: writer.Write("sokf_dynamic_physics"u8); break;
                case 18: writer.Write("sokf_missiles_not_attached"u8); break;
                case 19: writer.Write("sokf_enforce_shadows"u8); break;
                case 20: writer.Write("sokf_dont_move_agent_over"u8); break;
                case 21: writer.Write("sokf_handle_as_flora"u8); break;
                case 22: writer.Write("sokf_static_movement"u8); break;
                case 23: writer.Write("sokf_weapon_knock_back_collision"u8); break;
            }
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }

    public static void Decompile(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("scene_props.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_scene_props.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.SceneProps);

        reader.SkipLine(); // "scene_propsfile version 1"
        var count = reader.ReadInt32();

        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            var flag = reader.ReadUInt32();
            reader.SkipLexem(); // reserved int

            reader.ReadLexem(out ReadOnlySpan<byte> meshName);
            reader.ReadLexem(out ReadOnlySpan<byte> collisionName);

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", "u8);
            WriteFlags(writer, flag);
            writer.Write(", \""u8);
            writer.Write(meshName);
            writer.Write("\", \""u8);
            writer.Write(collisionName);
            writer.Write("\", ["u8);

            var triggersCount = reader.ReadInt32();
            for (var t = 0; t < triggersCount; t++)
            {
                var interval = reader.ReadDouble();
                writer.Write("\n    ("u8);
                ctx.WriteTriggerParam(writer, interval);
                writer.Write(",[\n"u8);

                var recordsCount = reader.ReadInt32();
                if (recordsCount != 0)
                    ctx.PrintStatement(reader, writer, recordsCount, "      "u8);

                writer.WriteLine("    ]),"u8);
            }

            writer.WriteLine(triggersCount > 0 ? "  ]),\n"u8 : "]),\n"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_scene_props.py", ctx.SceneProps, "spr"u8);
    }
}
