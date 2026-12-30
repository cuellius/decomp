using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserHost
{
    [GeneratedComInterface, Guid("00000000-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IUnknown;

    private static void ReleaseCom(object o) => (o as ComObject)?.FinalRelease();

    [GeneratedComInterface(Options = ComInterfaceOptions.ManagedObjectWrapper)]
    [Guid("6d5140c1-7436-11ce-8034-00aa006009fa"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IServiceProvider
    {
        [PreserveSig]
        int QueryService(in Guid guidService, in Guid riid, out IntPtr ppvObject);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ManagedObjectWrapper)]
    [Guid("361bbdc7-e6ee-4e13-be58-58e2240c810f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IExplorerBrowserEvents
    {
        [PreserveSig]
        int OnNavigationPending(IntPtr pidlFolder);

        [PreserveSig]
        int OnViewCreated(IntPtr psv);

        [PreserveSig]
        int OnNavigationComplete(IntPtr pidlFolder);

        [PreserveSig]
        int OnNavigationFailed(IntPtr pidlFolder);
    }

#pragma warning disable CA2217
#pragma warning disable CA1008
    [Flags]
    internal enum ExplorerPaneState
    {
        DoNotCare = 0x00000000,
        DefaultOn = 0x00000001,
        DefaultOff = 0x00000002,
        StateMask = 0x0000ffff,
        InitialState = 0x00010000,
        Force = 0x00020000
    }
#pragma warning restore CA2217
#pragma warning restore CA1008

    internal enum ShellViewGetItemObject
    {
        Background = 0x00000000,
        Selection = 0x00000001,
        AllView = 0x00000002,
        Checked = 0x00000003,
        TypeMask = 0x0000000F,
        ViewOrderFlag = unchecked((int)0x80000000)
    }

#pragma warning disable CA2217 // CA2217: Do not mark enums with FlagsAttribute
    [Flags]
    public enum FolderOptions
    {
        AutoArrange = 0x00000001,
        AbbreviatedNames = 0x00000002,
        SnapToGrid = 0x00000004,
        OwnerData = 0x00000008,
        BestFitWindow = 0x00000010,
        Desktop = 0x00000020,
        SingleSelection = 0x00000040,
        NoSubfolders = 0x00000080,
        Transparent = 0x00000100,
        NoClientEdge = 0x00000200,
        NoScroll = 0x00000400,
        AlignLeft = 0x00000800,
        NoIcons = 0x00001000,
        ShowSelectionAlways = 0x00002000,
        NoVisible = 0x00004000,
        SingleClickActivate = 0x00008000,
        NoWebView = 0x00010000,
        HideFilenames = 0x00020000,
        CheckSelect = 0x00040000,
        NoEnumRefresh = 0x00080000,
        NoGrouping = 0x00100000,
        FullRowSelect = 0x00200000,
        NoFilters = 0x00400000,
        NoColumnHeaders = 0x00800000,
        NoHeaderInAllViews = 0x01000000,
        ExtendedTiles = 0x02000000,
        TriCheckSelect = 0x04000000,
        AutoCheckSelect = 0x08000000,
        NoBrowserViewState = 0x10000000,
        SubsetGroups = 0x20000000,
        UseSearchFolders = 0x40000000,
        AllowRightToLeftReading = unchecked((int)0x80000000)
    }
#pragma warning restore CA2217 // CA2217: Do not mark enums with FlagsAttribute

#pragma warning disable CA1069 // Enums should not have duplicate values
#pragma warning disable CA1008 // Enums should have zero value
    public enum FolderViewMode
    {
        Auto = -1,
        First = 1,
        Icon = 1,
        SmallIcon = 2,
        List = 3,
        Details = 4,
        Thumbnail = 5,
        Tile = 6,
        Thumbstrip = 7,
        Content = 8,
        Last = 8
    }
#pragma warning restore CA1008 // Enums should have zero value
#pragma warning restore CA1069 // Enums should not have duplicate values

#pragma warning disable CA1034
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct FolderSettings : IEquatable<FolderSettings>
    {
        public FolderViewMode ViewMode;
        public FolderOptions Options;

        public bool Equals(FolderSettings other) => ViewMode == other.ViewMode && Options == other.Options;
        public override bool Equals(object obj) => obj is FolderSettings other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)ViewMode, (int)Options);
        public static bool operator ==(FolderSettings left, FolderSettings right) => left.Equals(right);
        public static bool operator !=(FolderSettings left, FolderSettings right) => !left.Equals(right);
    }
#pragma warning restore CA1034

    [Flags]
    public enum ExplorerBrowserOptions
    {
        NavigateOnce = 0x00000001,
        ShowFrames = 0x00000002,
        AlwaysNavigate = 0x00000004,
        NoTravelLog = 0x00000008,
        NoWrapperWindow = 0x00000010,
        HtmlSharepointView = 0x00000020,
        NoBorder = 0x00000040,
        NoPersistViewState = 0x00000080,
    }

    internal enum CommDlgBrowserStateChange : uint
    {
        SetFocus = 0,
        KillFocus = 1,
        SelectionChange = 2,
        Rename = 3,
        StateChange = 4
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("DFD3B6B5-C10C-4BE9-85F6-A66969F402F6")]
    internal partial interface IExplorerBrowser
    {
        void Initialize(IntPtr hwndParent, in NativeRect prc, in FolderSettings pfs);

        void Destroy();

        void SetRect(ref IntPtr phdwp, NativeRect rcBrowser);

        void SetPropertyBag([MarshalAs(UnmanagedType.LPWStr)] string pszPropertyBag);

        void SetEmptyText([MarshalAs(UnmanagedType.LPWStr)] string pszEmptyText);

        [PreserveSig]
        int SetFolderSettings(FolderSettings pfs);

        [PreserveSig]
        int Advise(IExplorerBrowserEvents psbe, out uint pdwCookie);

        [PreserveSig]
        int Unadvise(uint dwCookie);

        void SetOptions(ExplorerBrowserOptions dwFlag);

        void GetOptions(out ExplorerBrowserOptions pdwFlag);

        // ReSharper disable once InconsistentNaming
        void BrowseToIDList(IntPtr pidl, uint uFlags);

        [PreserveSig]
        int BrowseToObject(IUnknown punk, uint uFlags);

        void FillFromObject(IntPtr punk, int dwFlags);

        void RemoveAll();

        [PreserveSig]
        int GetCurrentView(in Guid riid, out IShellView ppv);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IFolderView
    {
        [PreserveSig]
        int GetCurrentViewMode(out uint pViewMode);

        [PreserveSig]
        int SetCurrentViewMode(uint uViewMode);

        [PreserveSig]
        int GetFolder(in Guid riid, out IUnknown ppv);

        [PreserveSig]
        int Item(int iItemIndex, out IntPtr ppidl);

        [PreserveSig]
        int ItemCount(uint uFlags, out int pcItems);

        [PreserveSig]
        int Items(uint uFlags, in Guid riid, out IUnknown ppv);

        [PreserveSig]
        int GetSelectionMarkedItem(out int piItem);

        [PreserveSig]
        int GetFocusedItem(out int piItem);

        [PreserveSig]
        int GetItemPosition(IntPtr pidl, out NativePoint ppt);

        [PreserveSig]
        int GetSpacing(ref NativePoint ppt);

        [PreserveSig]
        int GetDefaultSpacing(out NativePoint ppt);

        [PreserveSig]
        int GetAutoArrange();

        [PreserveSig]
        int SelectItem(int iItem, uint dwFlags);

        [PreserveSig]
        int SelectAndPositionItems(uint cidl, IntPtr apidl, IntPtr apt, uint dwFlags);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("1af3a467-214f-4298-908e-06b03e0b39f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IFolderView2 : IFolderView
    {
        [PreserveSig] 
        int SetGroupBy(IntPtr key, [MarshalAs(UnmanagedType.Bool)] bool fAscending);
        
        [PreserveSig] 
        int GetGroupBy(IntPtr pkey, [MarshalAs(UnmanagedType.Bool)] out bool pfAscending);

        [PreserveSig] 
        int SetViewProperty(IntPtr pidl, IntPtr propkey, IntPtr propvar);
        
        [PreserveSig] 
        int GetViewProperty(IntPtr pidl, IntPtr propkey, IntPtr ppropvar);
        
        [PreserveSig] 
        int SetTileViewProperties(IntPtr pidl, [MarshalAs(UnmanagedType.LPWStr)] string pszPropList);
        
        [PreserveSig] 
        int SetExtendedTileViewProperties(IntPtr pidl, [MarshalAs(UnmanagedType.LPWStr)] string pszPropList);

        [PreserveSig] 
        int SetText(int iType, [MarshalAs(UnmanagedType.LPWStr)] string pwszText);

        [PreserveSig] 
        int SetCurrentFolderFlags(uint dwMask, uint dwFlags);

        [PreserveSig] 
        int GetCurrentFolderFlags(out uint pdwFlags);
        
        [PreserveSig] 
        int GetSortColumnCount(out int pcColumns);
        
        [PreserveSig] 
        int SetSortColumns(IntPtr rgSortColumns, int cColumns);

        [PreserveSig] 
        int GetSortColumns(IntPtr rgSortColumns, int cColumns);

        [PreserveSig] 
        int GetItem(int iItem, in Guid riid, out IntPtr ppv);

        [PreserveSig] 
        int GetVisibleItem(int iStart, [MarshalAs(UnmanagedType.Bool)] bool fPrevious, out int piItem);
            
        [PreserveSig] 
        int GetSelectedItem(int iStart, out int piItem);

        [PreserveSig] 
        int GetSelection([MarshalAs(UnmanagedType.Bool)] bool fNoneImpliesFolder, out IntPtr ppsia);

        [PreserveSig] 
        int GetSelectionState(IntPtr pidl, out uint pdwFlags);

        [PreserveSig] 
        int InvokeVerbOnSelection([MarshalAs(UnmanagedType.LPStr)] string pszVerb);

        [PreserveSig] 
        int SetViewModeAndIconSize(uint uViewMode, int iImageSize);

        [PreserveSig] 
        int GetViewModeAndIconSize(out int puViewMode, out int piImageSize);

        [PreserveSig] 
        int SetGroupSubsetCount(uint cVisibleRows);

        [PreserveSig] 
        int GetGroupSubsetCount(out uint pcVisibleRows);
        
        [PreserveSig] 
        int SetRedraw([MarshalAs(UnmanagedType.Bool)] bool fRedraw);

        [PreserveSig] 
        int IsMoveInSameFolder();
        
        [PreserveSig] 
        int DoRename();
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214e4-0000-0000-c000-000000000046")]
    internal partial interface IContextMenu
    {
        [PreserveSig]
        int QueryContextMenu(IntPtr hmenu, uint indexMenu, uint idCmdFirst, uint idCmdLast, uint uFlags);

        [PreserveSig]
        int InvokeCommand(in CMINVOKECOMMANDINFO pici);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IShellView
    {
        // IOleWindow
        [PreserveSig]
        int GetWindow(out IntPtr phwnd);

        [PreserveSig]
        int ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool fEnterMode);

        // IShellView
        [PreserveSig]
        int TranslateAccelerator(IntPtr pmsg);

        [PreserveSig]
        int EnableModeless([MarshalAs(UnmanagedType.Bool)] bool fEnable);

        [PreserveSig]
        // ReSharper disable once InconsistentNaming
        int UIActivate(uint uState);

        [PreserveSig]
        int Refresh();

        [PreserveSig]
        int CreateViewWindow(IntPtr psvPrevious, IntPtr pfs, IntPtr psb, IntPtr prcView, out IntPtr phWnd);

        [PreserveSig]
        int DestroyViewWindow();

        [PreserveSig]
        int GetCurrentInfo(out IntPtr pfs);

        [PreserveSig]
        int AddPropertySheetPages(uint dwReserved, IntPtr pfn, uint lparam);

        [PreserveSig]
        int SaveViewState();

        [PreserveSig]
        int SelectItem(IntPtr pidlItem, uint uFlags);

        [PreserveSig]
        int GetItemObject(ShellViewGetItemObject uItem, in Guid riid, out IUnknown ppv);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ManagedObjectWrapper)]
    [Guid("000214F1-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface ICommDlgBrowser
    {
        [PreserveSig]
        int OnDefaultCommand(IShellView ppshv);

        [PreserveSig]
        int OnStateChange(IShellView ppshv, CommDlgBrowserStateChange uChange);

        [PreserveSig]
        int IncludeObject(IShellView ppshv, IntPtr pidl);
    }

#pragma warning disable CA1069
    // ReSharper disable InconsistentNaming
    [Flags]
    internal enum ShellFolderGetAttributesOf : uint
    {
        CanCopy = 0x00000001,
        CanMove = 0x00000002,
        CanLink = 0x00000004,
        Storage = 0x00000008,
        CanRename = 0x00000010,
        CanDelete = 0x00000020,
        HasPropSheet = 0x00000040,
        DropTarget = 0x00000100,
        Encrypted = 0x00002000,
        IsSlow = 0x00004000,
        Ghosted = 0x00080000,
        Link = 0x00010000, // Shortcut (.lnk)
        Share = 0x00020000,
        Readonly = 0x00040000,
        Hidden = 0x00080000,
        FileSysAncestor = 0x10000000,
        Folder = 0x20000000, // Folder (including virtual folders and archives)
        FileSystem = 0x40000000, // Regular file or folder on disk
        HasSubfolder = 0x80000000,
        Stream = 0x00400000 // Stream (e.g., a file inside a ZIP archive)
    }
    // ReSharper restore InconsistentNaming
#pragma warning restore CA1069

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IShellFolder
    {
        [PreserveSig]
        int ParseDisplayName(IntPtr hwnd, IntPtr pbc, [MarshalAs(UnmanagedType.LPWStr)] string pszDisplayName,
            out uint pchEaten, out IntPtr ppidl, ref uint pdwAttributes);

        [PreserveSig]
        int EnumObjects(IntPtr hwnd, uint grfFlags, out IntPtr ppenumIdList);

        [PreserveSig]
        int BindToObject(IntPtr pidl, IntPtr pbc, in Guid riid, out IntPtr ppv);

        [PreserveSig]
        int BindToStorage(IntPtr pidl, IntPtr pbc, in Guid riid, out IntPtr ppv);

        [PreserveSig]
        int CompareIDs(IntPtr lParam, IntPtr pidl1, IntPtr pidl2);

        [PreserveSig]
        int CreateViewObject(IntPtr hwndOwner, in Guid riid, out IntPtr ppv);

        [PreserveSig]
        int GetAttributesOf(uint cidl, in IntPtr apidl, ref ShellFolderGetAttributesOf rgfInOut);

        [PreserveSig]
        int GetDisplayNameOf(IntPtr pidl, uint uFlags, IntPtr pName);

        [PreserveSig]
        int SetNameOf(IntPtr hwnd, IntPtr pidl, [MarshalAs(UnmanagedType.LPWStr)] string pszName, uint uFlags,
            out IntPtr ppidlOut);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("FC4801A3-2BA9-11CF-A229-00AA003D7352"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IObjectWithSite
    {
        [PreserveSig]
        int SetSite(IUnknown pUnkSite);

        [PreserveSig]
        int GetSite(in Guid riid, out IntPtr ppvSite);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IShellItemArray
    {
        [PreserveSig]
        int BindToHandler(IntPtr pbc, in Guid bhid, in Guid riid, out IntPtr ppvOut);

        [PreserveSig]
        int GetPropertyStore(int flags, in Guid riid, out IntPtr ppv);

        [PreserveSig]
        int GetPropertyDescriptionList(IntPtr keyType, in Guid riid, out IntPtr ppv);

        [PreserveSig]
        int GetAttributes(int attribFlags, ShellFolderGetAttributesOf sfgaoMask, out ShellFolderGetAttributesOf psfgaoAttribs);

        [PreserveSig]
        int GetCount(out uint pdwNumItems);

        [PreserveSig]
        int GetItemAt(uint dwIndex, out IShellItem ppsi);

        [PreserveSig]
        int EnumItems(out IntPtr ppenumShellItems);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IShellItem
    {
        [PreserveSig]
        int BindToHandler(IntPtr pbc, in Guid bhid, in Guid riid, out IntPtr ppv);

        [PreserveSig]
        int GetParent(out IShellItem ppsi);

        [PreserveSig]
        int GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);

        [PreserveSig]
        int GetAttributes(ShellFolderGetAttributesOf sfgaoMask, out ShellFolderGetAttributesOf psfgaoAttribs);

        [PreserveSig]
        int Compare(IShellItem psi, uint hint, out int piOrder);
    }

    [GeneratedComInterface(Options = ComInterfaceOptions.ManagedObjectWrapper)]
    [Guid("E07010EC-BC17-44C0-97B0-46C7C95B9EDC"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IExplorerPaneVisibility
    {
        [PreserveSig]
        int GetPaneState(in Guid ep, out ExplorerPaneState peps);
    }
}