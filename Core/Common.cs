using System;

namespace Decomp.Core
{
    public enum Mode
    {
        Caribbean = 3, //Caribbean
        WarbandScriptEnhancer450 = 2, //Warband v1.173 + WSE
        WarbandScriptEnhancer320 = 1, //Warband v1.153 + WSE
        Vanilla = 0 //M&B v1.011/1.010
    }

    internal static class Common
    {
        public static ReadOnlySpan<byte> ModuleConstantsText => "from ID_animations import *\n"u8 +
                                                                "from ID_factions import *\n"u8 +
                                                                "from ID_info_pages import *\n"u8 +
                                                                "from ID_items import *\n"u8 +
                                                                "from ID_map_icons import *\n"u8 +
                                                                "from ID_menus import *\n"u8 +
                                                                "from ID_meshes import *\n"u8 +
                                                                "from ID_mission_templates import *\n"u8 +
                                                                "from ID_music import *\n"u8 +
                                                                "from ID_particle_systems import *\n"u8 +
                                                                "from ID_parties import *\n"u8 +
                                                                "from ID_party_templates import *\n"u8 +
                                                                "from ID_postfx_params import *\n"u8 +
                                                                "from ID_presentations import *\n"u8 +
                                                                "from ID_quests import *\n"u8 +
                                                                "from ID_scene_props import *\n"u8 +
                                                                "from ID_scenes import *\n"u8 +
                                                                "from ID_scripts import *\n"u8 +
                                                                "from ID_skills import *\n"u8 +
                                                                "from ID_sounds import *\n"u8 +
                                                                "from ID_strings import *\n"u8 +
                                                                "from ID_tableau_materials import *\n"u8 +
                                                                "from ID_troops import *\n"u8;

        public static ReadOnlySpan<byte> ModuleConstantsVanillaText => "from ID_animations import *\n"u8 +
                                                                       "from ID_factions import *\n"u8 +
                                                                       "from ID_items import *\n"u8 +
                                                                       "from ID_map_icons import *\n"u8 +
                                                                       "from ID_menus import *\n"u8 +
                                                                       "from ID_meshes import *\n"u8 +
                                                                       "from ID_mission_templates import *\n"u8 +
                                                                       "from ID_music import *\n"u8 +
                                                                       "from ID_particle_systems import *\n"u8 +
                                                                       "from ID_parties import *\n"u8 +
                                                                       "from ID_party_templates import *\n"u8 +
                                                                       "from ID_presentations import *\n"u8 +
                                                                       "from ID_quests import *\n"u8 +
                                                                       "from ID_scenes import *\n"u8 +
                                                                       "from ID_scene_props import *\n"u8 +
                                                                       "from ID_scripts import *\n"u8 +
                                                                       "from ID_skills import *\n"u8 +
                                                                       "from ID_sounds import *\n"u8 +
                                                                       "from ID_strings import *\n"u8 +
                                                                       "from ID_tableau_materials import *\n"u8 +
                                                                       "from ID_troops import *\n"u8;

        /*public static void WriteCommonIdentifier(
            Utf8FileWriter writer,
            ReadOnlySpan<byte> prefix,
            IReadOnlyList<string> array,
            int index,
            bool useQuotes = false)
        {
            if ((uint)index >= (uint)array.Count)
            {
                writer.Write(index);
                return;
            }

            if (useQuotes)
                writer.Write((byte)'"');

            writer.Write(prefix);
            if (!prefix.IsEmpty && prefix[^1] != (byte)'_')
                writer.Write((byte)'_');

            writer.Write(array[index]);

            if (useQuotes)
                writer.Write((byte)'"');
        }

        public static void WriteCommonIdentifier(Utf8FileWriter writer, ReadOnlySpan<byte> prefix, IReadOnlyList<string> array,
            ulong index, bool useQuotes = false)
        {
            if (index >= (ulong)array.Count)
            {
                writer.Write(index);
                return;
            }

            if (useQuotes)
                writer.Write((byte)'"');

            writer.Write(prefix);
            if (!prefix.IsEmpty && prefix[^1] != (byte)'_')
                writer.Write((byte)'_');

            writer.Write(array[(int)index]);

            if (useQuotes)
                writer.Write((byte)'"');
        }

        public static void WriteCommonIdentifier(Utf8FileWriter writer, ReadOnlySpan<byte> prefix, IReadOnlyList<byte[]> array,
            ulong index, bool useQuotes = false)
        {
            if (index >= (ulong)array.Count)
            {
                writer.Write(index);
                return;
            }

            if (useQuotes)
                writer.Write((byte)'"');

            writer.Write(prefix);
            if (!prefix.IsEmpty && prefix[^1] != (byte)'_')
                writer.Write((byte)'_');

            writer.Write(array[(int)index]);

            if (useQuotes)
                writer.Write((byte)'"');
        }*/

        
    }
}
