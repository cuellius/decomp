using Decomp.Core;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Decomp.Windows.Controls;

namespace Decomp.Windows;

public partial class MainWindow : IDisposable
{
    public MainWindow()
    {
        InitializeComponent();

        using var key = Registry.CurrentUser.OpenSubKey(@"Software\WMD");
        if (key?.GetValue("ShowLanguageButton") is 1)
            LanguageButton.Visibility = Visibility.Visible;

        CurrentLanguageLabel.Content = Application.Language == "English" ? "Eng" : "Рус";

        Loaded += (_, _) => InitUserInterface();
        Closing += (_, _) => SaveUserInterface();

        Closing += (_, _) =>
        {
            SaveUserInterface();
            _aboutWindow?.Close();
            _helpWindow?.Close();
            _decompileCts?.Cancel();
            ErrorWindow.CloseAllErrorWindows();
        };

        SourcePathTextBox.ItemsProvider = AutoCompleteTextBox.FileSystemEntriesItemsProvider;
        OutputPathTextBox.ItemsProvider = AutoCompleteTextBox.DirectoriesItemsProvider;

        if (key?.GetValue("MainWindowUseFluentUI") is 1)
            UseFluentTheme();
    }

    private static void ApplyStyle(FrameworkElement element, Style style)
    {
        if (style != null)
            element.Style = style;
    }

    private static void ApplyStyleFromApplication(FrameworkElement element, string styleKey) =>
        ApplyStyle(element, Application.GetResource<Style>(styleKey));

    private void ApplyStyleFromWindow(FrameworkElement element, string styleKey) =>
        ApplyStyle(element, (Style)Resources[styleKey]);

    private void UseFluentTheme()
    {
        ApplyStyleFromWindow(SourcePathTextBox, "Win11AutoCompleteTextBoxStyle");
        ApplyStyleFromWindow(OutputPathTextBox, "Win11AutoCompleteTextBoxStyle");

        ApplyStyleFromApplication(BrowseSourseButton, "Win11ShortButtonStyle");
        ApplyStyleFromApplication(BrowseOutputButton, "Win11ShortButtonStyle");

        ApplyStyleFromApplication(AboutButton, "Win11SecondaryButtonStyle");
        ApplyStyleFromApplication(CloseButton, "Win11SecondaryButtonStyle");
        ApplyStyleFromApplication(DecompileButton, "Win11AccentButtonStyle");

        ApplyStyleFromApplication(LogTextBox, "Win11LongTextBoxStyle");

        ApplyStyleFromApplication(ModeComboBox, "Win11ComboBoxStyle");

        ApplyStyleFromApplication(GenerateIdFilesCheckBox, "Win11CheckBoxStyle");
        ApplyStyleFromApplication(OpenAfterCompleteCheckBox, "Win11CheckBoxStyle");
        ApplyStyleFromApplication(DecompileShadersCheckBox, "Win11CheckBoxStyle");
    }

    public void Print(string message)
    {
        if (string.IsNullOrEmpty(message)) return;

        if (LogTextBox.Dispatcher.CheckAccess())
        {
            LogTextBox.AppendText(message);
            LogTextBox.ScrollToEnd();
        }
        else
        {
            LogTextBox.Dispatcher.InvokeAsync(() =>
            {
                LogTextBox.AppendText(message);
                LogTextBox.ScrollToEnd();
            });
        }
    }

    public void Print(string message, params object[] objects) =>
        Print(objects is { Length: > 0 } ? string.Format(CultureInfo.InvariantCulture, message, objects) : message);

    private CancellationTokenSource _decompileCts;

    private void SetStatus(string status) =>
        StatusTextBlock.Dispatcher.InvokeAsync(() => StatusTextBlock.Text = status);
        
