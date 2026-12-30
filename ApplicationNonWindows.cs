#if !WINDOWS

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml.Linq;

namespace Decomp;

public static class Application
{
    public static IReadOnlyList<string> CommandLineArgs { get; private set; }

    public static string StartupPath => AppContext.BaseDirectory;

    private static readonly Lazy<Dictionary<string, string>> FallbackStrings = new(LoadEmbeddedStrings("English.xaml"));

    public static T GetResource<T>(string key, T description = default)
    {
        if (typeof(T) == typeof(string) && FallbackStrings.Value.TryGetValue(key, out var fallback))
            return (T)(object)fallback;

        return description;
    }

    private static Dictionary<string, string> LoadEmbeddedStrings(string fileName)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(fileName);
        if (stream is null)
            return dict;

        XNamespace xNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        XNamespace sysNs = "clr-namespace:System;assembly=mscorlib";

        var doc = XDocument.Load(stream, LoadOptions.PreserveWhitespace);
        if (doc.Root is null)
            return dict;

        foreach (var element in doc.Root.Elements(sysNs + "String"))
        {
            var key = element.Attribute(xNs + "Key")?.Value;
            if (!string.IsNullOrEmpty(key))
                dict[key] = element.Value;
        }

        return dict;
    }
}

#endif
