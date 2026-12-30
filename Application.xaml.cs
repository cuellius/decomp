using Decomp.Windows;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using System.Xml.Linq;

namespace Decomp;

public partial class Application
{
    private void ApplicationStartup(object sender, StartupEventArgs e)
    {
        CommandLineArgs = e.Args;

        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\WMD");
        Language = key?.GetValue("Language") is string language and ("Russian" or "English") ? language : DefaultLanguage;

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ShowErrorWindow(e.Exception);
        e.Handled = true;
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        //TODO: cannot continue
        if (e.ExceptionObject is Exception ex)
            ShowErrorWindow(ex);
    }

    private static void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
    {
        ShowErrorWindow(e.Exception);
        e.SetObserved();
    }

    private static void ShowErrorWindow(Exception ex)
    {
        var dispatcher = Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted)
            return;

        if (dispatcher.CheckAccess())
            new ErrorWindow(ex).Show();
        else
            dispatcher.InvokeAsync(() => new ErrorWindow(ex).Show());
    }

    public static IReadOnlyList<string> CommandLineArgs { get; private set; }

    public static string StartupPath => AppContext.BaseDirectory;

    // ReSharper disable InconsistentNaming
    //private const uint MUI_LANGUAGE_ID = 0x00000004;
    private const uint MUI_LANGUAGE_NAME = 0x8;

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial bool SetThreadPreferredUILanguages(uint dwFlags, string pwszLanguagesBuffer, 
        out uint pulNumLanguages);

    [LibraryImport("Kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial bool SetProcessPreferredUILanguages(uint dwFlags, string pwszLanguagesBuffer,
        out uint pulNumLanguages);
    // ReSharper restore InconsistentNaming

    private static void LocalizeUserInterface(ushort langId)
    {
        Thread.CurrentThread.CurrentUICulture.ClearCachedData();
        var uiCulture = CultureInfo.GetCultureInfo(langId);
        Thread.CurrentThread.CurrentUICulture = uiCulture;
        CultureInfo.DefaultThreadCurrentUICulture = uiCulture;

        var langName = uiCulture.Name;
        var languageBuffer = string.Equals(langName, DefaultLanguageCode, StringComparison.OrdinalIgnoreCase)
            ? $"{DefaultLanguageCode}\0\0"
            : $"{langName}\0{DefaultLanguageCode}\0\0";

        _ = SetProcessPreferredUILanguages(MUI_LANGUAGE_NAME, languageBuffer, out _);
        _ = SetThreadPreferredUILanguages(MUI_LANGUAGE_NAME, languageBuffer, out _);
    }

    private const string DefaultLanguage = "English";
    private const string DefaultLanguageCode = "English";

    public static string Language
    {
        get;
        set
        {
            field = string.IsNullOrWhiteSpace(value) ? DefaultLanguage : value;

            switch (value)
            {
                case "English":
                    LocalizeUserInterface(0x0409);
                    break;
                case "Russian":
                    LocalizeUserInterface(0x0419);
                    break;
                default:
                    throw new ArgumentException("This language is not supported", nameof(value));
            }

            var newDict = new ResourceDictionary { Source = new Uri($"Languages/{field}.xaml", UriKind.Relative) };

            var oldDict = Current.Resources.MergedDictionaries.FirstOrDefault(d => d.Source != null &&
                d.Source.OriginalString.StartsWith("Languages/", StringComparison.OrdinalIgnoreCase));

            if (oldDict != null)
            {
                var i = Current.Resources.MergedDictionaries.IndexOf(oldDict);
                Current.Resources.MergedDictionaries.Remove(oldDict);
                Current.Resources.MergedDictionaries.Insert(i, newDict);
            }
            else
            {
                Current.Resources.MergedDictionaries.Add(newDict);
            }
        }
    } = "";

    private static readonly Lazy<Dictionary<string, string>> FallbackStrings = new(LoadEmbeddedStrings("English.xaml"));

    public static T GetResource<T>(string key, T description = default)
    {
        if (Current?.TryFindResource(key) is T resource)
            return resource;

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