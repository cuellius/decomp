using System;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Decomp.Windows;

public partial class AboutWindow
{
    public AboutWindow()
    {
        InitializeComponent();
        var version = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "Unknown";

        VersionTextBlock.SetResourceReference(TagProperty, "LocalizationVersion");
        VersionTextBlock.SetBinding(TextBlock.TextProperty, new Binding(nameof(Tag))
        {
            Source = VersionTextBlock,
            Converter = new ResourceLocalizationVersionToStringConverter(),
            ConverterParameter = version,
            ConverterCulture = CultureInfo.InvariantCulture
        });
    }

    private void OkButtonClick(object sender, RoutedEventArgs e) => Close();

    private sealed class ResourceLocalizationVersionToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is string fmt ? string.Format(culture, fmt, parameter) : "Version: Unknown";
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) 
            => throw new NotSupportedException();
    }
}