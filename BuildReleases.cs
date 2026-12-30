// dotnet run --file BuildReleases.cs

using System.Diagnostics;

var projectPath = args.Length > 0 ? args[0] : "Decomp.csproj";
var configuration = args.Length > 1 ? args[1] : "Release";
var releasesDir = Path.GetFullPath("Releases");

if (Directory.Exists(releasesDir))
    Directory.Delete(releasesDir, recursive: true);
Directory.CreateDirectory(releasesDir);

// All 64-bit targets: (TargetFramework, RID, Output filename)
(string Tfm, string Rid, string OutputName)[] targets =
[
    // Windows GUI (WPF)
    ("net10.0-windows", "win-x64",          "decomp-win-x64.exe"),
    ("net10.0-windows", "win-arm64",        "decomp-win-arm64.exe"),

    // Windows CLI
    ("net10.0",         "win-x64",          "decomp-cli-win-x64.exe"),
    ("net10.0",         "win-arm64",        "decomp-cli-win-arm64.exe"),

    // Linux CLI (glibc + musl/Alpine)
    ("net10.0",         "linux-x64",        "decomp-cli-linux-x64"),
    ("net10.0",         "linux-arm64",      "decomp-cli-linux-arm64"),
    ("net10.0",         "linux-musl-x64",   "decomp-cli-linux-musl-x64"),
    ("net10.0",         "linux-musl-arm64", "decomp-cli-linux-musl-arm64"),

    // macOS CLI (Intel + Apple Silicon)
    ("net10.0",         "osx-x64",          "decomp-cli-osx-x64"),
    ("net10.0",         "osx-arm64",        "decomp-cli-osx-arm64"),
];

foreach (var (tfm, rid, outputName) in targets)
{
    Console.WriteLine($"=== Building {outputName} ({tfm} / {rid}) ===");

    var publishDir = Path.GetFullPath(Path.Combine("obj", "release-publish", tfm, rid));
    var assemblyName = Path.GetFileNameWithoutExtension(outputName);

    var psi = new ProcessStartInfo("dotnet")
    {
        ArgumentList =
        {
            "publish", projectPath,
            "-c", configuration,
            "-f", tfm,
            "-r", rid,
            "--self-contained", "false",
            "-p:PublishSingleFile=true",
            "-p:DebugType=none",
            "-p:DebugSymbols=false",
            $"-p:AssemblyName={assemblyName}",
            $"-p:PublishDir={publishDir}",
            "-p:IsPackaging=true",
            "--nologo"
        }
    };

    using var proc = Process.Start(psi)!;
    proc.WaitForExit();
    if (proc.ExitCode != 0)
    {
        Console.Error.WriteLine($"Failed to build {outputName} (exit code {proc.ExitCode})");
        return proc.ExitCode;
    }

    var builtFile = Path.Combine(publishDir, outputName);
    var destFile = Path.Combine(releasesDir, outputName);
    File.Copy(builtFile, destFile, overwrite: true);
    Console.WriteLine($"-> Copied to {destFile} ({new FileInfo(destFile).Length / (1024.0 * 1024.0):F2} MB)\n");
}

Console.WriteLine($"All {targets.Length} release binaries are ready in: {releasesDir}");
return 0;
