using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Skills
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("skills.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        var count = reader.ReadInt32();

        var skills = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            skills[i] = idSpan.ToArray();
            reader.SkipLine(); // Skip the remainder of the skill line
        }

        return skills;
    }

    public static void DecompileFlags(Utf8FileWriter writer, uint flag)
    {
        var baseSkill = flag & 0xF;
        switch (baseSkill)
        {
            case 0:
                writer.Write("sf_base_att_str"u8);
                break;
            case 1:
                writer.Write("sf_base_att_agi"u8);
                break;
            case 2:
                writer.Write("sf_base_att_int"u8);
                break;
            case 3:
                writer.Write("sf_base_att_cha"u8);
                break;
        }

        if ((flag & 0x10) != 0)
            writer.Write("|sf_effects_party"u8);
        if ((flag & 0x100) != 0)
            writer.Write("|sf_inactive"u8);
    }
    
    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("skills.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_skills.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Skills);

        var count = reader.ReadInt32();
        var skills = new byte[count][];

        for (var s = 0; s < count; s++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId) ||
                !reader.ReadLexem(out ReadOnlySpan<byte> rawName))
                break;

            var flags = reader.ReadUInt32();
            var maxLevel = reader.ReadInt32();

            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawDesc))
                break;

            var idSpan = rawId.Length > 4 ? rawId[4..] : rawId;
            skills[s] = idSpan.ToArray();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", \""u8);
            writer.WriteReplacedEscaped(rawName, (byte)'_', (byte)' ');
            writer.Write("\", "u8);
            DecompileFlags(writer, flags);
            writer.Write(", "u8);
            writer.Write(maxLevel);
            writer.Write(", \""u8);
            writer.WriteReplacedEscaped(rawDesc, (byte)'_', (byte)' ');
            writer.WriteLine("\"),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_skills.py", skills, "skl"u8);
        return skills;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
