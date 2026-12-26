// MainWindowCartography.cs
//
// WHAT: the part of the main window for the Cartography layer: its line in
// the View menu, Shift+C, and the tool's panel, which takes the place of the
// tabs on the right while the tool is in use.

using System;
using Avalonia.Input;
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
    }

    private void OnCartographyMenuClick(object? sender, RoutedEventArgs e)
    {
        session?.ShowCartography(!session.ShowsCartography);
    }

    // Shift+C shows or hides the layer (C alone is the City tool).
    private bool TryCartographyKey(KeyEventArgs e)
    {
        if (e.Key != Key.C || e.KeyModifiers != KeyModifiers.Shift || session == null)
        {
            return false;
        }

        session.ShowCartography(!session.ShowsCartography);
        return true;
    }
}