    // ReSharper disable once AsyncVoidEventHandlerMethod
    private async void DecompileButtonClick(object sender, RoutedEventArgs e)
    {
        // If decompilation is already underway, cancel it.
        if (_decompileCts is { } cts)
        {
            DecompileButton.IsEnabled = false;
            try
            {
                DecompileButton.IsEnabled = false; // We block for a couple of ms, until the threads come to a stop.
                await cts.CancelAsync();
                StatusTextBlock.Text = string.Empty;
            }
            catch (ObjectDisposedException)
            {
                // The task has already finished and released the CTS in that very same millisecond -- this is an expected scenario.
            }
            return;
        }

        try
        {
            LogTextBox.Clear();

            if (string.IsNullOrWhiteSpace(SourcePathTextBox.Text))
                SourcePathTextBox.Text = Application.StartupPath;
            if (string.IsNullOrWhiteSpace(OutputPathTextBox.Text))
                OutputPathTextBox.Text = Application.StartupPath;

            var options = new DecompilationOptions
            {
                InputPath = SourcePathTextBox.Text.Trim(),
                OutputPath = OutputPathTextBox.Text.Trim(),
                Mode = (Mode?)ModeComboBox.SelectedIndex,
                NeedId = GenerateIdFilesCheckBox.IsChecked == true,
                DecompileShaders = DecompileShadersCheckBox.IsChecked == true,
                OpenAfterComplete = OpenAfterCompleteCheckBox.IsChecked == true
            };

            _decompileCts = new CancellationTokenSource();
            DecompileButton.Content = Application.GetResource<string>("LocalizationStop");
            StatusTextBlock.Text = Application.GetResource<string>("LocalizationDecompilation");

            var success = await Task.Run(() => Decompiler.Run(new DecompilationContext(options), Print, 
                SetStatus, _decompileCts.Token));
                
            if (success && options.OpenAfterComplete == true)
            {
                Process.Start(new ProcessStartInfo(options.OutputPath) { UseShellExecute = true });
            }
        }
        catch (OperationCanceledException)
        {
            Print(Application.GetResource<string>("LocalizationDecompilationCanceled") + "\n");
        }
#pragma warning disable CA1031
        catch (Exception ex)
#pragma warning restore CA1031
        {
            Print($"\n{Application.GetResource<string>("LocalizationFatalErrorDecompilationAborted")}\n");
            Print($"{ex.Message}\n{ex.StackTrace}\n");

            // We open the ErrorWindow directly in the native UI thread, without any hacky STA threads!
            var errorWindow = new ErrorWindow(ex) { Owner = this };
            errorWindow.ShowDialog();
        }
        finally
        {
            _decompileCts.Dispose();
            _decompileCts = null;
            DecompileButton.Content = Application.GetResource<string>("LocalizationDecompile");
            DecompileButton.IsEnabled = true;
            StatusTextBlock.Text = string.Empty;
        }
    }

    private void CloseButtonClick(object sender, RoutedEventArgs e) => Close();

