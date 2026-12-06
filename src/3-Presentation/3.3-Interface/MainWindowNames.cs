// MainWindowNames.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the name
// lists of this computer (format 1.17) and the menu entry Map > Name
// lists... The lists belong to the app, not to a map: one keeper serves
// every map opened in this window (each EditingSession is given it).

using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The name lists of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The name lists of this computer (set once, in the constructor).
    private readonly NameListKeeper names;
    private readonly LineagePresetKeeper presets;  // the lineage generator's presets (LineageGeneratorWindow.cs)

    /// <summary>The name lists of this computer, used by every Generate button.</summary>
    public NameListKeeper Names
    {
        get { return names; }
    }

    private async void OnNameListsClick(object? sender, RoutedEventArgs e)
    {
        await NameListsWindow.ShowAsync(this, names, message => StatusText.Text = message);
    }
}
