using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace Decomp.Windows.Controls;

public static class ControlsMethods
{
    internal static void OnUI(this DispatcherObject obj, Action action)
    {
        if (obj is null) return;

        if (obj.Dispatcher.CheckAccess())
            action();
        else
            obj.Dispatcher.InvokeAsync(action);
    }

    internal static T OnUI<T>(this DispatcherObject obj, Func<T> func, T defaultValue = default!) => 
        obj is null ? defaultValue : obj.Dispatcher.CheckAccess() ? func() : obj.Dispatcher.Invoke(func);

    [Obsolete("Move background work to `Task.Run` / `async-await`, and then a forced `Render` won't be necessary.")]
    public static void SetContent(this ContentControl control, object content) => 
        control.OnUI(() => control!.Content = content);

    public static void SetText(this TextBlock textBlock, string text) =>
        textBlock.OnUI(() => textBlock!.Text = text);

    public static void SetText(this RichTextBox richTextBox, string text) =>
        richTextBox.OnUI(() =>
        {
            richTextBox!.Document.Blocks.Clear();
            if (!string.IsNullOrEmpty(text))
            {
                richTextBox.Document.Blocks.Add(new Paragraph(new Run(text)));
            }
        });

    internal static void SubscribeHyperlinks(this DependencyObject root)
    {
        foreach (var hyperlink in GetLogicalDescendants(root).OfType<Hyperlink>())
        {
            hyperlink.IsEnabled = true;
            hyperlink.RequestNavigate -= OnHyperlinkRequestNavigate;
            hyperlink.RequestNavigate += OnHyperlinkRequestNavigate;
        }
    }

    internal static void OnHyperlinkRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            if (e.Uri is not null)
            {
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri)
                {
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            NativeClipboard.TrySetText(e.Uri?.AbsoluteUri);
            MessageBox.Show(string.Format(CultureInfo.InvariantCulture,
                    Application.GetResource<string>("LocalizationErrorNoBrowser"), e.Uri?.AbsoluteUri),
                System.Windows.Application.Current.MainWindow?.Title ?? "Open Link",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        e.Handled = true;
    }

    internal static IEnumerable<DependencyObject> GetLogicalDescendants(this DependencyObject root)
    {
        var stack = new Stack<DependencyObject>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            foreach (var child in LogicalTreeHelper.GetChildren(current).OfType<DependencyObject>())
            {
                yield return child;
                stack.Push(child);
            }
        }
    }
}