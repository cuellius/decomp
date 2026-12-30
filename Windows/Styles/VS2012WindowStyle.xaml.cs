using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;

namespace Decomp.Windows.Styles;

// ReSharper disable once InconsistentNaming
[SuppressMessage("Design", "CA1010:Generic interface should also be implemented", Justification = "Inherits from WPF ResourceDictionary")]
public partial class VS2012WindowStyle
{
    public static readonly DependencyProperty ShowMinMaxButtonsProperty =
        DependencyProperty.RegisterAttached("ShowMinMaxButtons", typeof(bool), typeof(VS2012WindowStyle), 
            new PropertyMetadata(true));

    public static bool GetShowMinMaxButtons(DependencyObject obj) =>
        (bool)obj.GetValue(ShowMinMaxButtonsProperty);

    public static void SetShowMinMaxButtons(DependencyObject obj, bool value) =>
        obj.SetValue(ShowMinMaxButtonsProperty, value);

    private void IconMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Window.GetWindow((DependencyObject)sender) is not { } window)
            return;

        if (e.ClickCount > 1)
            SystemCommands.CloseWindow(window);
        else
            SystemCommands.ShowSystemMenu(window, window.PointToScreen(new Point(0, 32)));
    }

    private void CloseButtonClick(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow((DependencyObject)sender) is { } window)
            SystemCommands.CloseWindow(window);
    }

    private void MinButtonClick(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow((DependencyObject)sender) is { } window)
            SystemCommands.MinimizeWindow(window);
    }

    private void MaxButtonClick(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow((DependencyObject)sender) is not { } window) 
            return;

        if (window.WindowState == WindowState.Maximized)
            SystemCommands.RestoreWindow(window);
        else
            SystemCommands.MaximizeWindow(window);
    }

    private static readonly Dictionary<Window, Size> WindowSizeDictionary = new ();
    private static void SaveWindowSize(Window w) =>
        WindowSizeDictionary.TryAdd(w, new Size(w.Width, w.Height));

    private static void RestoreWindowSize(Window w)
    {
        if (!WindowSizeDictionary.Remove(w, out var size))
            return;

        w.Width = size.Width;
        w.Height = size.Height;
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Window window)
            return;

        window.StateChanged += (_, _) => UpdateMaximizedBounds(window);
        window.Closed += (_, _) => WindowSizeDictionary.Remove(window);

        UpdateMaximizedBounds(window);
    }

    private static void UpdateMaximizedBounds(Window window)
    {
        // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
        switch (window.WindowState)
        {
            case WindowState.Maximized:
                SaveWindowSize(window);
                var workArea = GetWorkAreaForWindow(window);
                var chrome = WindowChrome.GetWindowChrome(window);
                var thickness = chrome?.ResizeBorderThickness ?? new Thickness(7);
                window.MaxWidth = window.MinWidth = workArea.Width + thickness.Left;
                window.MaxHeight = window.MinHeight = workArea.Height + thickness.Top;
                break;

            case WindowState.Normal:
                window.MaxWidth = window.MaxHeight = double.PositiveInfinity;
                window.MinWidth = window.MinHeight = 0;
                RestoreWindowSize(window);
                break;

            case WindowState.Minimized:
                // nothing
                break;
        }
    }

    private static unsafe Rect GetWorkAreaForWindow(Window w)
    {
        var hwnd = new WindowInteropHelper(w).Handle;
        var hMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        var mi = new MONITORINFO { cbSize = sizeof(MONITORINFO) };

        if (hMonitor == IntPtr.Zero || !GetMonitorInfo(hMonitor, ref mi))
            return SystemParameters.WorkArea;

        if (PresentationSource.FromVisual(w)?.CompositionTarget is { } target)
        {
            var topLeft = target.TransformFromDevice.Transform(new Point(mi.rcWorkLeft, mi.rcWorkTop));
            var bottomRight = target.TransformFromDevice.Transform(new Point(mi.rcWorkRight, mi.rcWorkBottom));
            return new Rect(topLeft, bottomRight);
        }

        var hr = GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out var dpiX, out _);
        var scale = 96.0 / (hr == 0 && dpiX != 0 ? dpiX : 96);
        return new Rect(mi.rcWorkLeft * scale, mi.rcWorkTop * scale,
            (mi.rcWorkRight - mi.rcWorkLeft) * scale, (mi.rcWorkBottom - mi.rcWorkTop) * scale);
    }


    // ReSharper disable InconsistentNaming
    private const uint MONITOR_DEFAULTTONEAREST = 2;
    private const int MDT_EFFECTIVE_DPI = 0;

    [LibraryImport("User32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    // ReSharper disable once StringLiteralTypo
    [LibraryImport("Shcore.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [LibraryImport("User32.dll", EntryPoint = "GetMonitorInfoW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public int rcMonitorLeft;
        public int rcMonitorTop;
        public int rcMonitorRight;
        public int rcMonitorBottom;
        public int rcWorkLeft;
        public int rcWorkTop;
        public int rcWorkRight;
        public int rcWorkBottom;
        public uint dwFlags;
    }
    // ReSharper restore InconsistentNaming
}