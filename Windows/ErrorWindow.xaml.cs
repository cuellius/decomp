using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using Decomp.ThirdParty.Ben.Demystifier;

namespace Decomp.Windows;

public partial class ErrorWindow
{
    private static readonly List<Window> ErrorWindows = [];
    public static void CloseAllErrorWindows()
    {
        foreach (var w in ErrorWindows.ToArray())
        {
            try
            {
                if (w.Dispatcher.CheckAccess())
                    w.Close();
                else
                    w.Dispatcher.InvokeAsync(w.Close);
            }
#pragma warning disable CA1031
            catch
#pragma warning restore CA1031
            {
                // ignored
            }
        }
    }

    public ErrorWindow(Exception exception)
    {
        InitializeComponent();

        FatalErrorTextBlock.Inlines.Clear();
        FatalErrorTextBlock.Inlines.Add(Application.GetResource<string>("LocalizationFatalError"));
        FatalErrorTextBlock.Inlines.Add(" ");
        var hyperLink = new Hyperlink { NavigateUri = new Uri("https://github.com/cuellius/decomp/issues") };
        hyperLink.Inlines.Add("https://github.com/cuellius/decomp/issues");
        hyperLink.RequestNavigate += BugReportHyperlinkOnRequestNavigate;
        FatalErrorTextBlock.Inlines.Add(hyperLink);
        
        InformationTextBlock.Text = exception?.Demystify().ToString() ?? "";
    }

    private void InfoOnExpanded(object sender, RoutedEventArgs e)
    {
        var animation = new DoubleAnimation
        {
            From = Height,
            By = InformationTextBlock.MinHeight,
            //EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            Duration = TimeSpan.FromSeconds(0.18)
        };
        BeginAnimation(HeightProperty, animation);
    }

    private void InfoOnCollapsed(object sender, RoutedEventArgs e)
    {
        var animation = new DoubleAnimation
        {
            From = Height,
            By = -InformationTextBlock.MinHeight,
            //EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            Duration = TimeSpan.FromSeconds(0.18)
        };
        BeginAnimation(HeightProperty, animation);
    }

    private void BugReportHyperlinkOnRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            NativeClipboard.TrySetText(e.Uri.AbsoluteUri);
            MessageBox.Show(string.Format(CultureInfo.InvariantCulture, 
                    Application.GetResource<string>("LocalizationErrorNoBrowser"), e.Uri.AbsoluteUri),
                System.Windows.Application.Current.MainWindow?.Title ?? "Open Link",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        e.Handled = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);

        for (var i = 0; i < ErrorWindows.Count; i++)
        {
            if (!ReferenceEquals(ErrorWindows[i], this)) continue;
            ErrorWindows.RemoveAt(i);
            break;
        }
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        ErrorWindows.Add(this);
    }
}