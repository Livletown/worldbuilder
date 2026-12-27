// MainWindowTinyProvinces.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): opens the
// window "Merge tiny provinces" (Edit menu, TinyProvincesWindow.cs) beside
// the map, one window only.
//
// WHY A SEPARATE FILE: MainWindowToolbar.cs is already past the ~300 lines
// of the rules (CLAUDE.md).

using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Opens the "Merge tiny provinces" window (see the file header).</summary>
public sealed partial class MainWindow
{
    private void OnMergeTinyClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        TinyProvincesWindow? open = ToolWindows.FindOpen<TinyProvincesWindow>(this, window => true);
        if (open != null)
        {
            open.Activate();
            return;
        }

        _ = ToolWindows.ShowBeside(new TinyProvincesWindow(session, () => PickTool(ToolChoice.Select)), this);
    }
}
