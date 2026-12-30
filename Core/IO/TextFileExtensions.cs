using System.IO;

namespace Decomp.Core.IO;

public static class TextFile
{
    public static string GetFirstString(string fileName)
    {
        if (!File.Exists(fileName))
            return string.Empty;

        using var reader = new StreamReader(fileName);
        return reader.ReadLine() ?? string.Empty;
    }
}