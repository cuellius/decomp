namespace Decomp.Windows;

public interface IFileOrFolderDialog
{
    string Title { get; set; }
    string Path { get; set; }
    bool AcceptFiles { get; set; }
    bool ShowNewFolderButton { get; set; }

    string ResultPath { get; }

    bool? ShowDialog();
}
