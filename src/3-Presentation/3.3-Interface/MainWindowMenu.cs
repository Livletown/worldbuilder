// MainWindowMenu.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): what the
// menu bar's entries do (step 13, Inkscape-style window). Most entries
// run the very same code as a keyboard shortcut or a button (Undo, Copy,
// Open...), so the menu adds no new behaviour: it only makes every
// command easy to find, with its shortcut written beside it.
//
// The File entries (Open, Save...) are answered in MainWindowFiles.cs and
// MainWindowFileButtons.cs, Export in MainWindowExport.cs, the dates in
// MainWindowDates.cs; this file has the rest.

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The menu bar's entries (see the file header).</summary>
public sealed partial class MainWindow
{
    private void OnQuitClick(object? sender, RoutedEventArgs e)
    {
        // Closing asks about unsaved changes first (OnClosing, MainWindowFiles.cs).
        Close();
    }

    private void OnSelectAllClick(object? sender, RoutedEventArgs e)
    {
        session?.SelectAll();
    }

    private void OnSelectNoneClick(object? sender, RoutedEventArgs e)
    {
        session?.Selection.ClearSelection();
    }

    private void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        session?.CopySelected();
    }

    private void OnCutClick(object? sender, RoutedEventArgs e)
    {
        session?.CutSelected();
    }

    private void OnPasteClick(object? sender, RoutedEventArgs e)
    {
        session?.Paste();
    }

    private void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        if (!DeleteWithCurrentTool())
        {
            MessageText.Text = "Nothing selected to delete.";
        }
    }

    private void OnLegendMenuClick(object? sender, RoutedEventArgs e)
    {
        LegendWanted = !LegendWanted;
    }

    private void OnZoomAllClick(object? sender, RoutedEventArgs e)
    {
        MapArea.FitWholeMap();
    }

    private async void OnShortcutsClick(object? sender, RoutedEventArgs e)
    {
        await KeyboardWindow.ShowAsync(this, shortcutKeys);
    }

    private async void OnFindCommandClick(object? sender, RoutedEventArgs e)
    {
        MenuItem? chosen = await FindCommandWindow.AskAsync(this, MainMenu);
        chosen?.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    // View > Toolbox and side panel (F12): more room for the map.
    private void OnSidePanelsClick(object? sender, RoutedEventArgs e)
    {
        SidePanelsMenuCheck.IsChecked = SidePanelsMenuCheck.IsChecked != true;
        ShowSidePanels();
    }

    // The toolbox stays hidden in a read-only map (MainWindowViewMode.cs).
    private void ShowSidePanels()
    {
        bool wanted = SidePanelsMenuCheck.IsChecked == true;
        ToolboxBar.IsVisible = wanted && !InViewMode;
        SidePanel.IsVisible = wanted;
    }

    private void OnFullScreenClick(object? sender, RoutedEventArgs e)
    {
        bool full = WindowState != WindowState.FullScreen;
        WindowState = full ? WindowState.FullScreen : WindowState.Normal;
        FullScreenMenuCheck.IsChecked = full;
    }

    private async void OnCreditsClick(object? sender, RoutedEventArgs e)
    {
        await MusicControl.ShowCreditsAsync(this);
    }

    private async void OnAboutClick(object? sender, RoutedEventArgs e)
    {
        string text = "Worldbuilder " + DescribeVersion() + "\n\n"
            + "Draw province maps of imaginary worlds and give them a history.\n\n"
            + "Free software under the GNU GPL, version 3.";
        await ChoiceDialog.AskAsync(this, "About Worldbuilder", text, "Close");
    }
}
