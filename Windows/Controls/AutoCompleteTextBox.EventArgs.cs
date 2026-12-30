using System;
using System.ComponentModel;

namespace Decomp.Windows.Controls;

public sealed class SuggestionChosenEventArgs(string chosenText) : EventArgs
{
    public string ChosenText { get; } = chosenText;
}

public sealed class PathDragOverEventArgs(string path) : EventArgs
{
    public string Path { get; } = path;
    public bool IsValid { get; set; } = true;
}

public sealed class PathDroppingEventArgs(string path) : CancelEventArgs
{
    public string Path { get; set; } = path;
}

public sealed class PathDroppedEventArgs(string droppedPath) : EventArgs
{
    public string DroppedPath { get; } = droppedPath;
}

