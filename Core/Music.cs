using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Music
{
    private static byte[] SanitizeTrackId(ReadOnlySpan<byte> fileName)
    {
        var dotIndex = fileName.LastIndexOf((byte)'.');
        if (dotIndex > 0)
            fileName = fileName[..dotIndex];

        if (fileName.IsEmpty)
            return Encoding.UTF8.GetBytes($"unnamed_{Guid.NewGuid():N}"); /* it will be unique, I promise */

        var startsWithDigit = (uint)(fileName[0] - '0') < 10;
        var offset = startsWithDigit ? 1 : 0;
        var result = GC.AllocateUninitializedArray<byte>(fileName.Length + offset);

        if (startsWithDigit)
            result[0] = (byte)'_';

        for (var i = 0; i < fileName.Length; i++)
        {
            var b = fileName[i];
            if ((uint)(b - 'A') < 26)
                result[offset + i] = (byte)(b + 32);
            else if ((uint)(b - 'a') < 26 || (uint)(b - '0') < 10 || b == '_')
                result[offset + i] = b;
            else
                result[offset + i] = (byte)'_';
        }

        return result;
    }
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("music.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        var count = reader.ReadInt32();

        var music = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawTrack))
                break;

            var idSpan = rawTrack.Length >= 4 ? rawTrack[..^4] : rawTrack; // cut ".ogg"/".mp3"
            music[i] = SanitizeTrackId(idSpan);
            reader.SkipLine();
        }

        return music;
    }

    public static void WriteFlags(Utf8FileWriter writer, uint flag)
    {
        var hasAny = false;
        var culture = flag & 0x3F;

        if (culture == 0x3F)
        {
            writer.Write("mtf_culture_all"u8);
            flag ^= 0x3F;
            hasAny = true;
        }
        else if (culture != 0)
        {
            for (uint t = 1, i = 1; t <= 0x20; t <<= 1, i++)
            {
                if ((culture & t) == 0)
                    continue;

                if (hasAny) writer.Write((byte)'|');
                writer.Write("mtf_culture_"u8);
                writer.Write(i);
                flag ^= t;
                hasAny = true;
            }
        }

        ReadOnlySpan<uint> flagMasks =
        [
            0x00000040, 0x00000080, 0x00000100, 0x00000200, 0x00000400,
            0x00000800, 0x00001000, 0x00002000, 0x00004000, 0x00008000,
            0x00010000, 0x00020000, 0x00040000, 0x00080000, 0x00100000,
            0x00200000, 0x00400000, 0x00800000, 0x01000000, 0x02000000,
            0x10000000
        ];

        for (var i = 0; i < flagMasks.Length; i++)
        {
            var mask = flagMasks[i];
            if ((flag & mask) == 0)
                continue;

            if (hasAny) writer.Write((byte)'|');
            hasAny = true;

            switch (i)
            {
                case 0: writer.Write("mtf_looping"u8); break;
                case 1: writer.Write("mtf_start_immediately"u8); break;
                case 2: writer.Write("mtf_persist_until_finished"u8); break;
                case 3: writer.Write("mtf_sit_tavern"u8); break;
                case 4: writer.Write("mtf_sit_fight"u8); break;
                case 5: writer.Write("mtf_sit_multiplayer_fight"u8); break;
                case 6: writer.Write("mtf_sit_ambushed"u8); break;
                case 7: writer.Write("mtf_sit_town"u8); break;
                case 8: writer.Write("mtf_sit_town_infiltrate"u8); break;
                case 9: writer.Write("mtf_sit_killed"u8); break;
                case 10: writer.Write("mtf_sit_travel"u8); break;
                case 11: writer.Write("mtf_sit_arena"u8); break;
                case 12: writer.Write("mtf_sit_siege"u8); break;
                case 13: writer.Write("mtf_sit_night"u8); break;
                case 14: writer.Write("mtf_sit_day"u8); break;
                case 15: writer.Write("mtf_sit_encounter_hostile"u8); break;
                case 16: writer.Write("mtf_sit_main_title"u8); break;
                case 17: writer.Write("mtf_sit_victorious"u8); break;
                case 18: writer.Write("mtf_sit_feast"u8); break;
                case 19: writer.Write("mtf_sit_ambient_music"u8); break;
                case 20: writer.Write("mtf_module_track"u8); break;
            }
            flag ^= mask;
        }

        /* preserve unknown bits: fix from YaseenAlali/warband-decomp */
        if (flag != 0)
        {
            if (hasAny) writer.Write((byte)'|');
            writer.WriteFormatted($"0x{flag:X8}");
            hasAny = true;
        }

        if (!hasAny)
            writer.Write((byte)'0');
    }
    
    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("music.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_music.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Music);

        var count = reader.ReadInt32();
        var music = new byte[count][];

        for (var t = 0; t < count; t++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawTrack))
                break;

            var trackFlags = reader.ReadUInt32();
            var continueFlags = reader.ReadUInt32();

            var idSpan = rawTrack.Length >= 4 ? rawTrack[..^4] : rawTrack;
            music[t] = SanitizeTrackId(idSpan);

            writer.Write("  (\""u8);
            writer.Write(music[t]);
            writer.Write("\", \""u8);
            writer.Write(rawTrack);
            writer.Write("\", "u8);
            WriteFlags(writer, trackFlags);
            writer.Write(", "u8);
            WriteFlags(writer, continueFlags ^ trackFlags);
            writer.WriteLine("),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_music.py", music, "track"u8);
        return music;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
