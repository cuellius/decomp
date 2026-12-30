using System;
using System.Runtime.InteropServices.Marshalling;

namespace Decomp.Windows.Controls;

public partial class ExplorerBrowserHost
{
    [GeneratedComClass]
    private sealed partial class ExplorerPaneVisibilityProvider : IUnknown, IExplorerPaneVisibility
    {
        public ExplorerBrowserHost Owner;

        public int GetPaneState(in Guid ep, out ExplorerPaneState peps)
        {
            // hide the top command bar
            if (ep == EP_Commands || ep == EP_Commands_Organize || ep == EP_Commands_View)
            {
                peps = ExplorerPaneState.DefaultOff; 
                return S_OK;
            }

            // leave the rest, such as the navigation tree, at their default settings
            peps = ExplorerPaneState.DoNotCare; 
            return S_OK;
        }
    }
}
