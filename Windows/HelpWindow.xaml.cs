using System;
using Decomp.Windows.Controls;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Decomp.Windows;

public partial class HelpWindow
{
    private Button _prevButton;
    private Button CurrentButton
    {
        set
        {
            if (_prevButton == value) 
                return;
            _prevButton?.FontWeight = FontWeights.Normal;
            value.FontWeight = FontWeights.Bold;
            _prevButton = value;
        }
    }

    public HelpWindow()
    {
        InitializeComponent();
        _prevButton = null;
        HelpSectionButtonClick(GeneralButton, null);
    }

    private void OkButtonClick(object sender, RoutedEventArgs e) => Close();
        
    private void HelpSectionButtonClick(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        CurrentButton = button;
        var sectionKey = (string)button.Tag;
        HelpTextBlock.SetDynamicDocument(sectionKey);
    }

    private void LicensesSectionButtonClick(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        CurrentButton = button;
        _licensesDocument ??= BuildLicensesDocument();
        HelpTextBlock.SetDocument(_licensesDocument);
    }

    private static FlowDocument _licensesDocument;
    private static FlowDocument BuildLicensesDocument()
    {
        var doc = new FlowDocument { PagePadding = new Thickness(0) };
        AddMonospaceBlock(doc, ReadEmbeddedText("THIRD_PARTY_NOTICES.md"));
        AddMonospaceBlock(doc, ReadEmbeddedText("---"));
        AddMonospaceBlock(doc, ReadEmbeddedText("LICENSE"));
        return doc;
    }

    private static void AddMonospaceBlock(FlowDocument doc, string text)
    {
        doc.Blocks.Add(new Paragraph(new Run(text))
        {
            FontFamily = new FontFamily("Consolas, Cascadia Mono, Courier New"),
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 16)
        });
    }

    private static string ReadEmbeddedText(string fileName)
    {
        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));

        if (resName is null)
            return string.Empty;

        using var stream = asm.GetManifestResourceStream(resName);
        if (stream is null)
            return string.Empty;

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}