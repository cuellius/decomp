using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Decomp.Windows.Controls;

public static class RichTextBoxExtensions
{
    private static readonly DependencyProperty DynamicDocumentProperty =
        DependencyProperty.RegisterAttached("DynamicDocument", typeof(FlowDocument),
            typeof(RichTextBoxExtensions), new PropertyMetadata(null, OnDynamicDocumentChanged));

    public static void SetDynamicDocument(this RichTextBox richTextBox, string resourceKey) =>
        richTextBox.SetResourceReference(DynamicDocumentProperty, resourceKey);

    private static void OnDynamicDocumentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBox richTextBox && e.NewValue is FlowDocument doc)
        {
            richTextBox.SetDocument(doc);
        }
    }

    public static void SetDocument(this RichTextBox richTextBox, FlowDocument doc) =>
        richTextBox.OnUI(() =>
        {
            doc.SubscribeHyperlinks();
            richTextBox.Document = doc;
        });
}
