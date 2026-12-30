using Decomp.Core;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Decomp;

internal static partial class Program
{
#if WINDOWS
    // ReSharper disable once InconsistentNaming
    private const uint ATTACH_PARENT_PROCESS = unchecked((uint)-1);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint dwProcessId);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllocConsole();

    // ReSharper disable once InconsistentNaming
    private const bool PREFER_GUI = true;

    private static int RunWpf()
    {
        var app = new Application();
        app.InitializeComponent();
        return app.Run();
    }
#endif

    [STAThread]
    private static int Main(string[] args)
    {
        // ~ LC_NUMERIC / LC_TIME = "C"
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        // ~ LC_MESSAGES = "C"
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        // ~ ".UTF-8"
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

#if WINDOWS
        if (args.Length == 0)
            return RunWpf();

        var hasConsole = AttachConsole(ATTACH_PARENT_PROCESS);
        if (!hasConsole && args.Length == 1 && (File.Exists(args[0]) || Directory.Exists(args[0])))
            return RunWpf();

        var options = DecompilationOptions.Parse(args);
        options.ConsoleMode ??= PREFER_GUI;

        if (options.ConsoleMode != true) 
            return RunWpf();

        if (!hasConsole)
            AllocConsole();

        return RunCli(options);

#else
        var options = DecompilationOptions.Parse(args);
        if (args.Length == 0)
            options = options with { ShowHelp = true };

        return RunCli(options);
#endif
    }

    private static CancellationTokenSource _cts;

    private static int RunCli(DecompilationOptions options)
    {
        if (options.HasError)
        {
            Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture, 
                Application.GetResource<string>("LocalizationCliJustError"), options.Error));
            return 2;
        }

        if (options.ShowHelp)
        {
            Console.WriteLine(DecompilationOptions.GetHelpText());
            return 0;
        }

        if (options.ListModuleTypes)
        {
            Console.WriteLine(DecompilationOptions.GetModuleTypesText());
            return 0;
        }

        if (!File.Exists(options.InputPath) && !Directory.Exists(options.InputPath))
        {
            Console.Error.WriteLine(Application.GetResource<string>("LocalizationCliErrorNeedInput"));
            Console.WriteLine(DecompilationOptions.GetHelpText());
            return 2;
        }

        if (!Directory.Exists(options.OutputPath))
        {
            Console.Error.WriteLine(Application.GetResource<string>("LocalizationCliErrorNeedOutput"));
            Console.WriteLine(DecompilationOptions.GetHelpText());
            return 2;
        }

        if (options.Mode is null)
        {
            options = options with { Mode = Mode.WarbandScriptEnhancer450 };
            Console.WriteLine(Application.GetResource<string>("LocalizationCliModeFallback"));
        }

        _cts = new CancellationTokenSource();
        Console.CancelKeyPress += CancelHandler;

        var success = false;
        try
        {
            success = Decompiler.Run(new DecompilationContext(options), Console.Write, _ => { }, _cts.Token);

            if (success && options.OpenAfterComplete == true)
            {
                Process.Start(new ProcessStartInfo(options.OutputPath) { UseShellExecute = true });
            }
        }
        catch (OperationCanceledException)
        {
            Console.Write(Application.GetResource<string>("LocalizationDecompilationCanceled") + "\n");
        }
#pragma warning disable CA1031
        catch (Exception ex)
#pragma warning restore CA1031
        {
            Console.Write($"\n{Application.GetResource<string>("LocalizationFatalErrorDecompilationAborted")}\n");
            Console.Write($"{ex.Message}\n{ex.StackTrace}\n");
        }
        finally
        {
            Console.CancelKeyPress -= CancelHandler;
            _cts.Dispose();
            _cts = null;
        }

        return success ? 0 : 1;

        static void CancelHandler(object _, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            try
            {
                _cts?.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
