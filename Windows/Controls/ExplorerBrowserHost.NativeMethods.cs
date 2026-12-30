using System;
using System.Runtime.InteropServices;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserHost
{
    // ReSharper disable InconsistentNaming
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16, EntryPoint = "CreateWindowExW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr CreateWindowEx(int dwExStyle, string lpClassName, string lpWindowName,
        int dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    // ReSharper disable once StringLiteralTypo
    [LibraryImport("uxtheme.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int SHParseDisplayName(string pszName, IntPtr pbc, out IntPtr ppidl, uint sfgaoIn, out uint psfgaoOut);

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int SHGetNameFromIDList(IntPtr pidl, uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr SetFocus(IntPtr hWnd);

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int SHCreateItemWithParent(IntPtr pidlParent, IShellFolder psfParent,
        IntPtr pidl, in Guid riid, out IShellItem ppvItem);

    [LibraryImport("shell32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr ILFindLastID(IntPtr pidl);

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyWindow(IntPtr hwnd);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr CreatePopupMenu();

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyMenu(IntPtr hMenu);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsClipboardFormatAvailable(uint format);

    // ReSharper restore InconsistentNaming

    // ReSharper disable InconsistentNaming
#pragma warning disable CA2217
#pragma warning disable CA1707
#pragma warning disable CA1712
#pragma warning disable CA1008
    [Flags]
    public enum SVSI : uint
    {
        DESELECT = 0x00000000,
        SELECT = 0x00000001,
        EDIT = 0x00000003,
        DESELECTOTHERS = 0x00000004,
        ENSUREVISIBLE = 0x00000008, // Scroll the list so that the item becomes visible
        FOCUSED = 0x00000010, // Set the frame focus to the element
        TRANSLATEPT = 0x00000020,
        SELECTIONMARK = 0x00000040,
        POSITIONITEM = 0x00000080,
        CHECK = 0x00000100,
        CHECK2 = 0x00000200,
        KEYBOARDSELECT = 0x00000401,
        NOTAKEFOCUS = 0x40000000
    }
#pragma warning restore CA1008
#pragma warning restore CA1712
#pragma warning restore CA1707
#pragma warning restore CA2217

    [StructLayout(LayoutKind.Sequential)]
    internal struct CMINVOKECOMMANDINFO
    {
        public int cbSize;
        public uint fMask;
        public IntPtr hwnd;
        public IntPtr lpVerb;
        public IntPtr lpParameters;
        public IntPtr lpDirectory;
        public int nShow;
        public uint dwHotKey;
        public IntPtr hIcon;
    }

    private const int WS_CHILD = 0x40000000;
    private const int WS_VISIBLE = 0x10000000;
    private const int WS_CLIPCHILDREN = 0x02000000;

    private const int S_OK = 0;
    private const int S_FALSE = 1;

    private const int E_NOINTERFACE = unchecked((int)0x80004002);

    private const uint SIGDN_FILESYSPATH = 0x80058000;
    private const uint SIGDN_NORMALDISPLAY = 0x00000000;

    private const uint SVGIO_SELECTION = 0x00000001;

    private const uint CF_HDROP = 15;

    private const uint SVUIA_ACTIVATE_FOCUS = 1;

    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private const uint SBSP_SAMEBROWSER = 0x8000;

    private const uint CMF_NORMAL = 0x00000000;
    private const uint CMF_OPTIMIZEFORINVOKE = 0x00020000;

    private const uint CMIC_MASK_FLAG_NO_UI = 0x00000400;

    private const int SW_NORMAL = 1;

    private static readonly Guid SID_SExplorerBrowserFrame = new("000214F1-0000-0000-C000-000000000046");
    private static readonly Guid SID_ExplorerPaneVisibility = new("E07010EC-BC17-44C0-97B0-46C7C95B9EDC");
    private static readonly Guid EP_Commands = new("D9745868-CA5F-4A76-91CD-F5A129FBB076"); // The entire top panel (Organize + New folder)
    private static readonly Guid EP_Commands_Organize = new("72E81700-E3EC-4660-BF24-3C3B7B648806"); // Menu Organize
    private static readonly Guid EP_Commands_View = new("21F7C32D-EEAA-439B-BB51-37B96FD6A943"); // View buttons on the right
    
    //private static readonly Guid EP_DetailsPane = new("43abf98b-89b8-472d-b9ce-e69b8229f019");
    //private static readonly Guid EP_PreviewPane = new("893c63d1-45c8-4d17-be19-223be71be365");

    private static readonly Guid IID_IShellItemArray = new("B63EA76D-1F85-456F-A19C-48159EFA858B");
    private static readonly Guid IID_ICommDlgBrowser = new("000214F1-0000-0000-C000-000000000046");
    private static readonly Guid IID_IExplorerPaneVisibility = new("E07010EC-BC17-44C0-97B0-46C7C95B9EDC");
    private static readonly Guid IID_IShellItem = new("43826D1E-E718-42EE-BC55-A1E261C37BFE");
    private static readonly Guid IID_IShellView = new("000214E3-0000-0000-C000-000000000046");
    private static readonly Guid IID_IShellFolder = new("000214E6-0000-0000-C000-000000000046");
    //private static readonly Guid IID_IFolderView2 = new("1AF3A467-214F-4298-908E-06B03E0B39F9");
    private static readonly Guid IID_IContextMenu = new("000214E4-0000-0000-C000-000000000046");

    private const uint CLSCTX_INPROC_SERVER = 0x1;

    private static readonly Guid CLSID_ExplorerBrowser = new("71f96385-ddd6-48d3-a0c1-ae06e8b055fb");
    private static readonly Guid IID_IExplorerBrowser = new("dfd3b6b5-c10c-4be9-85f6-a66969f402f6");

    [LibraryImport("ole32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int CoCreateInstance(in Guid rclsid, IntPtr pUnkOuter, uint dwClsContext,
        in Guid riid, out IExplorerBrowser ppv);

    [StructLayout(LayoutKind.Sequential)]
    internal struct SORTCOLUMN
    {
        public PropertyKey propkey;
        public int direction; // 1 = Ascending, -1 = Descending
    }

    // ReSharper restore InconsistentNaming

#pragma warning disable CA1034
    [StructLayout(LayoutKind.Sequential)]
    public struct NativeRect : IEquatable<NativeRect>
    {
        public int Left { get; set; }
        public int Top { get; set; }
        public int Right { get; set; }
        public int Bottom { get; set; }

        public override bool Equals(object obj) => obj is NativeRect r && Left == r.Left && Top == r.Top &&
                                                   Right == r.Right && Bottom == r.Bottom;
        public bool Equals(NativeRect r) => Left == r.Left && Top == r.Top && Right == r.Right && Bottom == r.Bottom;

        public override int GetHashCode() => HashCode.Combine(Left, Top, Right, Bottom);

        public static bool operator ==(NativeRect left, NativeRect right) => left.Equals(right);
        public static bool operator !=(NativeRect left, NativeRect right) => !(left == right);
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct NativePoint(int x, int y) : IEquatable<NativePoint>
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;

        public override bool Equals(object obj) => obj is NativePoint point && X == point.X && Y == point.Y;
        public bool Equals(NativePoint other) => X == other.X && Y == other.Y;

        public override int GetHashCode() => HashCode.Combine(X, Y);

        public static bool operator ==(NativePoint left, NativePoint right) => left.Equals(right);
        public static bool operator !=(NativePoint left, NativePoint right) => !(left == right);
    }
#pragma warning restore CA1034

}
