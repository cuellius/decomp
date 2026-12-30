using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Versioning;

namespace Decomp.Core;

public sealed record DecompilationOptions
{
    /* what user entered */
    public required string InputPath
    {
        get;
        init => field = NormalizePath(value);
    }

    /* what user entered */
    public required string OutputPath
    {
        get;
        init => field = NormalizePath(value);
    }

    public string InputDirectory => string.IsNullOrEmpty(InputPath) ? string.Empty
        : Directory.Exists(InputPath) ? InputPath : (File.Exists(InputPath) ? Path.GetDirectoryName(InputPath) : null) ?? string.Empty;

    public string InputFileName => string.IsNullOrEmpty(InputPath) || Directory.Exists(InputPath) ? null
        : File.Exists(InputPath) ? Path.GetFileName(InputPath) : null;

    public bool SingleFile => !string.IsNullOrEmpty(InputPath) && File.Exists(InputPath);

    private static string NormalizePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        try
        {
            return Path.GetFullPath(value, Environment.CurrentDirectory);
        }
        catch (ArgumentException)
        {
            return value;
        }
    }

    public Mode? Mode { get; init; }
    public bool? NeedId { get; init; }
    public bool? DecompileShaders { get; set; }
    public bool? OpenAfterComplete { get; init; }

    public bool ShowHelp { get; init; }
    public bool ListModuleTypes { get; init; }

    public string Error { get; init; }
    public bool HasError => !string.IsNullOrEmpty(Error);

    private DecompilationOptions AddShowHelpOption(bool value) => this with { ShowHelp = value };
    private DecompilationOptions AddListModuleTypesOption(bool value) => this with { ListModuleTypes = value };
    private DecompilationOptions AddConsoleModeOption(bool? value) => this with { ConsoleMode = value };

    public bool? ConsoleMode { get; set; }

    public static DecompilationOptions CreateEmpty() => new()
    {
        InputPath = null,
        OutputPath = null,
        Error = null
    };

    private static DecompilationOptions CreateFromError(string error) => new()
    {
        InputPath = null,
        OutputPath = null,
        Error = error
    };

    public static DecompilationOptions Parse(IReadOnlyList<string> args)
    {
        string rawInput = null, rawOutput = null, rawMode = null;
        bool? needId = null, shaders = null, consoleMode = null;
        bool help = false, listTypes = false;
        var positional = new List<string>(3);

        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];

            if (arg.StartsWith('-') || (arg.StartsWith('/') && !File.Exists(arg) && !Directory.Exists(arg)))
            {
                string key = arg.TrimStart('-', '/'), inlineVal = null;
                var eqIdx = key.IndexOfAny(['=', ':']);
                if (eqIdx >= 0)
                {
                    inlineVal = key[(eqIdx + 1)..];
                    key = key[..eqIdx];
                }

#pragma warning disable CA1308
                switch (key.ToLowerInvariant())
#pragma warning restore CA1308
                {
                    case "h" or "help" or "?":
                        help = true;
                        break;
                    case "l" or "list-module-types" or "list":
                        listTypes = true;
                        break;
                    // ReSharper disable once StringLiteralTypo
                    case "n" or "no-id" or "noid":
                        needId = false;
                        break;
                    case "s" or "shaders":
                        shaders = true;
                        break;
                    // ReSharper disable once StringLiteralTypo
                    case "m" or "module-type" or "moduletype" or "mode":
                        if (!TryGetOptionValue(args, ref i, inlineVal, out rawMode))
                            return CreateFromError(string.Format(CultureInfo.InvariantCulture, 
                                Application.GetResource<string>("LocalizationCliMissingValue"), arg));
                        break;
                    case "i" or "in" or "input":
                        if (!TryGetOptionValue(args, ref i, inlineVal, out rawInput))
                            return CreateFromError(string.Format(CultureInfo.InvariantCulture,
                                Application.GetResource<string>("LocalizationCliMissingValue"), arg));
                        break;
                    case "o" or "out" or "output":
                        if (!TryGetOptionValue(args, ref i, inlineVal, out rawOutput))
                            return CreateFromError(string.Format(CultureInfo.InvariantCulture,
                                Application.GetResource<string>("LocalizationCliMissingValue"), arg));
                        break;
                    // ReSharper disable once StringLiteralTypo
                    case "c" or "console" or "no-gui" or "nogui" or "cli":
                        consoleMode = true;
                        break;
                    default:
                        return CreateFromError(string.Format(CultureInfo.InvariantCulture,
                            Application.GetResource<string>("LocalizationCliUnknownOption"), arg));
                }
            }
            else
            {
                positional.Add(arg);
            }
        }

        if (positional.Count > 0 && rawInput is null)
            rawInput = positional[0];
        if (positional.Count > 1 && rawOutput is null)
            rawOutput = positional[1];
        if (positional.Count > 2 && rawMode is null)
            rawMode = positional[2];

        if (positional.Count > 3)
            return CreateFromError(string.Format(CultureInfo.InvariantCulture, 
                    Application.GetResource<string>("LocalizationCliTooManyArguments"), positional[3]))
                .AddListModuleTypesOption(listTypes).AddShowHelpOption(help).AddConsoleModeOption(consoleMode);

        if (string.IsNullOrWhiteSpace(rawInput))
            return CreateEmpty().AddListModuleTypesOption(listTypes).AddShowHelpOption(help).AddConsoleModeOption(consoleMode); // 0 arguments (for GUI just open the window, for CLI show help)

        string inputDir;
        if (Directory.Exists(rawInput) || File.Exists(rawInput))
            inputDir = rawInput;
        else
            return CreateFromError(string.Format(CultureInfo.InvariantCulture,
                    Application.GetResource<string>("LocalizationCliInputPathDoesNotExist"), rawInput))
                .AddListModuleTypesOption(listTypes).AddShowHelpOption(help).AddConsoleModeOption(consoleMode);
        
        // If `output` is not specified, place it next to `input` (compatible with old code and one of forks).
        var outputDir = string.IsNullOrWhiteSpace(rawOutput) ? inputDir : rawOutput;

        Mode? parsedMode = null;
        if (!string.IsNullOrWhiteSpace(rawMode))
        {
            if (!TryParseMode(rawMode, out var m))
                return CreateFromError(string.Format(CultureInfo.InvariantCulture,
                        Application.GetResource<string>("LocalizationCliInvalidMode"), rawMode))
                    .AddListModuleTypesOption(listTypes).AddShowHelpOption(help).AddConsoleModeOption(consoleMode);
            parsedMode = m;
        }

        return new DecompilationOptions
        {
            InputPath = inputDir,
            OutputPath = outputDir,
            Mode = parsedMode,
            NeedId = needId,
            DecompileShaders = shaders,
            ListModuleTypes = listTypes,
            ShowHelp = help,
            ConsoleMode = consoleMode
        };
    }

    private static bool TryGetOptionValue(IReadOnlyList<string> args, ref int index, string inlineVal, out string value)
    {
        if (inlineVal is not null)
        {
            value = inlineVal;
            return true;
        }
        if (index + 1 < args.Count)
        {
            value = args[++index];
            return true;
        }
        value = null;
        return false;
    }

    private static bool TryParseMode(string raw, out Mode mode)
    {
#pragma warning disable CA1308
        var normalized = raw.Trim().Replace("_", "", StringComparison.Ordinal)
            .Replace("-", "", StringComparison.Ordinal).ToLowerInvariant();
#pragma warning restore CA1308

        // Support for both numeric codes (0, 1, 2, 3) and names from all forks
        switch (normalized)
        {
            // ReSharper disable StringLiteralTypo
            case "0" or "vanillaclassic" or "classic" or "1011" or "1.011" or "1.010":
                mode = Core.Mode.Vanilla;
                return true;
            case "1" or "vanillawarband" or "warband" or "wse320" or "1153" or "1.153" or "vanillawfs" or "wfas" or "withfireandsword":
                mode = Core.Mode.WarbandScriptEnhancer320;
                return true;
            case "2" or "warband1171" or "warband117x" or "wse450" or "wse" or "1171" or "1174" or "wse2":
                mode = Core.Mode.WarbandScriptEnhancer450;
                return true;
            case "3" or "caribbean":
                mode = Core.Mode.Caribbean;
                return true;
            default:
                return Enum.TryParse(raw, ignoreCase: true, out mode) && Enum.IsDefined(mode);
            // ReSharper restore StringLiteralTypo
        }
    }

    [SupportedOSPlatform("windows")]
    public static DecompilationOptions LoadFromRegistry()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("DecompilationOptions.LoadFromRegistry is windows only");

        using var key = Registry.CurrentUser.CreateSubKey(@"Software\WMD");
        return LoadFromRegistry(key);
    }

    [SupportedOSPlatform("windows")]
    public static DecompilationOptions LoadFromRegistry(RegistryKey key)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("DecompilationOptions.LoadFromRegistry is windows only");

        var source = key?.GetValue("LastSource") as string ?? string.Empty;
        var output = key?.GetValue("LastOutput") as string ?? string.Empty;

        return new DecompilationOptions
        {
            InputPath = source,
            OutputPath = output,
            Mode = (Mode)((int?)key?.GetValue("Mode") ?? 2),
            NeedId = ((int?)key?.GetValue("MakeID") ?? 0) != 0,
            DecompileShaders = ((int?)key?.GetValue("DecompileShaders") ?? 0) != 0,
            OpenAfterComplete = ((int?)key?.GetValue("OpenAfterComplete") ?? 1) != 0,
            ListModuleTypes = false,
            ShowHelp = false
        };
    }

    [SupportedOSPlatform("windows")]
    public void SaveToRegistry()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("DecompilationOptions.LoadFromRegistry is windows only");

        using var key = Registry.CurrentUser.CreateSubKey(@"Software\WMD");
        if (key is not null)
            SaveToRegistry(key);
    }

    [SupportedOSPlatform("windows")]
    public void SaveToRegistry(RegistryKey key)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("DecompilationOptions.LoadFromRegistry is windows only");

        ArgumentNullException.ThrowIfNull(key);

        var source = InputPath?.Trim() ?? "";
        var output = OutputPath?.Trim() ?? "";

        key.SetValue("LastSource", string.IsNullOrEmpty(source) || File.Exists(source) ? source : source + "\\");
        key.SetValue("LastOutput", string.IsNullOrEmpty(output) ? string.Empty : output + "\\");
        key.SetValue("OpenAfterComplete", OpenAfterComplete == true ? 1 : 0, RegistryValueKind.DWord);
        if (Mode is not null)
            key.SetValue("Mode", (int)Mode, RegistryValueKind.DWord);
        key.SetValue("DecompileShaders", DecompileShaders == true ? 1 : 0, RegistryValueKind.DWord);
        key.SetValue("MakeID", NeedId == true ? 1 : 0, RegistryValueKind.DWord);
    }

    public static string GetHelpText() => Application.GetResource<string>("LocalizationCliHelp");
    public static string GetModuleTypesText() => Application.GetResource<string>("LocalizationCliModes");
}