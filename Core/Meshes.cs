using System;
using System.Collections.Generic;
using System.IO;
using Decomp.Core.IO;

namespace Decomp.Core;

public static class Meshes
{
    public static IReadOnlyList<byte[]> Initialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("meshes.txt");
        if (!File.Exists(inputPath))
            return [];

        using var reader = new TokenizingFileReader(inputPath);
        var count = reader.ReadInt32();

        var meshes = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 5 ? rawId[5..] : rawId; // cut "mesh_"
            meshes[i] = idSpan.ToArray();
            reader.SkipLine();
        }

        return meshes;
    }

    public static IReadOnlyList<byte[]> DecompileAndInitialize(DecompilationContext ctx)
    {
        var inputPath = ctx.ResolveFullFilePath("meshes.txt");
        var outputPath = Path.Combine(ctx.OutputDirectory, "module_meshes.py");

        using var reader = new TokenizingFileReader(inputPath);
        using var writer = new Utf8FileWriter(outputPath);

        writer.WriteLine(Header.Standard);
        writer.WriteLine(Header.Meshes);

        var count = reader.ReadInt32();
        var meshes = new byte[count][];

        for (var m = 0; m < count; m++)
        {
            if (!reader.ReadLexem(out ReadOnlySpan<byte> rawId))
                break;

            var idSpan = rawId.Length > 5 ? rawId[5..] : rawId;
            meshes[m] = idSpan.ToArray();

            writer.Write("  (\""u8);
            writer.Write(idSpan);
            writer.Write("\", "u8);

            var flag = reader.ReadInt32();
            if (flag == 1)
                writer.Write("render_order_plus_1,"u8);
            else
            {
                writer.Write(flag);
                writer.Write((byte)',');
            }

            reader.ReadLexem(out ReadOnlySpan<byte> resourceName);
            writer.Write(" \""u8);
            writer.Write(resourceName);
            writer.Write((byte)'"');

            for (var i = 0; i < 9; i++)
            {
                writer.Write(", "u8);
                writer.Write(reader.ReadDouble());
            }

            writer.WriteLine("),"u8);
        }

        writer.Write((byte)']');

        ctx.GenerateId("ID_meshes.py", meshes, "mesh"u8);
        return meshes;
    }

    public static void Decompile(DecompilationContext ctx) => DecompileAndInitialize(ctx);
}
