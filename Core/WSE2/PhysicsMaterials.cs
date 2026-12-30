using Decomp.Core.IO;
using System.IO;
using System.Text;

namespace Decomp.Core.WSE2
{
    public static class PhysicsMaterials
    {
        public static void Decompile(DecompilationContext ctx)
        {
            using var reader = new BinaryReader(File.OpenRead(ctx.ResolveFullFilePath("core_physics_materials.brf")),
                Encoding.ASCII);
            using var writer = new Utf8FileWriter(Path.Combine(ctx.OutputDirectory, "resource_physics_materials.py"));
            writer.WriteLine(Header.Standard);
            writer.WriteLine(Header.PhysicsMaterials);

            // 6 + 4 = 10 for "rfver "
            // 4 for 1 (__int32)
            // 16 + 4 = 20 for "physics_material"
            reader.SkipBytes(34);
            var materials = reader.ReadInt32();

            for (var m = 0; m < materials; m++)
            {
                reader.ReadAsciiString(out var name);
                var intValue = reader.ReadInt32();
                var floatValue = reader.ReadSingle();
                writer.Write("  (\"");
                writer.Write(name);
                writer.Write("\", ");
                writer.Write(intValue);
                writer.Write(", ");
                writer.Write(floatValue);
                writer.WriteLine("),");
                //writer.WriteFormatted("  (\"{0}\", {1}, {2}),", name, intValue);
            }

            writer.Write("]");
            writer.Close();
            reader.Close();
        }
    }
}
