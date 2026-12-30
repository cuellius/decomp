using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using Decomp.Core.Operators;

namespace Decomp.Core;

public sealed class DecompilationContext(DecompilationOptions options)
{
    public DecompilationOptions Options { get; } = options;

    public string ModuleDirectory => Options.InputDirectory;
    public string OutputDirectory => Options.OutputPath;

    // ReSharper disable once StringLiteralTypo
    private readonly string[] _dataFiles = ["flora_kinds.txt", "ground_specs.txt", "skyboxes.txt", "item_modifiers.txt"];
    private readonly string[] _resourceFiles = ["core_shaders.brf", "core_physics_materials.brf"];

    public string ResolveFullFilePath(string fileName)
    {
        if (_dataFiles.Contains(fileName, StringComparer.OrdinalIgnoreCase))
            return ResolveFullFilePathForDataFile(fileName);

        if (_resourceFiles.Contains(fileName, StringComparer.OrdinalIgnoreCase))
            return ResolveFullFilePathForResourceFile(fileName);

        return File.Exists(Path.Combine(ModuleDirectory, fileName))
            ? Path.Combine(ModuleDirectory, fileName)
            : null;
    }

    private string ResolveFullFilePathForResourceFile(string fileName) =>
        ResolveFullFilePathForSpecificFolder(fileName, "Resource")
        ?? ResolveFullFilePathForSpecificFolder(fileName, "Resources"); /* I do not remember this folder name */

    private string ResolveFullFilePathForDataFile(string fileName) => 
        ResolveFullFilePathForSpecificFolder(fileName, "Data");

    private string ResolveFullFilePathForSpecificFolder(string fileName, [NotNull] string folder) =>
        File.Exists(Path.Combine(ModuleDirectory, folder, fileName))
            ?
            Path.Combine(ModuleDirectory, folder, fileName)
            : File.Exists(Path.Combine(ModuleDirectory, fileName))
                ? Path.Combine(ModuleDirectory, fileName)
                : null;

    public string GetShadersFullFileName() =>
        File.Exists(Path.Combine(ModuleDirectory, "mb_2a.fxo"))
            ? Path.Combine(ModuleDirectory, "mb_2a.fxo")
            : File.Exists(Path.Combine(ModuleDirectory, "mb_2b.fxo"))
                ? Path.Combine(ModuleDirectory, "mb_2b.fxo")
                : File.Exists(Path.Combine(ModuleDirectory, "mb.fx"))
                    ? Path.Combine(ModuleDirectory, "mb.fx")
                    : null;

    public bool ShadersFileExists() => GetShadersFullFileName() != null;

    public bool IsVanillaMode => Options.Mode == Mode.Vanilla;

    public IReadOnlyList<byte[]> Procedures { get; set; }
    public IReadOnlyList<byte[]> QuickStrings { get; set; }
    public IReadOnlyList<byte[]> Strings { get; set; }
    public IReadOnlyList<byte[]> Items { get; set; }
    public IReadOnlyList<byte[]> Troops { get; set; }
    public IReadOnlyList<byte[]> Factions { get; set; }
    public IReadOnlyList<byte[]> Quests { get; set; }
    public IReadOnlyList<byte[]> PTemps { get; set; }
    public IReadOnlyList<byte[]> Parties { get; set; }
    public IReadOnlyList<byte[]> Menus { get; set; }
    public IReadOnlyList<byte[]> Sounds { get; set; }
    public IReadOnlyList<byte[]> Skills { get; set; }
    public IReadOnlyList<byte[]> Meshes { get; set; }
    public IReadOnlyList<byte[]> Variables { get; set; }
    public IReadOnlyList<byte[]> DialogStates { get; set; }
    public IReadOnlyList<byte[]> Scenes { get; set; }
    public IReadOnlyList<byte[]> MissionTemplates { get; set; }
    public IReadOnlyList<byte[]> ParticleSystems { get; set; }
    public IReadOnlyList<byte[]> SceneProps { get; set; }
    public IReadOnlyList<byte[]> MapIcons { get; set; }
    public IReadOnlyList<byte[]> Presentations { get; set; }
    public IReadOnlyList<byte[]> Tableaus { get; set; }
    public IReadOnlyList<byte[]> Animations { get; set; }
    public IReadOnlyList<byte[]> Music { get; set; }
    public IReadOnlyList<byte[]> Skins { get; set; }
    public IReadOnlyList<byte[]> InfoPages { get; set; }
    public IReadOnlyList<byte[]> ItemModifiers { get; set; }

    public IReadOnlyDictionary<int, Operator> Operators { get; set; }

    public Operator FindOperator(int operatorCode) =>
        Operators.TryGetValue(operatorCode, out var op) ? op
            : new Operator(operatorCode.ToString(CultureInfo.InvariantCulture), operatorCode);

    public void InitializeOperators()
    {
        var mode = Options.Mode ?? throw new ArgumentNullException(nameof(Options.Mode));
        var operators = mode.GetOperators();
        var opCodes = new Dictionary<int, Operator>(8192);
        foreach (var op in operators) opCodes[op.Code] = op;
        Operators = opCodes;
    }
}