    private static bool UseSystemFileDialogs
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\WMD");
            return key?.GetValue("UseSystemFileDialogs") is 1;
        }
    }

    private void BrowseSoursePathButtonClick(object sender, RoutedEventArgs e)
    {
        IFileOrFolderDialog dialog = UseSystemFileDialogs
            ? new OpenFileOrFolderDialogSystem()
            : new OpenFileOrFolderDialog();

        dialog.Title = Application.GetResource<string>("LocalizationChooseInput");
        dialog.ShowNewFolderButton = false;
        dialog.Path = SourcePathTextBox.Text;
        dialog.AcceptFiles = true;

        if (dialog.ShowDialog() == true)
            SourcePathTextBox.Text = dialog.ResultPath;
    }

    private void BrowseOutputPathButtonClick(object sender, RoutedEventArgs e)
    {
        IFileOrFolderDialog dialog = UseSystemFileDialogs
            ? new OpenFileOrFolderDialogSystem()
            : new OpenFileOrFolderDialog();

        dialog.Title = Application.GetResource<string>("LocalizationChooseOutput");
        dialog.AcceptFiles = false;
        dialog.ShowNewFolderButton = true;
        dialog.Path = OutputPathTextBox.Text;

        if (dialog.ShowDialog() == true) 
            OutputPathTextBox.Text = dialog.ResultPath;
    }

    private Window _aboutWindow;
    private void AboutButtonClick(object sender, RoutedEventArgs e)
    {
        if (_aboutWindow != null)
            _aboutWindow.Focus();
        else
        {
            _aboutWindow = new AboutWindow();
            _aboutWindow.Closed += (_, _) => _aboutWindow = null;
            _aboutWindow.Show();
        }
    }

    protected void InitUserInterface()
    {
        var options = OperatingSystem.IsWindows() ? DecompilationOptions.LoadFromRegistry()
            : new DecompilationOptions { InputPath = string.Empty, OutputPath = string.Empty };

        if (Application.CommandLineArgs.Count > 0)
        {
            var cli = DecompilationOptions.Parse(Application.CommandLineArgs);

            if (cli.HasError)
            {
                MessageBox.Show(cli.Error, Application.GetResource<string>("LocalizationCliError"), 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (cli.ShowHelp || cli.ListModuleTypes)
            {
                var text = cli.ShowHelp ? DecompilationOptions.GetHelpText() 
                    : DecompilationOptions.GetModuleTypesText();
                MessageBox.Show(text, Title, MessageBoxButton.OK, MessageBoxImage.Information);
                System.Windows.Application.Current.Shutdown(0);
                return;
            }
            else
            {
                options = cli with
                {
                    InputPath = cli.InputPath ?? options.InputPath,
                    OutputPath = cli.OutputPath ?? options.OutputPath,
                    OpenAfterComplete = cli.OpenAfterComplete ?? options.OpenAfterComplete,
                    Mode = cli.Mode ?? options.Mode,
                    DecompileShaders = cli.DecompileShaders ?? options.DecompileShaders,
                    NeedId = cli.NeedId ?? options.NeedId
                };
            }
        }

        ApplyOptions(options);
    }

    protected void ApplyOptions(DecompilationOptions opt)
    {
        SourcePathTextBox.Text = opt.InputPath.TrimEnd('\\');
        OutputPathTextBox.Text = opt.OutputPath.TrimEnd('\\');
        OpenAfterCompleteCheckBox.IsChecked = opt.OpenAfterComplete == true;
        ModeComboBox.SelectedIndex = (int?)opt.Mode ?? 2;
        DecompileShadersCheckBox.IsChecked = opt.DecompileShaders == true;
        GenerateIdFilesCheckBox.IsChecked = opt.NeedId == true;
    }

    protected DecompilationOptions CollectDecompilationOptions() => new()
    {
        InputPath = SourcePathTextBox.Text.Trim(),
        OutputPath = OutputPathTextBox.Text.Trim(),
        OpenAfterComplete = OpenAfterCompleteCheckBox.IsChecked ?? false,
        Mode = (Mode)ModeComboBox.SelectedIndex,
        DecompileShaders = DecompileShadersCheckBox.IsChecked ?? false,
        NeedId = GenerateIdFilesCheckBox.IsChecked ?? false,
    };

    protected void SaveUserInterface() => CollectDecompilationOptions().SaveToRegistry();
        
    private Window _helpWindow;
    private void HelpCommandExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (_helpWindow != null)
            _helpWindow.Focus();
        else
        {
            _helpWindow = new HelpWindow();
            _helpWindow.Closed += (_, _) => _helpWindow = null;
            _helpWindow.Show();
        }
    }

    private void HelpCommandCanExecute(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = true;

    /*private static string GetCurrentLanguageFromRegistry()
    {
        using var key = Registry.CurrentUser.OpenSubKey("Software\\WMD", true);
        if (key == null)
        {
            using var t = Registry.CurrentUser.OpenSubKey("Software", true)?.CreateSubKey("WMD");
            t?.SetValue("Language", "English");
            return "English";
        }
        var language = key.GetValue("Language") as string;
        if (language is "Russian" or "English") return language;
        key.SetValue("Language", "English");
        return "English";
    }*/

    private void LanguageButtonClick(object sender, RoutedEventArgs e)
    {
        var curLang = Application.Language;
        var newLang = curLang == "Russian" ? "English" : "Russian";

        var key = Registry.CurrentUser.OpenSubKey("Software\\WMD", true);
        key?.SetValue("Language", newLang);

        CurrentLanguageLabel.Content = newLang == "English" ? "Eng" : "Рус";
        Application.Language = newLang;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _decompileCts?.Dispose();
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}