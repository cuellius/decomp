namespace Decomp.Windows.Controls;

public readonly record struct ExprorerBrowserHostCommandStates(
    bool CanCreateFolder,
    bool CanPaste,
    bool CanCutOrDelete,
    bool CanCopy,
    bool CanRename);
