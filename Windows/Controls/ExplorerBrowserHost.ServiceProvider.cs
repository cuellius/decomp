using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserHost
{
    [GeneratedComClass]
    private sealed partial class ServiceProvider : IUnknown, IServiceProvider
    {
        public ExplorerBrowserHost Owner;

        private CommDlgBrowserProvider _commDlgBrowser;
        private ExplorerPaneVisibilityProvider _paneVisibility;

        private static readonly StrategyBasedComWrappers ComWrappers = new();

        public int QueryService(in Guid guidService, in Guid riid, out IntPtr ppvObject)
        {
            ppvObject = IntPtr.Zero;

            object target = null;
            if (guidService == SID_SExplorerBrowserFrame && riid == IID_ICommDlgBrowser)
                target = _commDlgBrowser ??= new CommDlgBrowserProvider { Owner = Owner };
            else if (guidService == SID_ExplorerPaneVisibility && riid == IID_IExplorerPaneVisibility)
                target = _paneVisibility ??= new ExplorerPaneVisibilityProvider { Owner = Owner };

            if (target is null)
                return E_NOINTERFACE;

            var unk = ComWrappers.GetOrCreateComInterfaceForObject(target, CreateComInterfaceFlags.None);
            try
            {
                return Marshal.QueryInterface(unk, in riid, out ppvObject);
            }
            finally
            {
                Marshal.Release(unk);
            }
        }
    }
}
