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

using System;
using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The menu bar's entries (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>Everything the Help > Keyboard and mouse window says.</summary>
    public const string ShortcutsText =
        "Mouse: the wheel zooms; a right-drag moves the map, with every tool.\n\n"
        + "Tools: S select / move, O edit shape, T scale and rotate, D draw, N draw straight, "
        + "E erase, P split, B paint, R river, C city, I island, G move the background image, H move the view.\n"
        + "While drawing, a right-drag erases borders. Holding Space, any drag moves the view.\n\n"
        + "Editing: Ctrl+Z undo, Ctrl+Y (or Ctrl+Shift+Z) redo, Ctrl+A select all, Ctrl+Shift+A select none, "
        + "Ctrl+C copy, Ctrl+X cut, Ctrl+V paste, Delete delete, Ctrl+M merge, Esc cancel.\n\n"
        + "Edit shape: a double-click or Ctrl+Alt+click on a segment adds a node, Insert adds one in the middle of each selected segment, "
        + "Delete (or Ctrl+Alt+click on a node) removes nodes. The Add nodes and Delete nodes buttons do the same "
        + "(Ctrl+Alt+click may be taken by some keyboards or desktops).\n\n"
        + "Files: Ctrl+O open, Ctrl+S save, Ctrl+Shift+S save as.\n\n"
        + "Map: 1 to 9 and 0 pick a map mode, L shows or hides the legend, K shows or hides the names of regions (View > Names and borders look... to change how they look), Shift+K shows or hides the names of substates (View > Substates), Page Up / Page Down show the previous / next date.\n\n"
        + "History text (F4 shows or hides it under the map): Ctrl+B bold, Ctrl+I italic, Ctrl+U underline; "
        + "\"- \" at the start of a line makes a bullet, Enter continues the list (Enter on an empty bullet ends it), "
        + "Tab and Shift+Tab move a bullet right or left; Ctrl+Z and Ctrl+Y undo and redo the typing.\n\n"
        + "Timeline (F5 shows or hides it under the map): the wheel zooms, dragging the background moves the years, "
        + "dragging a period or an event moves it (a period's edges change its start or end), a double-click changes it "
        + "(on an empty place: a new event there), Delete removes the selected one, a click on the axis shows the map at the nearest date.\n\n"
        + "On a Mac, Ctrl is the Cmd key.";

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
        await ChoiceDialog.AskAsync(this, "Keyboard and mouse", ShortcutsText, "Close");
    }

    private async void OnCreditsClick(object? sender, RoutedEventArgs e)
    {
        await MusicControl.ShowCreditsAsync(this);
    }

    private async void OnAboutClick(object? sender, RoutedEventArgs e)
    {
        string text = "Worldbuilder " + DescribeVersion() + "\n\n"
            + "Draw province maps of imaginary worlds, give provinces values that change over time, "
            + "and show them as map modes.\n\nFree software under the GNU GPL, version 3.";
        await ChoiceDialog.AskAsync(this, "About Worldbuilder", text, "Close");
    }
}
