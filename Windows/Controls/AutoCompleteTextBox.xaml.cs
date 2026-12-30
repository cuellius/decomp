using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Decomp.Windows.Controls;

public partial class AutoCompleteTextBox
{
    public Func<string, IEnumerable<string>> ItemsProvider { get; set; }
    protected virtual IEnumerable<string> GetItems(string textPattern) => ItemsProvider?.Invoke(textPattern) ?? [];

    private const int DefaultItemsProviderMaxItems = 100;

    public static IEnumerable<string> FileSystemEntriesItemsProvider(string textPattern)
    {
        if (textPattern.Length < 2 || textPattern[1] != ':')
            return [];

        // If a drive letter is entered (e.g., "C" or "D:"), suggest available drives
        if (textPattern.Length <= 2 && !textPattern.Contains('\\', StringComparison.Ordinal))
        {
            return DriveInfo.GetDrives().Select(d => d.Name) // "C:\", "D:\" etc.
                .Where(name => name.StartsWith(textPattern, StringComparison.OrdinalIgnoreCase));
        }

        var lastSlashPos = textPattern.LastIndexOf('\\');
        if (lastSlashPos == -1)
            return [];

        var baseFolder = textPattern[..(lastSlashPos + 1)];
        var searchPattern = textPattern[(lastSlashPos + 1)..] + "*";

        if (!Directory.Exists(baseFolder))
            return [];

        var options = new EnumerationOptions
        {
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false
        };

        try
        {
            return Directory.EnumerateFileSystemEntries(baseFolder, searchPattern, options)
                .Take(DefaultItemsProviderMaxItems) // protection against UI freezing on folders with 50,000 files
                .ToArray();
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public static IEnumerable<string> DirectoriesItemsProvider(string textPattern)
    {
        if (string.IsNullOrWhiteSpace(textPattern))
            return [];

        if (textPattern.Length <= 2 && !textPattern.Contains('\\', StringComparison.Ordinal))
        {
            return DriveInfo.GetDrives().Select(d => d.Name)
                .Where(name => name.StartsWith(textPattern, StringComparison.OrdinalIgnoreCase));
        }

        var lastSlashPos = textPattern.LastIndexOf('\\');
        if (lastSlashPos == -1)
            return [];

        var baseFolder = textPattern[..(lastSlashPos + 1)];
        var searchPattern = textPattern[(lastSlashPos + 1)..] + "*";

        if (!Directory.Exists(baseFolder))
            return [];

        var options = new EnumerationOptions
        {
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false
        };

        try
        {
            return Directory.EnumerateDirectories(baseFolder, searchPattern, options)
                .Take(DefaultItemsProviderMaxItems) // protection against UI freezing on folders with 50,000 files
                .ToArray();
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private bool _loaded;
    private bool _prevState;
    private ListBox ItemsListBox => Template.FindName("PART_ItemList", this) as ListBox;
    private Popup Popup => Template.FindName("PART_Popup", this) as Popup;

    public event EventHandler<SuggestionChosenEventArgs> SuggestionChosen;

    protected void OnSuggestionChosen(string chosenText) =>
        SuggestionChosen?.Invoke(this, new SuggestionChosenEventArgs(chosenText));

    protected void CommitSuggestion(string selectedText)
    {
        Text = selectedText;
        CaretIndex = Text.Length;
        OnSuggestionChosen(selectedText);
    }

    public AutoCompleteTextBox() => InitializeComponent();

    private Window GetParentWindow()
    {
        DependencyObject d = this;
        while (d != null && d is not Window) d = LogicalTreeHelper.GetParent(d);
        return d as Window;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _loaded = true;

        KeyDown += AutoCompleteTextBoxKeyDown;
        KeyUp += AutoCompleteTextBoxKeyUp;
        PreviewKeyDown += AutoCompleteTextBoxPreviewKeyDown;
        ItemsListBox.PreviewMouseDown += ItemsListBoxPreviewMouseDown;
        ItemsListBox.KeyDown += ItemsListBoxKeyDown;
        Popup.Closed += (_, _) => ItemsListBox.ItemsSource = null;

        var parentWindow = GetParentWindow();
        if (parentWindow == null) 
            return;
        parentWindow.Deactivated += (_, _) => { _prevState = Popup.IsOpen; Popup.IsOpen = false; };
        parentWindow.Activated += (_, _) => Popup.IsOpen = _prevState;
    }

    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (!_loaded) return;
        try
        {
            var variants = GetItems(Text).ToList();
            ItemsListBox.ItemsSource = variants;
            Popup.IsOpen = ItemsListBox.Items.Count > 0;
        }
#pragma warning disable CA1031
        catch
#pragma warning restore CA1031
        {
            // ignored
        }
    }

    private void AutoCompleteTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        Popup.IsOpen = false;
        UpdateSource();
    }

    private void AutoCompleteTextBoxKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Popup.IsOpen) Popup.IsOpen = false; 
    }

