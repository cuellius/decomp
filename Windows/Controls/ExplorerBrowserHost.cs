using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserHost : HwndHost
{
    private IntPtr _hwnd;
    private IExplorerBrowser _explorerBrowserInterface;

    public bool ShowNewFolderButton
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;

            // Reload the current folder so that ExplorerBrowser requests GetPaneState again
            if (!IsExplorerReady || string.IsNullOrWhiteSpace(CurrentFolderPath)) 
                return;

            var target = Path.IsPathRooted(CurrentFolderPath) ? CurrentFolderPath : "shell:MyComputerFolder";
            NavigateTo(target);
        }
    } = true;

    public bool IsExplorerReady { get; private set; }
    public event Action BrowserReady;

    private uint _adviseCookie;
    private ExplorerBrowserEventsProvider _explorerBrowserEvents;
    private ServiceProvider _serviceProvider;
    public event Action<string> Navigated;

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        _hwnd = CreateWindowEx(0, "static", "", WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN, 0, 0, 200, 400,
            hwndParent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        SetWindowTheme(_hwnd, "Explorer", null);

        Dispatcher.BeginInvoke(new Action(() =>
        {
            var rect = new NativeRect
            {
                Left = 0,
                Top = 0,
                Right = (int)ActualWidth,
                Bottom = (int)ActualHeight
            };

            var hr = CoCreateInstance(in CLSID_ExplorerBrowser, IntPtr.Zero, CLSCTX_INPROC_SERVER,
                in IID_IExplorerBrowser, out _explorerBrowserInterface);
            if (hr < 0 || _explorerBrowserInterface is null)
                throw new InvalidOperationException(
                    $"Failed to create IExplorerBrowser COM instance (HRESULT: 0x{hr:X8}).");
            
            _serviceProvider = new ServiceProvider { Owner = this };
            // ReSharper disable once SuspiciousTypeConversion.Global
            (_explorerBrowserInterface as IObjectWithSite)?.SetSite(_serviceProvider);

            _explorerBrowserEvents = new ExplorerBrowserEventsProvider { Owner = this };
            _explorerBrowserInterface.Advise(_explorerBrowserEvents, out _adviseCookie);

            IsExplorerReady = true;

            Options = ExplorerBrowserOptions.ShowFrames | ExplorerBrowserOptions.NoBorder; 
            _settings = new FolderSettings
            {
                ViewMode = FolderViewMode.Details,
                Options = FolderOptions.SingleSelection | FolderOptions.ShowSelectionAlways | FolderOptions.NoWebView
            };
            _explorerBrowserInterface.Initialize(_hwnd, in rect, in _settings);

            BrowserReady?.Invoke();
        }), DispatcherPriority.Loaded);

        return new HandleRef(this, _hwnd);
    }

    public event Action FocusAddressRequested;
    public event Action FocusSearchRequested;
    public event Action UpRequested;

    protected override bool TranslateAcceleratorCore(ref MSG msg, ModifierKeys modifiers)
    {
        if (!IsExplorerReady)
            return base.TranslateAcceleratorCore(ref msg, modifiers);

        if (msg.message is WM_KEYDOWN or WM_SYSKEYDOWN)
        {
            var key = KeyInterop.KeyFromVirtualKey((int)msg.wParam);

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
            switch (modifiers)
            {
                // Alt + Left -> Back
                case ModifierKeys.Alt when key == Key.Left:
                    NavigateBack();
                    return true;
                // Alt + Right -> Forward 
                case ModifierKeys.Alt when key == Key.Right:
                    NavigateForward();
                    return true;
                // Alt + Up -> Up a level 
                case ModifierKeys.Alt when key == Key.Up:
                    UpRequested?.Invoke();
                    return true;
                // Alt + D, Ctrl + L, F4 -> Focus to address bar 
                case ModifierKeys.Alt when key == Key.D:
                case ModifierKeys.Control when key == Key.L:
                case ModifierKeys.None when key == Key.F4:
                    FocusAddressRequested?.Invoke();
                    return true;
                // Ctrl + F, Ctrl + E, F3 -> Focus to search 
                case ModifierKeys.Control when key is Key.F or Key.E:
                case ModifierKeys.None when key == Key.F3:
                    FocusSearchRequested?.Invoke();
                    return true;
                // Ctrl + Shift + N -> new folder
                case ModifierKeys.Control | ModifierKeys.Shift when key == Key.N && !ShowNewFolderButton:
                    return true;
                // F5 / Ctrl + R -> Refresh 
                case ModifierKeys.None when key == Key.F5:
                case ModifierKeys.Control when key == Key.R:
                    RefreshView();
                    return true;
            }
        }

        IShellView view = null;
        try
        {
            if (_explorerBrowserInterface.GetCurrentView(in IID_IShellView, out view) == 0 && view != null)
            {
                var pMsg = Marshal.AllocHGlobal(Marshal.SizeOf(msg));
                try
                {
                    Marshal.StructureToPtr(msg, pMsg, false);
                    if (view.TranslateAccelerator(pMsg) == S_OK)
                        return true;
                }
                finally
                {
                    Marshal.FreeHGlobal(pMsg);
                }
            }
        }
        finally
        {
            ReleaseCom(view);
        }

        return base.TranslateAcceleratorCore(ref msg, modifiers);
    }

    public ExplorerBrowserOptions Options
    {
        get 
        { 
            _explorerBrowserInterface.GetOptions(out var opt);
            return opt;
        }
        set => _explorerBrowserInterface.SetOptions(value);
    }

    private FolderSettings _settings;

    public FolderSettings Settings
    {
        set
        {
            _settings = value;
            _explorerBrowserInterface.SetFolderSettings(value);
        }
        get => _settings;
    }

    public bool IncludeFiles
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;

            if (IsExplorerReady)
                RefreshView();
        }
    }

    protected override void OnWindowPositionChanged(Rect rcBoundingBox)
    {
        base.OnWindowPositionChanged(rcBoundingBox);

        if (_explorerBrowserInterface == null) 
            return;

        var rect = new NativeRect
        {
            Left = 0,
            Top = 0,
            Right = (int)rcBoundingBox.Width,
            Bottom = (int)rcBoundingBox.Height
        };
        var phdwp = IntPtr.Zero;
        _explorerBrowserInterface.SetRect(ref phdwp, rect);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        if (_explorerBrowserInterface != null)
        {
            if (_adviseCookie != 0)
            {
                _explorerBrowserInterface.Unadvise(_adviseCookie);
                _adviseCookie = 0;
            }

            // ReSharper disable once SuspiciousTypeConversion.Global
            (_explorerBrowserInterface as IObjectWithSite)?.SetSite(null);

            _explorerBrowserInterface.Destroy();
            ReleaseCom(_explorerBrowserInterface);
            _explorerBrowserInterface = null;
        }

        if (_hwnd != IntPtr.Zero)
        {
            DestroyWindow(_hwnd);
            _hwnd = IntPtr.Zero;
        }
    }

    private readonly Stack<string> _backStack = new();
    private readonly Stack<string> _forwardStack = new();
    private bool _isHistoryNavigation;

    public bool CanGoBack => _backStack.Count > 0;
    public bool CanGoForward => _forwardStack.Count > 0;

    public string PreviousPath => _backStack.TryPeek(out var path) ? path : null;
    public string NextPath => _forwardStack.TryPeek(out var path) ? path : null;

    public bool NavigateBack()
    {
        if (_backStack.Count == 0)
            return false;

        var prevPath = _backStack.Pop();
        _forwardStack.Push(CurrentFolderPath);

        _isHistoryNavigation = true;
        var target = Path.IsPathRooted(prevPath) ? prevPath : "shell:MyComputerFolder";
        if (NavigateTo(target)) 
            return true;

        _isHistoryNavigation = false;
        return false;

    }

    public bool NavigateForward()
    {
        if (_forwardStack.Count == 0)
            return false;

        var nextPath = _forwardStack.Pop();
        _backStack.Push(CurrentFolderPath);

        _isHistoryNavigation = true;
        var target = Path.IsPathRooted(nextPath) ? nextPath : "shell:MyComputerFolder";
        if (NavigateTo(target)) 
            return true;

        _isHistoryNavigation = false;
        return false;
    }

    public bool NavigateTo(string path)
    {
        if (!IsExplorerReady || string.IsNullOrWhiteSpace(path)) 
            return false;

        var hr = SHParseDisplayName(path, IntPtr.Zero, out var pidl, 0, out _);
        if (hr != 0 || pidl == IntPtr.Zero)
            return false;

        try
        {
            _explorerBrowserInterface.BrowseToIDList(pidl, 0x0000);
            return true;
        }
        catch (COMException)
        {
            return false;
        }
        finally
        {
            Marshal.FreeCoTaskMem(pidl);
        }
    }
    
    public void FocusView()
    {
        if (_hwnd != IntPtr.Zero)
        {
            SetFocus(_hwnd);
        }
    }

    public void CancelSelection()
    {
        if (!IsExplorerReady) return;

        IShellView view = null;
        try
        {
            _explorerBrowserInterface.GetCurrentView(in IID_IShellView, out view);

            if (view == null) 
                return;

            view.SelectItem(IntPtr.Zero, 0);
            SelectedPath = string.Empty;
        }
        finally
        {
            ReleaseCom(view);
        }
    }

    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set
        {
            var normalized = value?.Trim() ?? string.Empty;
            if (_searchText == normalized)
                return;

            _searchText = normalized;

            if (IsExplorerReady)
                RefreshView();
        }
    }

    public void RefreshView()
    {
        if (!IsExplorerReady) return;

        IShellView view = null;
        try
        {
            _explorerBrowserInterface.GetCurrentView(in IID_IShellView, out view);
            view?.Refresh();
        }
        finally
        {
            ReleaseCom(view);
        }
    }

    public void RefreshCurrentFolder()
    {
        var folderView = GetFolderView2();
        if (folderView is null) return;

        try
        {
            if (folderView.GetFolder(in IID_IShellItem, out var folderObj) != 0 || folderObj is null) 
                return;

            try
            {
                // SBSP_SAMEBROWSER reloads the current folder and re-queries GetPaneState
                _explorerBrowserInterface.BrowseToObject(folderObj, SBSP_SAMEBROWSER);
            }
            finally
            {
                ReleaseCom(folderObj);
            }

        }
        finally
        {
            // ReSharper disable once SuspiciousTypeConversion.Global
            ReleaseCom(folderView);
        }
    }


    public string SelectedPath { get; private set; } = string.Empty;
    public bool IsItemSelected => !string.IsNullOrEmpty(SelectedPath);

    public string CurrentFolderPath { get; private set; } = string.Empty;

    public event Action<string> FileSubmitted;

    internal void NotifyFileSubmitted(string path)
    {
        SelectedPath = path;
        FileSubmitted?.Invoke(path);
    }

    public bool IsSelectedItemFolder { get; private set; }
    public event Action<string, bool> SelectionChanged;

    internal void NotifySelectionChanged(string path, bool isFolder)
    {
        if (SelectedPath == path && IsSelectedItemFolder == isFolder)
            return;

        SelectedPath = path;
        IsSelectedItemFolder = isFolder;
        SelectionChanged?.Invoke(path, isFolder);
    }

    private string _pendingSelectPath;

    public void SelectItemAfterNavigation(string fullPath)
    {
        _pendingSelectPath = fullPath;
    }

    public void SelectItem(string fullPath)
    {
        if (!IsExplorerReady || string.IsNullOrWhiteSpace(fullPath))
            return;

        if (SHParseDisplayName(fullPath, IntPtr.Zero, out var fullPidl, 0, out _) != 0 || fullPidl == IntPtr.Zero)
            return;

        IShellView view = null;
        try
        {
            // We extract the single-level relative PIDL of the file itself (there is no need to free `childPidl` separately).
            var childPidl = ILFindLastID(fullPidl);
            if (childPidl == IntPtr.Zero)
                return;

            // Get the current IShellView and select the item, scrolling it into view.
            if (_explorerBrowserInterface.GetCurrentView(in IID_IShellView, out view) == 0 && view != null)
                view.SelectItem(childPidl, (uint)(SVSI.SELECT | SVSI.DESELECTOTHERS | SVSI.FOCUSED | SVSI.ENSUREVISIBLE));
        }
        finally
        {
            ReleaseCom(view);
            Marshal.FreeCoTaskMem(fullPidl);
        }
    }

    private IShellView GetShellView() =>
        _explorerBrowserInterface.GetCurrentView(in IID_IShellView, out var view) == 0 ? view : null;

    private IFolderView2 GetFolderView2()
    {
        var sw = GetShellView();
        switch (sw)
        {
            case null:
                return null;
            // ReSharper disable once SuspiciousTypeConversion.Global
            case IFolderView2 ifv2:
                return ifv2;
            default:
                ReleaseCom(sw);
                return null;
        }
    }

    public void CreateNewFolder() => ExecuteShellVerb("NewFolder", background: true, focusView: true);
    public void PasteSelectedItem() => ExecuteShellVerb("paste", background: true, focusView: true);
    public void CutSelectedItem() => ExecuteShellVerb("cut", background: false, focusView: true);
    public void CopySelectedItem() => ExecuteShellVerb("copy", background: false, focusView: true);
    public void DeleteSelectedItem() => ExecuteShellVerb("delete", background: false, focusView: true);

    private void ExecuteShellVerb(string verb, bool background, bool focusView)
    {
        var shellView = GetShellView();
        if (shellView is null) return;

        try
        {
            if (focusView)
                shellView.UIActivate(SVUIA_ACTIVATE_FOCUS);

            var flags = background ? ShellViewGetItemObject.Background : ShellViewGetItemObject.Selection;
            // ReSharper disable SuspiciousTypeConversion.Global
            if (shellView.GetItemObject(flags, in IID_IContextMenu, out var obj) != 0 || obj is not IContextMenu cm) 
                return;

            try
            {
                // ReSharper disable SuspiciousTypeConversion.Global
                var site = cm as IObjectWithSite;
                site?.SetSite(shellView as IUnknown);
                // ReSharper restore SuspiciousTypeConversion.Global
                try
                {
                    InvokeVerb(cm, verb);
                }
                finally
                {
                    site?.SetSite(null);
                }
            }
            finally
            {
                ReleaseCom(cm);
            }
        }
        finally
        {
            ReleaseCom(shellView);
        }
    }
    
    public void RenameSelectedItem()
    {
        var folderView = GetFolderView2();
        if (folderView is null) return;

        try
        {
            folderView.DoRename();
        }
        finally
        {
            ReleaseCom(folderView);
        }
    }

    private void InvokeVerb(IContextMenu cm, string verb)
    {
        var hMenu = CreatePopupMenu();
        try
        {
            cm.QueryContextMenu(hMenu, 0, 1, 0x7FFF, CMF_NORMAL | CMF_OPTIMIZEFORINVOKE);

            var verbPtr = Marshal.StringToHGlobalAnsi(verb);
            try
            {
                var info = new CMINVOKECOMMANDINFO
                {
                    cbSize = Marshal.SizeOf<CMINVOKECOMMANDINFO>(),
                    fMask = CMIC_MASK_FLAG_NO_UI,
                    hwnd = Handle,
                    lpVerb = verbPtr,
                    nShow = SW_NORMAL
                };
                cm.InvokeCommand(in info);
            }
            finally
            {
                Marshal.FreeHGlobal(verbPtr);
            }
        }
        finally
        {
            DestroyMenu(hMenu);
        }
    }

    public string GetViewMode()
    {
        var folderView = GetFolderView2();
        if (folderView is null) return "Details";

        try
        {
            folderView.GetViewModeAndIconSize(out var viewMode, out var iconSize);

            // FOLDERVIEWMODE: 1 = Icon, 3 = List, 4 = Details, 6 = Tile
            return viewMode switch
            {
                1 when iconSize >= 128 => "ExtraLarge",
                1 when iconSize >= 64 => "Large",
                1 when iconSize >= 32 => "Medium",
                1 => "Small",
                3 => "List",
                4 => "Details",
                6 => "Tiles",
                _ => "Details"
            };
        }
        finally
        {
            ReleaseCom(folderView);
        }
    }


    public void SetViewMode(string mode)
    {
        var ifv2 = GetFolderView2();
        if (ifv2 is null) return;

        try
        {
            var (viewMode, iconSize) = mode switch
            {
                "ExtraLarge" => (1u, 256),
                "Large" => (1u, 96),
                "Medium" => (1u, 48),
                "Small" => (1u, 16),
                "List" => (3u, 16),
                "Details" => (4u, 16),
                "Tiles" => (6u, 48),
                _ => (4u, 16)
            };
            ifv2.SetViewModeAndIconSize(viewMode, iconSize);
        }
        finally
        {
            ReleaseCom(ifv2);
        }
    }

    public ExprorerBrowserHostCommandStates GetCommandStates()
    {
        var folderView = GetFolderView2();
        if (folderView is null)
            return default;

        try
        {
            var isFileSystemFolder = false;
            // ReSharper disable once SuspiciousTypeConversion.Global
            if (folderView.GetFolder(in IID_IShellItem, out var folderObj) == 0 && folderObj is IShellItem folderItem)
            {
                try
                {
                    folderItem.GetAttributes(ShellFolderGetAttributesOf.FileSystem | ShellFolderGetAttributesOf.Storage,
                        out var attrs);
                    isFileSystemFolder = ((uint)attrs & 0x40000008u) != 0;
                }
                finally
                {
                    ReleaseCom(folderItem);
                }
            }

            // Count the number of selected elements
            folderView.ItemCount(SVGIO_SELECTION, out var selectedCount);

            // Checking for the presence of files in the clipboard
            var hasClipboardFiles = isFileSystemFolder && IsClipboardFormatAvailable(CF_HDROP);

            return new ExprorerBrowserHostCommandStates(
                CanCreateFolder: isFileSystemFolder,
                CanPaste: hasClipboardFiles,
                CanCutOrDelete: isFileSystemFolder && selectedCount > 0, 
                CanCopy: selectedCount > 0, // Copying is possible even from virtual folders/archives
                CanRename: isFileSystemFolder && selectedCount == 1); // Renaming is possible only for a single item
        }
        finally
        {
            ReleaseCom(folderView);
        }
    }

    public unsafe void SetSort(PropertyKey key, bool ascending)
    {
        if (_explorerBrowserInterface is null) 
            return;

        var folderView2 = GetFolderView2();
        try
        {
            var col = new SORTCOLUMN { propkey = key, direction = ascending ? 1 : -1 };
            folderView2.SetSortColumns((IntPtr)(&col), 1);
        }
        finally
        {
            ReleaseCom(folderView2);
        }
    }

    public unsafe (PropertyKey Key, bool Ascending) GetCurrentSort()
    {
        if (_explorerBrowserInterface is null)
            return (ShellSortKeys.Name, true);

        var folderView2 = GetFolderView2();
        try
        {
            SORTCOLUMN col = default;
            return folderView2.GetSortColumns((IntPtr)(&col), 1) == 0
                ? (col.propkey, col.direction >= 0) : (ShellSortKeys.Name, true);
        }
        finally
        {
            ReleaseCom(folderView2);
        }
    }

}
