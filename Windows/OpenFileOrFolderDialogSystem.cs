using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace Decomp.Windows;

public sealed class OpenFileOrFolderDialogSystem : CommonDialog, IFileOrFolderDialog
{
    public string Title { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public bool AcceptFiles { get; set; }
    public bool ShowNewFolderButton { get; set; }

    public string ResultPath => Path;
    
    public override void Reset()
    {
        Path = "";
        Title = "";
        AcceptFiles = true;
        ShowNewFolderButton = true;
    }

    protected override bool RunDialog(IntPtr hwndOwner)
    {
        var owner = hwndOwner != IntPtr.Zero ? HwndSource.FromHwnd(hwndOwner)?.RootVisual as Window : null;
        var initialDir = Directory.Exists(Path) ? Path : System.IO.Path.GetDirectoryName(Path);

        if (!AcceptFiles)
        {
            var folderDialog = new OpenFolderDialog
            {
                Title = Title,
                InitialDirectory = Directory.Exists(initialDir) ? initialDir : null
            };

            var result = owner is not null ? folderDialog.ShowDialog(owner) : folderDialog.ShowDialog();

            if (result != true)
                return false;

            Path = folderDialog.FolderName;
        }
        else
        {
            var fileDialog = new OpenFileDialog
            {
                Title = Title,
                InitialDirectory = Directory.Exists(initialDir) ? initialDir : null,
                Filter = "All files (*.*)|*.*",
                CheckFileExists = false,
                CheckPathExists = true,
                ValidateNames = false,
                FileName = "[Select Folder or File]"
            };

            var result = owner is not null ? fileDialog.ShowDialog(owner) : fileDialog.ShowDialog();

            if (result != true)
                return false;

            var selected = fileDialog.FileName;
            Path = File.Exists(selected) ? selected : System.IO.Path.GetDirectoryName(selected) ?? selected;
        }

        return true;
    }
}