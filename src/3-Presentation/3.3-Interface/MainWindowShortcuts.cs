// MainWindowShortcuts.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): what
// happens when a key is pressed.
//   1. Escape: the tool drops what it was doing (the map view handles
//      that), and the selection is cleared;
//   2. the keys of the table (Shortcuts.cs, with the user's own choices)
//      run their command (MainWindowCommands.cs);
//   3. 1 to 9 and 0 show a map mode (MainWindowMapModes.cs).
//
// WHILE TYPING: a letter typed in a name must never pick a tool or delete
// provinces. In a text box or a list, only the commands marked
// "WhileTyping" in the table work (save, undo, F1 to F12...).

using Avalonia.Input;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The keyboard of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && session != null)
        {
            session.Selection.ClearSelection();
            return;
        }

        bool typing = IsTypingIn(e.Source);  // a text box, the history text, or a list (letters jump to an entry in it)
        ShortcutCommand? command = shortcutKeys.CommandOf(e.Key, e.KeyModifiers);
        if (command != null)
        {
            // Without Ctrl, a key writes a letter: never a command while typing, whatever keys the user chose.
            bool writesText = (KeyText.Normal(e.Key, e.KeyModifiers).KeyModifiers & KeyModifiers.Control) == 0 && !IsFunctionKey(e.Key);
            if (!typing || (command.WhileTyping && !writesText))
            {
                e.Handled = RunCommand(command.Id);
            }

            return;
        }

        if (!typing && TryMapModeKey(e))
        {
            e.Handled = true;
        }
    }

    // F1 to F12 never write anything.
    private static bool IsFunctionKey(Key key)
    {
        return key >= Key.F1 && key <= Key.F12;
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
        // rivers). Transform only shows and works on provinces, so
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
}
