// UndoKeys.cs (subset 3.3 Interface)
//
// WHAT: Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z (Cmd on a Mac) in a window beside the map.
//
// WHY: the keys of the main window only work while it is the active one, so each
// window that changes the map listens to them itself.

using System;
using Avalonia.Controls;
using Avalonia.Input;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The undo and redo keys of a window (see the file header).</summary>
internal static class UndoKeys
{
    /// <summary>Makes a window listen to the keys. Example: <c>UndoKeys.Listen(this, session, status)</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <param name="undoHere">Takes back a step made in the window that is not on the map yet; gives false when there is none. Null when the window has no such steps.</param>
    public static void Listen(Window window, EditingSession session, Action<string> status, Func<bool>? undoHere = null)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.KeyDown += (sender, e) =>
        {
            bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
            if (!command || (e.Key != Key.Z && e.Key != Key.Y))
            {
                return;
            }

            e.Handled = true;
            bool redo = e.Key == Key.Y || (e.KeyModifiers & KeyModifiers.Shift) != 0;
            if (!redo && undoHere != null && undoHere())
            {
                return;
            }

            string? name = redo ? session.Editor.Redo() : session.Editor.Undo();
            string nothing = redo ? "Nothing to redo." : "Nothing to undo.";
            status(name == null ? nothing : (redo ? "Redone: " : "Undone: ") + name);
        };
    }
}
