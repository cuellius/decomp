using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

#nullable enable

namespace Decomp.Windows.Controls;

internal static partial class ShellFileInfoHelper
{
    // ReSharper disable InconsistentNaming
    private const uint SHGFI_ICON = 0x000000100;
    private const uint SHGFI_TYPENAME = 0x000000400;
    private const uint SHGFI_LARGEICON = 0x000000000;
    private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
    private const uint SHGFI_SYSICONINDEX = 0x000004000;
    private const uint FILE_ATTRIBUTE_DIRECTORY = 0x00000010;
    private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

    //private const int SHIL_EXTRALARGE = 0x02; // 48x48
    private const int SHIL_JUMBO = 0x04;      // 256x256
    private const uint ILD_TRANSPARENT = 0x00000001;
    private const uint ILD_IMAGE = 0x00000020;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        public fixed char wcsDisplayName[260];
        public fixed char wcsTypeName[80];

        public string szTypeName
        {
            get
            {
                fixed (char* ptr = wcsTypeName)
                    return new string(ptr);
            }
        }
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16, EntryPoint = "SHGetFileInfoW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr SHGetFileInfo(
        string pszPath,
        uint dwFileAttributes,
        ref SHFILEINFO psfi,
        uint cbSizeFileInfo,
        uint uFlags);

    [GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
    [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal partial interface IImageList
    {
        // We only need the 10th method in the vtable (GetIcon); the first 9 are defined as placeholders
        void Add();
        void ReplaceIcon();
        void SetOverlayImage();
        void Replace();
        void AddMasked();
        void Draw();
        void Remove();
        [PreserveSig]
        int GetIcon(int i, uint flags, out IntPtr picon);
    }

    private static readonly Guid IID_IImageList = new("46EB5926-582E-4017-9FDF-E8998DAA0950");

    [LibraryImport("shell32.dll", EntryPoint = "#727")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int SHGetImageList(int iImageList, in Guid riid, out IImageList? ppv);

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(IntPtr hIcon);
    // ReSharper restore InconsistentNaming

    public static (ImageSource? Icon, string TypeName) GetFileInfo(string path, bool isDirectory)
    {
        var shinfo = new SHFILEINFO();
        uint flags = SHGFI_ICON | SHGFI_LARGEICON | SHGFI_TYPENAME,
             attrs = isDirectory ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL;

        // If the path points to an actual object on the disk, do not use the SHGFI_USEFILEATTRIBUTES flag —
        // this allows Windows to retrieve the specific icon for an .exe or .ico file, or a custom folder icon defined in desktop.ini!
        if (!Path.Exists(path))
            flags |= SHGFI_USEFILEATTRIBUTES;

        var res = SHGetFileInfo(path, attrs, ref shinfo, (uint)Marshal.SizeOf<SHFILEINFO>(), flags);
        if (res == IntPtr.Zero)
            return (null, string.Empty);

        try
        {
            ImageSource? iconSource = null;
            if (shinfo.hIcon == IntPtr.Zero) 
                return (iconSource, shinfo.szTypeName);
            iconSource = Imaging.CreateBitmapSourceFromHIcon(shinfo.hIcon, Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            iconSource.Freeze(); // Detach from the thread and speed up rendering

            return (iconSource, shinfo.szTypeName);
        }
        finally
        {
            if (shinfo.hIcon != IntPtr.Zero)
                DestroyIcon(shinfo.hIcon);
        }
    }

    public static (ImageSource? Icon, string TypeName) GetJumboFileInfo(string path, bool isDirectory)
    {
        var shinfo = new SHFILEINFO();
        uint flags = SHGFI_SYSICONINDEX | SHGFI_TYPENAME, 
             attrs = isDirectory ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL;

        if (!Path.Exists(path))
            flags |= SHGFI_USEFILEATTRIBUTES;

        var res = SHGetFileInfo(path, attrs, ref shinfo, (uint)Marshal.SizeOf<SHFILEINFO>(), flags);
        if (res == IntPtr.Zero)
            return (null, string.Empty);

        if (SHGetImageList(SHIL_JUMBO, in IID_IImageList, out var imageList) != 0 || imageList is null)
            return (null, shinfo.szTypeName);

        var hIcon = IntPtr.Zero;
        try
        {
            imageList.GetIcon(shinfo.iIcon, ILD_TRANSPARENT | ILD_IMAGE, out hIcon);
            if (hIcon == IntPtr.Zero)
                return (null, shinfo.szTypeName);

            var iconSource = Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            iconSource.Freeze();

            return (iconSource, shinfo.szTypeName);
        }
        finally
        {
            if (hIcon != IntPtr.Zero)
                DestroyIcon(hIcon);
            // ReSharper disable once SuspiciousTypeConversion.Global
            ((object)imageList as ComObject)?.FinalRelease();
        }
    }

    // ReSharper disable once StringLiteralTypo
    [LibraryImport("Shlwapi.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int StrFormatByteSizeEx(ulong ull, uint flags, char* pszBuf, int cchBuf);

    public static unsafe string FormatFileSize(long bytes)
    {
        if (bytes < 0) return "\u2014"; // em dash
        var buffer = stackalloc char[32];
        return StrFormatByteSizeEx((ulong)bytes, 0x0001, buffer, 32) == 0
            ? new string(buffer).TrimEnd('\0') : $"{bytes:N0} B";
    }
}
