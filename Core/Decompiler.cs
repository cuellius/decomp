#define RELEASE

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using Decomp.Core.Pipeline;
using Decomp.ThirdParty.Ben.Demystifier;

namespace Decomp.Core;

public static class Decompiler
{
    private static string GetDirectory(this DirectoryNotFoundException exception)
    {
        var message = exception.Message;
        var beginPos = message.IndexOf('"', StringComparison.Ordinal);
        var endPos = message.IndexOf('"', beginPos + 1);
        return Path.GetDirectoryName(message.Substring(beginPos + 1, endPos - beginPos - 1));
    }

    public static bool Run(DecompilationContext ctx, Action<string> log, Action<string> setStatus, CancellationToken ct)
    {
        setStatus(string.Empty);

        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

        var startTimestamp = Stopwatch.GetTimestamp();
        log(Application.GetResource<string>("LocalizationInitialization") + " ");
        
        if (!File.Exists(ctx.Options.InputPath) && !Directory.Exists(ctx.Options.InputPath))
        {
            log("\n" + Application.GetResource<string>("LocalizationPleasePath"));
            return false;
        }

        if (!Directory.Exists(ctx.OutputDirectory))
        {
            try
            {
                Directory.CreateDirectory(ctx.OutputDirectory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                log("\n" + Application.GetResource<string>("LocalizationPleaseOutput"));
                return false;
            }
        }

        try
        {
            setStatus(Application.GetResource<string>("LocalizationDecompilation") + "...");

            if (ctx.Options.DecompileShaders == true && !OperatingSystem.IsWindows())
            {
                log("\n" + Application.GetResource<string>("LocalizationShadersUnsupportedPlatform") + "\n");
                ctx.Options.DecompileShaders = false;
            }

            if (!ctx.Options.SingleFile)
            {
                ctx.InitializeOperators();

                var initMs = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
                log(string.Format(CultureInfo.InvariantCulture,
                    Application.GetResource<string>("LocalizationTime") + "\n", initMs));

                var units = ModuleUnits.CreateAll(ctx);
                UnitExecutor.RunAllAsync(ctx, units, log, setStatus, ct).GetAwaiter().GetResult();
            }
            else
            {
                var singleFile = Path.GetFileName(ctx.Options.InputFileName);

                ctx.InitializeOperators();

                var initMs = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
                log(string.Format(CultureInfo.InvariantCulture,
                    Application.GetResource<string>("LocalizationTime") + "\n", initMs));

                var units = ModuleUnits.CreateAll(ctx);
                UnitExecutor.RunSingleAsync(ctx, units, GetUnitName(singleFile), log, setStatus, ct).GetAwaiter()
                    .GetResult();
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (FileNotFoundException ex)
        {
            log("\n" + string.Format(CultureInfo.InvariantCulture,
                Application.GetResource<string>("LocalizationFileNotFound"), ex.FileName));
            return false;
        }
        catch (DirectoryNotFoundException ex)
        {
            log("\n" + string.Format(CultureInfo.InvariantCulture,
                Application.GetResource<string>("LocalizationDirectoryNotFound"), ex.GetDirectory()));
            return false;
        }
#pragma warning disable CA1031
        catch (Exception ex)
#pragma warning restore CA1031
        {
            log($"\n{ex.GetType()}: {ex.Message}\n\n{ex.Demystify().StackTrace}\n\n");
            return false;
        }
        finally
        {
            var totalTime = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
            log(string.Format(CultureInfo.InvariantCulture,
                Application.GetResource<string>("LocalizationFileTime") + "\n", "Total time:", totalTime));
            setStatus(string.Empty);
        }
        
        return true;
    }

    private static string GetUnitName(string fileName) =>
        fileName.EndsWith(".fx", StringComparison.OrdinalIgnoreCase) ||
        fileName.EndsWith(".fxo", StringComparison.OrdinalIgnoreCase)
            ? "shaders" : fileName;
}