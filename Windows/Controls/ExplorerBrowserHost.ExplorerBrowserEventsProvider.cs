using System;
using System.Runtime.InteropServices.Marshalling;
using System.Windows.Threading;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserHost
{
    [GeneratedComClass]
    private sealed partial class ExplorerBrowserEventsProvider : IExplorerBrowserEvents
    {
        public ExplorerBrowserHost Owner;

        public int OnNavigationPending(IntPtr pidlFolder) => S_OK;
        public int OnViewCreated(IntPtr psv) => S_OK;
        public int OnNavigationFailed(IntPtr pidlFolder) => S_OK;

        public int OnNavigationComplete(IntPtr pidlFolder)
        {
            Owner._searchText = string.Empty;
            Owner.NotifySelectionChanged(string.Empty, false);

            var newPath = string.Empty;

            if (pidlFolder != IntPtr.Zero)
            {
                if (SHGetNameFromIDList(pidlFolder, SIGDN_FILESYSPATH, out var path) != 0)
                    SHGetNameFromIDList(pidlFolder, SIGDN_NORMALDISPLAY, out path);
                newPath = path ?? string.Empty;
            }

            if (!Owner._isHistoryNavigation && !string.IsNullOrEmpty(Owner.CurrentFolderPath) &&
                !string.Equals(Owner.CurrentFolderPath, newPath, StringComparison.OrdinalIgnoreCase))
            {
                Owner._backStack.Push(Owner.CurrentFolderPath);
                Owner._forwardStack.Clear();
            }

            Owner._isHistoryNavigation = false;

            Owner.CurrentFolderPath = newPath;
            Owner.Navigated?.Invoke(Owner.CurrentFolderPath);

            // If a path to a specific file was provided when opening the dialog, select that file after the folder has loaded.
            // ReSharper disable once InvertIf
            if (!string.IsNullOrEmpty(Owner._pendingSelectPath))
            {
                var targetToSelect = Owner._pendingSelectPath;
                Owner._pendingSelectPath = null;
                // A short deferred call via the Dispatcher, allowing DefView time to finish populating its elements.
                Owner.Dispatcher.BeginInvoke(new Action(() => Owner.SelectItem(targetToSelect)),
                    DispatcherPriority.Background);
            }

            return S_OK;
        }
    }
}
