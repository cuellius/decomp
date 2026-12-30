using System;
using System.Runtime.InteropServices.Marshalling;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserHost
{
    [GeneratedComClass]
    private sealed partial class CommDlgBrowserProvider : IUnknown, ICommDlgBrowser
    {
        public ExplorerBrowserHost Owner;

        public int OnDefaultCommand(IShellView shellView)
        {
            if (shellView == null)
                return S_FALSE;

            IShellItemArray itemArray = null;
            IShellItem item = null;

            try
            {
                if (shellView.GetItemObject(ShellViewGetItemObject.Selection, in IID_IShellItemArray, out var arrayObj) <
                    0 || arrayObj == null)
                    return S_FALSE;

                // ReSharper disable once SuspiciousTypeConversion.Global
                itemArray = arrayObj as IShellItemArray;
                if (itemArray == null)
                {
                    ReleaseCom(arrayObj); 
                    return S_FALSE;
                }

                if (itemArray.GetCount(out var count) < 0 || count == 0 || itemArray.GetItemAt(0, out item) < 0 ||
                    item == null ||
                    item.GetAttributes(ShellFolderGetAttributesOf.Folder | ShellFolderGetAttributesOf.Stream,
                        out var attrs) < 0 ||
                    attrs.HasFlag(ShellFolderGetAttributesOf.Link))
                    return S_FALSE;

                var isFolder = attrs.HasFlag(ShellFolderGetAttributesOf.Folder) &&
                               !attrs.HasFlag(ShellFolderGetAttributesOf.Stream);
                if (isFolder)
                    return S_FALSE;

                if (item.GetDisplayName(SIGDN_FILESYSPATH, out var filePath) == 0 && !string.IsNullOrEmpty(filePath))
                    Owner.NotifyFileSubmitted(filePath);

                return S_OK;
            }
            finally
            {
                ReleaseCom(item);
                ReleaseCom(itemArray);
            }
        }

        public int OnStateChange(IShellView shellView, CommDlgBrowserStateChange uChange)
        {
            if (uChange != CommDlgBrowserStateChange.SelectionChange || shellView == null)
                return S_OK;

            IShellItemArray itemArray = null;
            IShellItem item = null;

            try
            {
                if (shellView.GetItemObject(ShellViewGetItemObject.Selection, in IID_IShellItemArray, 
                        out var arrayObj) < 0 || arrayObj == null)
                {
                    Owner.NotifySelectionChanged(string.Empty, false);
                    return S_OK;
                }

                // ReSharper disable once SuspiciousTypeConversion.Global
                itemArray = arrayObj as IShellItemArray;
                if (itemArray == null)
                {
                    ReleaseCom(arrayObj);
                    Owner.NotifySelectionChanged(string.Empty, false);
                    return S_OK;
                }

                if (itemArray.GetCount(out var count) < 0 || count == 0)
                {
                    Owner.NotifySelectionChanged(string.Empty, false);
                    return S_OK;
                }

                if (itemArray.GetItemAt(0, out item) < 0 || item == null)
                    return S_OK;

                // Checking whether it is a folder or a file
                var isFolder = false;
                if (item.GetAttributes(ShellFolderGetAttributesOf.Folder | ShellFolderGetAttributesOf.Stream,
                        out var attrs) >= 0)
                    isFolder = attrs.HasFlag(ShellFolderGetAttributesOf.Folder) &&
                               !attrs.HasFlag(ShellFolderGetAttributesOf.Stream);

                if (item.GetDisplayName(SIGDN_FILESYSPATH, out var path) != 0)
                    item.GetDisplayName(SIGDN_NORMALDISPLAY, out path);

                Owner.NotifySelectionChanged(path ?? string.Empty, isFolder);
            }
            finally
            {
                ReleaseCom(item);
                ReleaseCom(itemArray);
            }

            return S_OK;
        }

        public int IncludeObject(IShellView viewObj, IntPtr pidl)
        {
            if (viewObj == null || pidl == IntPtr.Zero)
                return S_OK;

            IShellFolder folder = null;

            try
            {
                // ReSharper disable once SuspiciousTypeConversion.Global
                if (viewObj is not IFolderView folderView || 
                    folderView.GetFolder(in IID_IShellFolder, out var folderObj) < 0 || folderObj == null)
                    return S_OK;

                // ReSharper disable once SuspiciousTypeConversion.Global
                folder = folderObj as IShellFolder;
                if (folder == null)
                {
                    ReleaseCom(folderObj);
                    return S_OK;
                }

                var attrs = ShellFolderGetAttributesOf.Folder | ShellFolderGetAttributesOf.Stream |
                            ShellFolderGetAttributesOf.FileSystem;
                if (folder.GetAttributesOf(1, in pidl, ref attrs) < 0)
                    return S_OK;

                var isFolder = attrs.HasFlag(ShellFolderGetAttributesOf.Folder) &&
                               !attrs.HasFlag(ShellFolderGetAttributesOf.Stream);
                if (!isFolder && !Owner.IncludeFiles)
                    return S_FALSE;

                // Reactive filter based on the search string
                var search = Owner.SearchText;
                if (string.IsNullOrEmpty(search) ||
                    SHCreateItemWithParent(IntPtr.Zero, folder, pidl, in IID_IShellItem, out var item) != 0 ||
                    item == null)
                    return S_OK;

                try
                {
                    if (item.GetDisplayName(SIGDN_NORMALDISPLAY, out var itemName) == 0 &&
                        !string.IsNullOrEmpty(itemName))
                    {
                        if (!itemName.Contains(search, StringComparison.OrdinalIgnoreCase))
                            return S_FALSE;
                    }
                }
                finally
                {
                    ReleaseCom(item);
                }

                return S_OK;
            }
            finally
            {
                ReleaseCom(folder);
            }
        }
    }
}
