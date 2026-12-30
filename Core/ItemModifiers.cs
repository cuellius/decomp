using Decomp.Core.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace Decomp.Core;

public static class ItemModifiers
{
    private static ReadOnlySpan<byte> GetDefaultItemModifier(int index) => index switch
    {
        0 => "imod_plain"u8,
        1 => "imod_cracked"u8,
        2 => "imod_rusty"u8,
        3 => "imod_bent"u8,
        4 => "imod_chipped"u8,
        5 => "imod_battered"u8,
        6 => "imod_poor"u8,
        7 => "imod_crude"u8,
        8 => "imod_old"u8,
        9 => "imod_cheap"u8,
        10 => "imod_fine"u8,
        11 => "imod_well_made"u8,
        12 => "imod_sharp"u8,
        13 => "imod_balanced"u8,
        14 => "imod_tempered"u8,
        15 => "imod_deadly"u8,
        16 => "imod_exquisite"u8,
        17 => "imod_masterwork"u8,
        18 => "imod_heavy"u8,
        19 => "imod_strong"u8,
        20 => "imod_powerful"u8,
        21 => "imod_tattered"u8,
        22 => "imod_ragged"u8,
        23 => "imod_rough"u8,
        24 => "imod_sturdy"u8,
        25 => "imod_thick"u8,
        26 => "imod_hardened"u8,
        27 => "imod_reinforced"u8,
        28 => "imod_superb"u8,
        29 => "imod_lordly"u8,
        30 => "imod_lame"u8,
        31 => "imod_swaybacked"u8,
        32 => "imod_stubborn"u8,
        33 => "imod_timid"u8,
        34 => "imod_meek"u8,
        35 => "imod_spirited"u8,
        36 => "imod_champion"u8,
        37 => "imod_fresh"u8,
        38 => "imod_day_old"u8,
        39 => "imod_two_day_old"u8,
        40 => "imod_smelling"u8,
        41 => "imod_rotten"u8,
        42 => "imod_large_bag"u8,
        _ => default
    };

    private static byte[][] CreateDefaultItemModifiers()
    {
        var result = new byte[43][];
        for (var i = 0; i < result.Length; i++)
            result[i] = GetDefaultItemModifier(i).ToArray();
        return result;
    }

    private static readonly byte[][] DefaultItemModifiers = CreateDefaultItemModifiers();

    public static IReadOnlyList<byte[]> ReadItemModifiers(DecompilationContext ctx)
    {
        var path = ctx.ResolveFullFilePath("item_modifiers.txt");
        if (!File.Exists(path))
            return DefaultItemModifiers;

        using var reader = new TokenizingFileReader(path);
        var imods = new List<byte[]>(48);

        while (reader.ReadLexem(out byte[] id))
        {
            imods.Add(id);
            reader.SkipLine();
        }

        return imods;
    }
}
