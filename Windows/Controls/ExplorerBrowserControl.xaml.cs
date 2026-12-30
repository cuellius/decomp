using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserControl : UserControl
{
    private readonly DispatcherTimer _searchDebounceTimer;
    private bool _isInternalSearchClear;
    private bool _isInternalPathUpdate;

    private readonly bool _useStrFormatByteSizeEx;

    public ExplorerBrowserControl()
    {
        InitializeComponent();
        UpdateAddressAutoComplete();

        _searchDebounceTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _searchDebounceTimer.Tick += OnSearchDebounceTick;

        BrowserHost.BrowserReady += OnBrowserReady;
        BrowserHost.Navigated += OnHostNavigated;
        BrowserHost.SelectionChanged += OnHostSelectionChanged;
        BrowserHost.FileSubmitted += OnHostFileSubmitted;

        BrowserHost.FocusAddressRequested += () => { AddressBox.Focus(); AddressBox.SelectAll(); };
        BrowserHost.FocusSearchRequested += () => { SearchBox.Focus(); SearchBox.SelectAll(); };
        BrowserHost.UpRequested += NavigateUp;

        PreviewKeyDown += OnControlPreviewKeyDown;
        PreviewMouseDown += OnControlPreviewMouseDown;

        UpdateSearchPlaceholder(CurrentPath);

        Loaded += (_, _) => ComponentDispatcher.ThreadPreprocessMessage += OnThreadPreprocessMessage;
        Unloaded += (_, _) => ComponentDispatcher.ThreadPreprocessMessage -= OnThreadPreprocessMessage;

        AddressBox.PathDragOver += (_, e) =>
        {
            // We allow dragging only folders (or files, if IncludeFiles == true)
            e.IsValid = Directory.Exists(e.Path) || (IncludeFiles && File.Exists(e.Path));
        };

        using var key = Registry.CurrentUser.OpenSubKey(@"Software\WMD");
        _useStrFormatByteSizeEx = key?.GetValue("UseStrFormatByteSizeEx") is 1;
    }

    private void OnThreadPreprocessMessage(ref MSG msg, ref bool handled)
    {
        if (handled)
            return;

        var ownerWindow = Window.GetWindow(this);
        if (ownerWindow is not { IsActive: true })
            return;

        switch (msg.message)
        {
            case WM_XBUTTONDOWN:
            {
                // Extract the high-order word (HIWORD) from wParam, which contains the XBUTTON code.
                var xButton = (int)((msg.wParam.ToInt64() >> 16) & 0xFFFF);

                switch (xButton)
                {
                    case XBUTTON1:
                        OnBackClick(this, new RoutedEventArgs());
                        handled = true;
                        return;
                    case XBUTTON2:
                        OnForwardClick(this, new RoutedEventArgs());
                        handled = true;
                        return;
                }

                break;
            }

            // We respond only to key presses, and only when our dialog window is active
            case WM_KEYDOWN:
            case WM_SYSKEYDOWN:
            {
                var key = KeyInterop.KeyFromVirtualKey((int)msg.wParam);
                var modifiers = Keyboard.Modifiers;

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
                switch (modifiers)
                {
                    // Alt + Left -> Back / Up
                    case ModifierKeys.Alt when key == Key.Left:
                        OnBackClick(this, new RoutedEventArgs());
                        handled = true;
                        return;
                    // Alt + Right -> Forward
                    case ModifierKeys.Alt when key == Key.Right:
                        BrowserHost.NavigateForward();
                        handled = true;
                        return;
                    // Alt + Up -> Up one level (cd ..)
                    case ModifierKeys.Alt when key == Key.Up:
                        NavigateUp();
                        handled = true;
                        return;
                    // Alt + D, Ctrl + L, F4 -> Focus the address bar
                    case ModifierKeys.Alt when key == Key.D:
                    case ModifierKeys.Control when key == Key.L:
                    case ModifierKeys.None when key == Key.F4:
                        AddressBox.Focus();
                        AddressBox.SelectAll();
                        handled = true;
                        return;
                    // Ctrl + F, Ctrl + E, F3 -> Focus on search
                    case ModifierKeys.Control when key is Key.F or Key.E:
                    case ModifierKeys.None when key == Key.F3:
                        SearchBox.Focus();
                        SearchBox.SelectAll();
                        handled = true;
                        return;
                    // F5 / Ctrl + R -> Refresh
                    case ModifierKeys.None when key == Key.F5:
                    case ModifierKeys.Control when key == Key.R:
                        BrowserHost.RefreshView();
                        handled = true;
                        return;
                    // Disable Ctrl + Shift + N if folder creation is not allowed (ShowNewFolderButton == false)
                    case ModifierKeys.Control | ModifierKeys.Shift when key == Key.N && !ShowNewFolderButton:
                        handled = true;
                        return;
                }

                break;
            }
        }
    }

    private void UpdateAddressFromAutoComplete(string input)
    {
        var validPath = ResolveNearestValidPath(input);
        if (string.IsNullOrEmpty(validPath) || !BrowserHost.NavigateTo(validPath))
            return;

        AddressBox.Text = validPath;
        BrowserHost.FocusView();
    }

    private void OnAddressSuggestionChosen(object sender, SuggestionChosenEventArgs e) =>
        UpdateAddressFromAutoComplete(e.ChosenText);

    private void OnAddressDragAndDropped(object sender, PathDroppedEventArgs e) =>
        UpdateAddressFromAutoComplete(e.DroppedPath);

    public static readonly DependencyProperty IsAutoCompleteEnabledProperty =
        DependencyProperty.Register(nameof(IsAutoCompleteEnabled), typeof(bool),
            typeof(ExplorerBrowserControl), new PropertyMetadata(true, OnIsAutoCompleteEnabledChanged));

    public bool IsAutoCompleteEnabled
    {
        get => (bool)GetValue(IsAutoCompleteEnabledProperty);
        set => SetValue(IsAutoCompleteEnabledProperty, value);
    }

    private static void OnIsAutoCompleteEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ExplorerBrowserControl)d;
        control.UpdateAddressAutoComplete();
    }

    private void UpdateAddressAutoComplete() =>
        AddressBox.ItemsProvider = IsAutoCompleteEnabled ? AutoCompleteTextBox.DirectoriesItemsProvider : null;

    private void OnSearchBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        var text = SearchBox.Text;
        var hasText = !string.IsNullOrEmpty(text);

        // 1. Show or hide the placeholder (watermark)
        SearchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;

        // 2. Toggle the icon: 'X' (&#xE711;) when text is present, magnifying glass (&#xE721;) when empty
        SearchActionButton.Content = hasText ? "\uE711" : "\uE721";
        SearchActionButton.ToolTip = hasText ? Application.GetResource("LocalizationClearSearch", "Clear search") 
            : Application.GetResource("LocalizationSearch", "Search");

        // If the text was cleared programmatically (e.g., when navigating to a new folder), avoid unnecessary RefreshView updates
        if (_isInternalSearchClear)
            return;

        // 3. Restart the 300ms timer (or reset the filter immediately if the text is completely cleared)
        _searchDebounceTimer.Stop();
        if (!hasText)
            BrowserHost.SearchText = string.Empty;
        else
            _searchDebounceTimer.Start();
    }

    private void OnSearchDebounceTick(object sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        BrowserHost.SearchText = SearchBox.Text;
    }

    private void OnSearchBoxKeyDown(object sender, KeyEventArgs e)
    {
        // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
        switch (e.Key)
        {
            case Key.Escape:
                ClearSearchAndFocusView();
                e.Handled = true;
                break;
            case Key.Enter:
                // When Enter is pressed, trigger the search immediately, without waiting for 300 ms.
                _searchDebounceTimer.Stop();
                BrowserHost.SearchText = SearchBox.Text;
                e.Handled = true;
                break;
        }
    }

    private void OnSearchActionClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(SearchBox.Text))
            ClearSearchAndFocusView();
        else
            SearchBox.Focus();
    }

    private void ClearSearchAndFocusView()
    {
        _searchDebounceTimer.Stop();
        SearchBox.Clear();
        BrowserHost.FocusView();
    }

    private readonly CompositeFormat _searchInFolder =
        CompositeFormat.Parse(Application.GetResource("LocalizationSearchInFolder", "Search {0}")); 

    private void UpdateSearchPlaceholder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path == "shell:MyComputerFolder")
        {
            SearchPlaceholder.Text = Application.GetResource("LocalizationSearchDots", "Search...");
            return;
        }

        // For a drive root (e.g., "C:\"), Path.GetFileName will return an empty string — we keep "C:\"
        var trimmed = path.TrimEnd('\\');
        var folderName = Path.GetFileName(trimmed);
        if (string.IsNullOrEmpty(folderName))
            folderName = path;

        SearchPlaceholder.Text = string.Format(CultureInfo.InvariantCulture, _searchInFolder, folderName);
    }

    public static readonly DependencyProperty CurrentPathProperty =
        DependencyProperty.Register(nameof(CurrentPath), typeof(string), typeof(ExplorerBrowserControl),
            new FrameworkPropertyMetadata("shell:MyComputerFolder", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnCurrentPathChanged));

    public string CurrentPath
    {
        get => (string)GetValue(CurrentPathProperty);
        set => SetValue(CurrentPathProperty, value);
    }

    public static readonly DependencyProperty SelectedPathProperty =
        DependencyProperty.Register(nameof(SelectedPath), typeof(string), typeof(ExplorerBrowserControl), 
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public string SelectedPath
    {
        get => (string)GetValue(SelectedPathProperty);
        set => SetValue(SelectedPathProperty, value);
    }

    public static readonly DependencyProperty IncludeFilesProperty =
        DependencyProperty.Register(nameof(IncludeFiles), typeof(bool),
            typeof(ExplorerBrowserControl), new PropertyMetadata(true, OnIncludeFilesChanged));

    public bool IncludeFiles
    {
        get => (bool)GetValue(IncludeFilesProperty);
        set => SetValue(IncludeFilesProperty, value);
    }

    public static readonly DependencyProperty CanGoForwardProperty =
        DependencyProperty.Register(nameof(CanGoForward), typeof(bool), typeof(ExplorerBrowserControl), new PropertyMetadata(false));

    public bool CanGoForward
    {
        get => (bool)GetValue(CanGoForwardProperty);
        private set => SetValue(CanGoForwardProperty, value);
    }

    public static readonly DependencyProperty CanGoBackProperty =
        DependencyProperty.Register(nameof(CanGoBack), typeof(bool), typeof(ExplorerBrowserControl), new PropertyMetadata(false));

    public bool CanGoBack
    {
        get => (bool)GetValue(CanGoBackProperty);
        private set => SetValue(CanGoBackProperty, value);
    }

    public static readonly DependencyProperty CanGoUpProperty =
        DependencyProperty.Register(nameof(CanGoUp), typeof(bool), typeof(ExplorerBrowserControl), new PropertyMetadata(false));

    public bool CanGoUp
    {
        get => (bool)GetValue(CanGoUpProperty);
        private set => SetValue(CanGoUpProperty, value);
    }

    public static readonly DependencyProperty CanConfirmSelectionProperty =
        DependencyProperty.Register(nameof(CanConfirmSelection), typeof(bool), typeof(ExplorerBrowserControl), new PropertyMetadata(false));

    public static readonly DependencyProperty ShowNewFolderButtonProperty =
        DependencyProperty.Register(nameof(ShowNewFolderButton), typeof(bool),
            typeof(ExplorerBrowserControl), new PropertyMetadata(true, OnShowNewFolderButtonChanged));

    public bool ShowNewFolderButton
    {
        get => (bool)GetValue(ShowNewFolderButtonProperty);
        set => SetValue(ShowNewFolderButtonProperty, value);
    }

    private static void OnShowNewFolderButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ExplorerBrowserControl)d;
        var value = (bool)e.NewValue;
        control.BrowserHost.ShowNewFolderButton = value;
        control.NewFolderButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        control.NewFolderButtonSeparator.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// Manages the activity of the "Select / Open" button in a dialog window. 
    /// </summary>
    public bool CanConfirmSelection
    {
        get => (bool)GetValue(CanConfirmSelectionProperty);
        private set => SetValue(CanConfirmSelectionProperty, value);
    }

    /// <summary>
    /// Triggered upon a double click or pressing Enter on a file, or when ConfirmSelection() is called. 
    /// </summary>
    public event EventHandler<string> SelectionConfirmed;

    private void OnBrowserReady()
    {
        // We apply the values ​​that were bound from XAML before the HWND was created.
        BrowserHost.IncludeFiles = IncludeFiles;
        BrowserHost.ShowNewFolderButton = ShowNewFolderButton;

        if (!string.IsNullOrWhiteSpace(CurrentPath))
            BrowserHost.NavigateTo(CurrentPath);

        UpdateCommandButtonsState();

        var currentMode = BrowserHost.GetViewMode();
        foreach (var item in ViewModeMenu.Items.OfType<MenuItem>())
        {
            item.Uid = item.CommandParameter is string mode && mode == currentMode ? "Selected" : string.Empty;
        }
    }

    private static void OnCurrentPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ExplorerBrowserControl)d;
        var newPath = e.NewValue as string ?? string.Empty;

        // Updating the tooltip via the control instance (this will work both upon initialization from XAML and during navigation)
        control.UpdateSearchPlaceholder(newPath);
        control.UpdateNavigationButtons(newPath);

        if (control.AddressBox.Text != newPath)
            control.AddressBox.Text = newPath;

        // If the change originated from the Explorer itself, we do not trigger a re-navigation.
        if (control._isInternalPathUpdate || !control.BrowserHost.IsExplorerReady)
            return;

        if (!string.IsNullOrWhiteSpace(newPath))
            control.BrowserHost.NavigateTo(newPath);
    }

    private static void OnIncludeFilesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ExplorerBrowserControl)d;
        var includeFiles = (bool)e.NewValue;
        control.BrowserHost.IncludeFiles = includeFiles;
        control.UpdateCanConfirmSelection();
    }

    private void OnHostNavigated(string newPath)
    {
        _isInternalPathUpdate = true;
        try
        {
            SetCurrentValue(CurrentPathProperty, newPath);
            AddressBox.Text = newPath ?? string.Empty;
        }
        finally
        {
            _isInternalPathUpdate = false;
        }

        _searchDebounceTimer.Stop();
        _isInternalSearchClear = true;
        try
        {
            SearchBox.Clear();
        }
        finally
        {
            _isInternalSearchClear = false;
        }

        UpdateSearchPlaceholder(newPath);
        UpdateNavigationButtons(newPath);
        UpdateCanConfirmSelection();
        UpdateCommandButtonsState();
        UpdateDetailsPane();
    }

    private void OnHostSelectionChanged(string selectedPath, bool isFolder)
    {
        SetCurrentValue(SelectedPathProperty, selectedPath);
        UpdateCanConfirmSelection();
        UpdateCommandButtonsState();
        UpdateDetailsPane();
    }

    private void OnHostFileSubmitted(string filePath)
    {
        // Allow confirmation of a double click on a file only when in file-selection mode.
        if (IncludeFiles)
            SelectionConfirmed?.Invoke(this, filePath);
    }

    public void Refresh() => BrowserHost.RefreshView();

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (BrowserHost.CanGoBack)
            BrowserHost.NavigateBack();
        else
            NavigateUp();

        BrowserHost.FocusView();
    }

    private void OnForwardClick(object sender, RoutedEventArgs e)
    {
        BrowserHost.NavigateForward();
        BrowserHost.FocusView();
    }

    public void NavigateUp()
    {
        if (string.IsNullOrWhiteSpace(CurrentPath) ||
            CurrentPath.Equals("shell:MyComputerFolder", StringComparison.OrdinalIgnoreCase))
            return;

        // Remove trailing slash (except for a drive root, e.g., "C:\")
        var trimmed = CurrentPath.Length > 3 ? CurrentPath.TrimEnd('\\', '/') : CurrentPath;
        var parent = Path.GetDirectoryName(trimmed);

        // If we were at a drive root (e.g., "C:\"), navigate to "This PC"
        // If we were at "C:\Users\Admin", navigate to "C:\Users"; from "C:\Users", navigate to "C:\"
        BrowserHost.NavigateTo(!string.IsNullOrEmpty(parent) ? parent : "shell:MyComputerFolder");
    }

    private void OnUpClick(object sender, RoutedEventArgs e)
    {
        NavigateUp();
        BrowserHost.FocusView();
    }

    private readonly CompositeFormat _localizationUpToFile =
        CompositeFormat.Parse(Application.GetResource("LocalizationUpToFile", "Up to \"{0}\""));

    private readonly CompositeFormat _localizationBackToFile =
        CompositeFormat.Parse(Application.GetResource("LocalizationBackToFile", "Back to \"{0}\""));

    private readonly CompositeFormat _localizationForwardToFile =
        CompositeFormat.Parse(Application.GetResource("LocalizationForwardToFile", "Forward to \"{0}\""));

    private void UpdateNavigationButtons(string currentPath)
    {
        CanGoBack = BrowserHost.CanGoBack;
        CanGoForward = BrowserHost.CanGoForward;

        var canGoUp = !string.IsNullOrWhiteSpace(currentPath)
                      && !currentPath.Equals("shell:MyComputerFolder", StringComparison.OrdinalIgnoreCase)
                      && Path.IsPathRooted(currentPath);

        // 1) Up Button (↑)
        UpButton.IsEnabled = canGoUp;
        if (canGoUp)
        {
            var trimmed = currentPath.Length > 3 ? currentPath.TrimEnd('\\', '/') : currentPath;
            var parentPath = Path.GetDirectoryName(trimmed);
            var targetName = GetFolderDisplayName(!string.IsNullOrEmpty(parentPath) ? parentPath : "shell:MyComputerFolder");
            UpButton.ToolTip = string.Format(CultureInfo.InvariantCulture, _localizationUpToFile, targetName) + " (Alt+Up)";
        }
        else
        {
            UpButton.ToolTip = Application.GetResource("LocalizationUpTo", "Up") + " (Alt+Up)";
        }

        // 2) Back Button (←) (note that when the history is empty, it functions like Up)
        BackButton.IsEnabled = CanGoBack || canGoUp;
        if (CanGoBack)
        {
            var backName = GetFolderDisplayName(BrowserHost.PreviousPath);
            BackButton.ToolTip = !string.IsNullOrEmpty(backName)
                ? string.Format(CultureInfo.InvariantCulture, _localizationBackToFile, backName) + " (Alt+Left)"
                : Application.GetResource("LocalizationBackTo", "Back") + " (Alt+Left)";

            
        }
        else if (canGoUp)
        {
            var trimmed = currentPath.Length > 3 ? currentPath.TrimEnd('\\', '/') : currentPath;
            var parentPath = Path.GetDirectoryName(trimmed);
            var targetName = GetFolderDisplayName(!string.IsNullOrEmpty(parentPath) ? parentPath : "shell:MyComputerFolder");
            BackButton.ToolTip = string.Format(CultureInfo.InvariantCulture, _localizationUpToFile, targetName) +
                                 " (Alt+Left)";
        }
        else
        {
            BackButton.ToolTip = Application.GetResource("LocalizationBackTo", "Back") + " (Alt+Left)";
        }

        // 3) Forward Button (→)
        ForwardButton.IsEnabled = CanGoForward;
        if (CanGoForward)
        {
            var forwardName = GetFolderDisplayName(BrowserHost.NextPath);
            ForwardButton.ToolTip = !string.IsNullOrEmpty(forwardName)
                ? string.Format(CultureInfo.InvariantCulture, _localizationForwardToFile, forwardName) + " (Alt+Right)"
                : Application.GetResource("LocalizationForwardTo", "Forward") + " (Alt+Right)";


        }
        else
        {
            ForwardButton.ToolTip = Application.GetResource("LocalizationForwardTo", "Forward") + " (Alt+Right)";
        }
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => BrowserHost.RefreshView();

    private void OnAddressBoxKeyDown(object sender, KeyEventArgs e)
    {
        // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
        switch (e.Key)
        {
            case Key.Enter:
            {
                var validPath = ResolveNearestValidPath(AddressBox.Text);

                AddressBox.Text = !string.IsNullOrEmpty(validPath) && BrowserHost.NavigateTo(validPath)
                    ? validPath : CurrentPath;

                BrowserHost.FocusView();
                e.Handled = true;
                break;
            }
            case Key.Escape:
                AddressBox.Text = CurrentPath;
                BrowserHost.FocusView();
                e.Handled = true;
                break;
        }
    }

    private void OnControlPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var modifiers = Keyboard.Modifiers;

        // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
        switch (modifiers)
        {
            case ModifierKeys.Alt when e.SystemKey == Key.Left:
                OnBackClick(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case ModifierKeys.Alt when e.SystemKey == Key.Right:
                BrowserHost.NavigateForward();
                e.Handled = true;
                break;
            case ModifierKeys.Alt when e.SystemKey == Key.Up:
                NavigateUp();
                e.Handled = true;
                break;
            case ModifierKeys.Alt when e.SystemKey == Key.D:
            case ModifierKeys.Control when e.Key == Key.L:
            case ModifierKeys.None when e.Key == Key.F4:
                AddressBox.Focus();
                AddressBox.SelectAll();
                e.Handled = true;
                break;
            case ModifierKeys.Control when e.Key is Key.F or Key.E:
            case ModifierKeys.None when e.Key == Key.F3:
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
                break;
            case ModifierKeys.None when e.Key == Key.F5:
            case ModifierKeys.Control when e.Key == Key.R:
                BrowserHost.RefreshView();
                e.Handled = true;
                break;
        }
    }

    private void OnControlPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Support for mouse side buttons "Back" and "Forward"
        // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
        switch (e.ChangedButton)
        {
            case MouseButton.XButton1:
                OnBackClick(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case MouseButton.XButton2:
                BrowserHost.NavigateForward();
                e.Handled = true;
                break;
        }
    }

    // Select the entire path when clicking in the address bar, just like in Windows Explorer
    private void OnAddressBoxGotFocus(object sender, KeyboardFocusChangedEventArgs e) => AddressBox.SelectAll();
    
    private void UpdateCanConfirmSelection()
    {
        // 1. A file is selected — allowed only if AcceptFiles == true
        var isValidFileSelected = BrowserHost.IncludeFiles
                                   && !string.IsNullOrEmpty(SelectedPath)
                                   && !BrowserHost.IsSelectedItemFolder
                                   && File.Exists(SelectedPath);

        // 2. A folder is selected — ALWAYS allowed (regardless of whether AcceptFiles is true or false)
        var isValidFolderSelected = !string.IsNullOrEmpty(SelectedPath)
                                    && BrowserHost.IsSelectedItemFolder
                                    && Directory.Exists(SelectedPath);

        // 3. Nothing is selected, but a valid folder is open (i.e., not "This PC") — ALWAYS allowed
        var isCurrentFolderValid = !string.IsNullOrEmpty(CurrentPath)
                                   && Directory.Exists(CurrentPath);

        CanConfirmSelection = isValidFileSelected || isValidFolderSelected || isCurrentFolderValid;
    }

    public string ConfirmSelection()
    {
        string candidate = null;

        if (!string.IsNullOrEmpty(SelectedPath))
        {
            if (BrowserHost.IsSelectedItemFolder && Directory.Exists(SelectedPath))
            {
                // A folder is selected — always choose it (regardless of AcceptFiles)
                candidate = SelectedPath;
            }
            else if (BrowserHost.IncludeFiles && !BrowserHost.IsSelectedItemFolder && File.Exists(SelectedPath))
            {
                // A file is selected — choose it only if AcceptFiles is true
                candidate = SelectedPath;
            }
        }

        // If nothing is selected (or a file is selected while AcceptFiles is false),
        // use the currently open folder (provided it is a valid directory on the disk)
        if (candidate == null && !string.IsNullOrEmpty(CurrentPath) && Directory.Exists(CurrentPath))
            candidate = CurrentPath;

        // ReSharper disable once InvertIf
        if (!string.IsNullOrEmpty(candidate))
        {
            SelectionConfirmed?.Invoke(this, candidate);
            return candidate;
        }

        return null;
    }

    private void ViewModeButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { ContextMenu: { } menu } btn) return;
        menu.PlacementTarget = btn;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    public void SelectItemAfterNavigation(string fullPath) => BrowserHost.SelectItemAfterNavigation(fullPath);

    private static string ResolveNearestValidPath(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var candidate = input.Trim();

        // Support for virtual shell paths (e.g., "shell:MyComputerFolder")
        if (candidate.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            return candidate;

        // If a path to an existing file is entered, we immediately take its parent folder.
        if (File.Exists(candidate))
            candidate = Path.GetDirectoryName(candidate);

        // We gradually move up through the directory levels until we find an existing directory.
        while (!string.IsNullOrEmpty(candidate))
        {
            if (Directory.Exists(candidate))
                return candidate;

            // Path.GetDirectoryName("D:\Xxxx\Yyyy") -> "D:\Xxxx"
            // Path.GetDirectoryName("D:\Xxxx") -> "D:\"
            // Path.GetDirectoryName("D:\") -> null (the loop will end)
            candidate = Path.GetDirectoryName(candidate);
        }

        return null;
    }

    private static string GetFolderDisplayName(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        if (path.Equals("shell:MyComputerFolder", StringComparison.OrdinalIgnoreCase))
            return Application.GetResource("LocalizationThisComputer", "This PC");

        var trimmed = path.Length > 3 ? path.TrimEnd('\\', '/') : path;
        var name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? trimmed : name;
    }

    private void InvokeAndUpdateCommandButtonsState(Action action)
    {
        action();
        UpdateCommandButtonsState();
    }

    private void NewFolderButtonClick(object sender, RoutedEventArgs e) =>
        BrowserHost.CreateNewFolder();

    private void CutButtonClick(object sender, RoutedEventArgs e) => InvokeAndUpdateCommandButtonsState(BrowserHost.CutSelectedItem);
    private void CopyButtonClick(object sender, RoutedEventArgs e) => InvokeAndUpdateCommandButtonsState(BrowserHost.CopySelectedItem);
    private void PasteButtonClick(object sender, RoutedEventArgs e) => InvokeAndUpdateCommandButtonsState(BrowserHost.PasteSelectedItem);
    private void RenameButtonClick(object sender, RoutedEventArgs e) => InvokeAndUpdateCommandButtonsState(BrowserHost.RenameSelectedItem);
    private void DeleteButtonClick(object sender, RoutedEventArgs e) => InvokeAndUpdateCommandButtonsState(BrowserHost.DeleteSelectedItem);

    private void SetViewModeClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { CommandParameter: string mode }) return;
        BrowserHost.SetViewMode(mode);
    }

    private void UpdateCommandButtonsState()
    {
        var state = BrowserHost.GetCommandStates();

        NewFolderButton.IsEnabled = state.CanCreateFolder;
        PasteButton.IsEnabled = state.CanPaste;
        CutButton.IsEnabled = state.CanCutOrDelete;
        DeleteButton.IsEnabled = state.CanCutOrDelete;
        CopyButton.IsEnabled = state.CanCopy;
        RenameButton.IsEnabled = state.CanRename;
    }

    private void DetailsPaneToggleChanged(object sender, RoutedEventArgs e)
    {
        var show = DetailsPaneToggle.IsChecked == true;
        DetailsPaneBorder.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show) 
            UpdateDetailsPane();
    }

    private void ViewModeMenuOpened(object sender, RoutedEventArgs e)
    {
        if (sender is not ContextMenu menu) return;

        var currentMode = BrowserHost.GetViewMode();
        foreach (var item in menu.Items.OfType<MenuItem>())
        {
            item.Uid = item.CommandParameter is string mode && mode == currentMode
                ? "Selected" : string.Empty;
        }
    }

    private void UpdateDetailsPane()
    {
        if (DetailsPaneBorder.Visibility != Visibility.Visible) return;

        var selectedPath = BrowserHost.SelectedPath;
        if (string.IsNullOrEmpty(selectedPath) || !Path.Exists(selectedPath))
        {
            DetailNameText.Text = string.Empty;
            DetailTypeText.Text = "—";
            DetailSizeText.Text = "—";
            DetailModifiedText.Text = "—";
            DetailIconImage.Source = null;
            return;
        }

        var info = new FileInfo(selectedPath);
        var isDir = (info.Attributes & FileAttributes.Directory) != 0;

        var (icon, typeName) = ShellFileInfoHelper.GetJumboFileInfo(selectedPath, isDir);

        DetailIconImage.Source = icon;
        DetailNameText.Text = info.Name;
        DetailTypeText.Text = string.IsNullOrWhiteSpace(typeName) ? "—" : typeName;
        DetailSizeText.Text = isDir ? "—" :
            _useStrFormatByteSizeEx ? ShellFileInfoHelper.FormatFileSize(info.Length) : FormatFileSize(info.Length);
        DetailModifiedText.Text = info.LastWriteTime.ToString("g", CultureInfo.InvariantCulture);
    }

    private static string FormatFileSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        var unitIndex = 0;

        while (size >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return unitIndex == 0 ? $"{bytes:N0} {units[0]}" : $"{size:0.##} {units[unitIndex]}";
    }

    private PropertyKey _currentSortKey = ShellSortKeys.Name;
    private bool _currentSortAscending = true;

    private void OnSortButtonClick(object sender, RoutedEventArgs e)
    {
        MenuExtensions.SetIsSelected(SortNameItem, _currentSortKey == ShellSortKeys.Name);
        MenuExtensions.SetIsSelected(SortDateItem, _currentSortKey == ShellSortKeys.DateModified);
        MenuExtensions.SetIsSelected(SortTypeItem, _currentSortKey == ShellSortKeys.Type);
        MenuExtensions.SetIsSelected(SortSizeItem, _currentSortKey == ShellSortKeys.Size);

        MenuExtensions.SetIsSelected(SortAscItem, _currentSortAscending);
        MenuExtensions.SetIsSelected(SortDescItem, !_currentSortAscending);

        SortContextMenu.PlacementTarget = SortButton;
        SortContextMenu.Placement = PlacementMode.Bottom;
        SortContextMenu.IsOpen = true;
    }

    private void OnSortFieldClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        _currentSortKey = item.Tag?.ToString() switch
        {
            "Date" => ShellSortKeys.DateModified,
            "Type" => ShellSortKeys.Type,
            "Size" => ShellSortKeys.Size,
            _ => ShellSortKeys.Name
        };
        BrowserHost.SetSort(_currentSortKey, _currentSortAscending);
    }

    private void OnSortOrderClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        _currentSortAscending = !string.Equals(item.Tag?.ToString(), "Desc", StringComparison.OrdinalIgnoreCase);
        BrowserHost.SetSort(_currentSortKey, _currentSortAscending);
    }
}