    private void AutoCompleteTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (ItemsListBox.Items.Count <= 0 || e.OriginalSource is ListBoxItem) return;
        // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
        switch (e.Key)
        {
            case Key.Up:
            case Key.Down:
            case Key.Prior:
            case Key.Next:
                ItemsListBox.Focus();
                ItemsListBox.SelectedIndex = 0;
                var lbi = (ListBoxItem)ItemsListBox.ItemContainerGenerator.ContainerFromIndex(ItemsListBox.SelectedIndex);
                lbi.Focus();
                e.Handled = true;
                break;

        }
    }

    private void ItemsListBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is not ListBoxItem tb) 
            return;

        e.Handled = true;
        // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
        switch (e.Key)
        {
            case Key.Enter:
                CommitSuggestion(tb.Content as string ?? string.Empty);
                UpdateSource();
                break;
            case Key.Oem5:
                CommitSuggestion(tb.Content is string s ? s + "\\" : string.Empty);
                break;
            default:
                e.Handled = false;
                break;
        }
        if (!e.Handled) return;

        Keyboard.Focus(this);
        Popup.IsOpen = false;

        //if (Text != null) 
        Select(Text.Length, 0);
    }

    private void ItemsListBoxPreviewMouseDown(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || e.OriginalSource is not TextBlock tb) return;
        CommitSuggestion(tb.Text);
        Select(Text.Length, 0);
        UpdateSource();
        Popup.IsOpen = false;
        e.Handled = true;
    }

    private void UpdateSource()
    {
        if (GetBindingExpression(TextProperty) == null) return;
        var bindingExpression = GetBindingExpression(TextProperty);
        bindingExpression?.UpdateSource();
    }

    public event EventHandler<PathDragOverEventArgs> PathDragOver;
    public event EventHandler<PathDroppingEventArgs> PathDropping;
    public event EventHandler<PathDroppedEventArgs> PathDropped;

    protected virtual void OnDragAndDropValidating(PathDragOverEventArgs e)
        => PathDragOver?.Invoke(this, e);

    protected virtual void OnPathDropping(PathDroppingEventArgs e)
        => PathDropping?.Invoke(this, e);

    protected virtual void OnPathDropped(PathDroppedEventArgs e)
        => PathDropped?.Invoke(this, e);

    protected override void OnDrop(DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths)
        {
            var droppingArgs = new PathDroppingEventArgs(paths[0]);
            OnPathDropping(droppingArgs);

            if (!droppingArgs.Cancel)
            {
                Text = droppingArgs.Path;
                CaretIndex = Text.Length;
                OnPathDropped(new PathDroppedEventArgs(droppingArgs.Path));
            }

            e.Handled = true;
            return;
        }

        base.OnDrop(e);
    }

    protected override void OnDragEnter(DragEventArgs e) => HandleDragValidation(e, isEnter: true);
    protected override void OnDragOver(DragEventArgs e) => HandleDragValidation(e, isEnter: false);

    private void HandleDragValidation(DragEventArgs e, bool isEnter)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths)
        {
            var args = new PathDragOverEventArgs(paths[0]);
            OnDragAndDropValidating(args);

            e.Effects = args.IsValid ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
            return;
        }

        if (isEnter)
            base.OnDragEnter(e);
        else
            base.OnDragOver(e);
    }
}