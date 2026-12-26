// MainWindowCartography.cs
//
// WHAT: the part of the main window for the Cartography layer: its switch in
// the View menu and the Display tab (Shift+C), and the tool's panel, which
// takes the place of the tabs on the right while the tool is in use.

using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Cartography layer in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private void ConnectCartography(EditingSession opened)
    {
        CartographySidePanel.Connect(opened);
        opened.CartographyShown += (sender, e) => ShowCartographyTick();
        ShowCartographyTick();
    }

    private void ShowCartographyTick()
    {
        bool shown = session != null && session.ShowsCartography;
        CartographyMenuCheck.IsChecked = shown;
        if (!shown && session?.CurrentTool == ToolChoice.Cartography)
        {
            // The layer was switched off: nothing is left to draw on.
            PickTool(ToolChoice.Select);
        }
    }

    // The tool's panel instead of the tabs, while the tool is in use.
    private void ShowCartographyPanel(bool shown)
    {
        CartographySidePanel.IsVisible = shown;
        DockTabs.IsVisible = !shown;
        ShowSidePanels();  // needed by this tool even when the user hid the side panel
    }

    private void OnCartographyMenuClick(object? sender, RoutedEventArgs e)
    {
        session?.ShowCartography(!session.ShowsCartography);
    }
}
