// MainWindowShortcuts.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the
// keyboard shortcuts. Ctrl is Cmd on a Mac.
//   - Escape: the tool drops what it was doing (the map view handles
//     that), and the selection is cleared;
//   - Delete (or Backspace): with Select / move or Scale and rotate, deletes the
//     selected provinces; with River or City, the selected river or city;
//   - Ctrl+A: select every province; Ctrl+Shift+A: select none;
//   - Ctrl+C, Ctrl+X, Ctrl+V: copy, cut, paste provinces (step 10c,
//     EditingSessionClipboard.cs); Ctrl+M: merge the selected provinces;
//   - Ctrl+Z: undo; Ctrl+Y or Ctrl+Shift+Z: redo;
//   - Ctrl+O, Ctrl+S, Ctrl+Shift+S: open, save, save as;
//   - 1 to 9 and 0: map modes (MainWindowMapModes.cs); L: the legend; K: the names of regions (MainWindowLook.cs);
//     Shift+K: the names of substates (MainWindowSubstates.cs);
//   - Page Up / Page Down: previous / next date (MainWindowDates.cs);
//   - F4: show or hide the history text under the map (MainWindowHistoryPanel.cs);
//   - one letter picks a tool (step 10c): H pan, D draw, N draw straight,
//     S select / move, E erase, B paint (brush), T scale and rotate,
//     R river, C city, P split, O edit shape (step 10e), I island, G move image (step 13);
//   - Delete with the Edit shape tool: deletes the selected nodes; Insert
//     adds a node in the middle of each selected segment (0.18.0, as in Inkscape).
//
// WHY: the project owner asked for the usual shortcuts (Ctrl+A, Ctrl+C,
// Ctrl+V...). Keys typed in a text box stay there: a name being typed
// must never pick a tool or delete provinces.

using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The keyboard shortcuts of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && session != null)
        {
            session.Selection.ClearSelection();
            return;
        }

        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        // A text box, or a list (letters jump to an entry in it), keeps its keys.
        bool typing = IsTypingIn(e.Source);  // the history text too (MainWindowHistoryPanel.cs)
        if (!command)
        {
            if (TryHistoryPanelKey(e) || TryTimelinePanelKey(e))
            {
                e.Handled = true;
                return;
            }

            if (!typing && (TryDeleteKey(e) || TryInsertKey(e) || TryMapModeKey(e) || TryNamesKey(e) || TrySubstatesKey(e) || TryDateKey(e) || TryCartographyKey(e) || TryToolKey(e)))
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key == Key.O || e.Key == Key.S)
        {
            e.Handled = true;
            RunFileShortcut(e.Key == Key.O, shift);
            return;
        }

        if (session == null)
        {
            return;
        }

        if (e.Key == Key.Z && !shift)
        {
            session.Undo();
            e.Handled = true;
        }
        else if (e.Key == Key.Y || (e.Key == Key.Z && shift))
        {
            session.Redo();
            e.Handled = true;
        }
        else if (!typing && TrySelectionShortcut(e.Key, shift))
        {
            // In a text box, Ctrl+A, C, X and V keep their usual meaning (the text).
            e.Handled = true;
        }
    }

    // Ctrl+A, Ctrl+Shift+A, Ctrl+C, Ctrl+X, Ctrl+V, Ctrl+M.
    private bool TrySelectionShortcut(Key key, bool shift)
    {
        if (session == null)
        {
            return false;
        }

        if (key == Key.A)
        {
            if (shift && session.CurrentTool == ToolChoice.Cartography)
            {
                session.Cartographer.Select(Array.Empty<string>());
            }
            else if (shift)
            {
                session.Selection.ClearSelection();
            }
            else
            {
                session.SelectAll();
            }
        }
        else if (key == Key.C)
        {
            session.CopySelected();
        }
        else if (key == Key.X)
        {
            session.CutSelected();
        }
        else if (key == Key.V)
        {
            session.Paste();
        }
        else if (key == Key.M)
        {
            if (session.CurrentTool != ToolChoice.Cartography)
            {
                session.Selection.MergeSelected();  // its provinces are not shown with that tool
            }
        }
        else
        {
            return false;
        }

        return true;
    }

    // Insert, with the Edit shape tool: a node in the middle of each selected segment.
    private bool TryInsertKey(KeyEventArgs e)
    {
        if (e.Key != Key.Insert || session == null || session.CurrentTool != ToolChoice.Shape)
        {
            return false;
        }

        session.ShapeEditor.InsertNodesInSelectedSegments();
        return true;
    }

    // Delete (or Backspace, the Mac's delete key).
    private bool TryDeleteKey(KeyEventArgs e)
    {
        if (e.Key != Key.Delete && e.Key != Key.Back)
        {
            return false;
        }

        return DeleteWithCurrentTool();
    }

    // Deletes what the tool in use has selected (Delete key, or Edit > Delete):
    // the selected river or city, nodes, or the Select tool's selection. False when nothing was selected.
    private bool DeleteWithCurrentTool()
    {
        if (session == null)
        {
            return false;
        }

        ToolChoice tool = session.CurrentTool;
        if (tool == ToolChoice.River || tool == ToolChoice.City)
        {
            session.DeleteSelectedFeature();
            return true;
        }

        if (tool == ToolChoice.Cartography)
        {
            session.Cartographer.DeleteSelected();
            return true;
        }

        if (tool == ToolChoice.Shape)
        {
            session.ShapeEditor.DeleteSelectedNodes();
            return true;
        }

        // Select deletes its whole selection (provinces, cities, lone lines,
        // rivers). Scale and rotate only shows and works on provinces, so
        // there Delete never erases things the user cannot see.
        if (tool == ToolChoice.Select && session.Selection.HasSelection)
        {
            session.DeleteSelected(false);
            return true;
        }

        if (tool == ToolChoice.Transform && session.Selection.Selected.Count > 0)
        {
            session.DeleteSelected(true);
            return true;
        }

        return false;
    }

    // One letter, no modifier: picks a tool, as if its button were clicked.
    private bool TryToolKey(KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        foreach ((ToolChoice Tool, string Name, string Key, string Help) entry in ToolHelp.Tools)
        {
            if (e.Key.ToString() == entry.Key)
            {
                PickTool(entry.Tool);
                return true;
            }
        }

        return false;
    }
}
