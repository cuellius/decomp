using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Decomp.Windows.Controls;

namespace Decomp.Windows;

public partial class OpenFileOrFolderDialog : IFileOrFolderDialog
{
    public string ResultPath { get; private set; }

    public string Path
    {
        get => BrowserControl.CurrentPath;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                return;

            if (File.Exists(value))
            {
                var parentDir = System.IO.Path.GetDirectoryName(value);
                if (string.IsNullOrEmpty(parentDir)) 
                    return;

                BrowserControl.SelectItemAfterNavigation(value);
                BrowserControl.CurrentPath = parentDir;
            }
            else if (Directory.Exists(value) || value.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
                BrowserControl.CurrentPath = value;
        }
    }

    private bool _isClosing;
    private void CloseWithResult(bool result)
    {
        if (_isClosing)
            return;

        _isClosing = true;

        if (IsLoaded && ComponentDispatcher.IsThreadModal)
            DialogResult = result;
        else
            Close();
    }

    public bool AcceptFiles
    {
        get => BrowserControl.IncludeFiles;
        set
        {
            BrowserControl.IncludeFiles = value;
            TargetLabel.SetResourceReference(TextBlock.TextProperty,
                value ? "LocalizationFolderOrFile" : "LocalizationFolder");
            ConfirmButton.SetResourceReference(ContentProperty,
                value ? "LocalizationSelect" : "LocalizationSelectFolder");

            UpdateSelectedNameBox();
        }
    }

    public bool ShowNewFolderButton
    {
        get => BrowserControl.ShowNewFolderButton;
        set => BrowserControl.ShowNewFolderButton = value;
    }

    public bool IsAutoCompleteEnabled
    {
        get => BrowserControl.IsAutoCompleteEnabled;
        set => BrowserControl.IsAutoCompleteEnabled = value;
    }

    public OpenFileOrFolderDialog()
    {
        InitializeComponent();

        var dpdSelected = DependencyPropertyDescriptor.FromProperty(
            ExplorerBrowserControl.SelectedPathProperty, typeof(ExplorerBrowserControl));
        dpdSelected?.AddValueChanged(BrowserControl, (_, _) => UpdateSelectedNameBox());

        var dpdCurrent = DependencyPropertyDescriptor.FromProperty(
            ExplorerBrowserControl.CurrentPathProperty, typeof(ExplorerBrowserControl));
        dpdCurrent?.AddValueChanged(BrowserControl, (_, _) => UpdateSelectedNameBox());

        Loaded += (_, _) =>
        {
            if (Template?.FindName("RootGrid", this) is FrameworkElement rootGrid)
                rootGrid.Margin = new Thickness(0);

            if (Template?.FindName("PART_Border", this) is Border partBorder)
            {
                partBorder.Margin = new Thickness(0);
                partBorder.Effect = null; // Remove DropShadowEffect, since the shadow is now rendered by Windows via GlassFrameThickness="1"
            }

            if (Template?.FindName("Icon", this) is FrameworkElement icon)
            {
                icon.Margin = new Thickness(4, 3, 0, 0);
                icon.VerticalAlignment = VerticalAlignment.Center;
            }
        };
    }

    private void UpdateSelectedNameBox()
    {
        if (BrowserControl.IncludeFiles)
        {
            // In file selection mode, display the name of the selected item
            SelectedNameBox.Text = !string.IsNullOrEmpty(BrowserControl.SelectedPath)
                ? System.IO.Path.GetFileName(BrowserControl.SelectedPath) : string.Empty;
        }
        else
        {
            // In folder selection mode, display the selected folder, or the currently open folder if nothing is selected
            var target = !string.IsNullOrEmpty(BrowserControl.SelectedPath)
                ? BrowserControl.SelectedPath : BrowserControl.CurrentPath;

            SelectedNameBox.Text = target;
        }
    }

    private void OnBrowserSelectionConfirmed(object sender, string path)
    {
        ResultPath = path;
        CloseWithResult(true);
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        var path = BrowserControl.ConfirmSelection();
        if (string.IsNullOrEmpty(path)) 
            return;

        ResultPath = path;
        CloseWithResult(true);
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        CloseWithResult(false);
    }

    // ReSharper disable once StringLiteralTypo
    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    // ReSharper disable InconsistentNaming
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_DONOTROUND = 1;
    private const int DWMWA_BORDER_COLOR = 34;
    // ReSharper restore InconsistentNaming

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var hwnd = new WindowInteropHelper(this).Handle;
        var preference = DWMWCP_DONOTROUND;
        _ = DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));

        // // ((SolidColorBrush)FindResource("VS2012WindowBorderBrush")).Color
        //Activated += (_, _) => SetWindowBorderColor(ToColorRef(SystemParameters.WindowGlassColor)); 
        Activated += (_, _) => SetWindowBorderColor(0x00CC7A00); // Blue accent (#007ACC)
        Deactivated += (_, _) => SetWindowBorderColor(0x00CCCCCC); // Muted gray (#CCCCCC)
    }

    // ((SolidColorBrush)FindResource("VS2012WindowBorderBrush")).Color
    //private static int ToColorRef(Color color) => (color.B << 16) | (color.G << 8) | color.R;

    private void SetWindowBorderColor(int bgrColor)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
            _ = DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref bgrColor, sizeof(int));
    }
}

