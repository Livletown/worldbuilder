// ObjectBrowserKeys.cs (subset 3.5 Object lists)
//
// WHAT: another part of the ObjectBrowser class ("partial class"): the keys
// of the list, and the double click:
//   Enter               picks the object (or folds the heading)
//   Left / Right        fold / unfold the heading selected
//   Delete, Backspace   removes the selected objects; on a folder alone,
//                       removes only the folder (what is in it stays)
//   Ctrl+C, X, V, A     copy, cut, paste, select all (Cmd on a Mac)
//
// WHY THE LIST HANDLES THEM ITSELF, also while one of its buttons has the
// keyboard: in the main window's side panel, Delete and Ctrl+C would
// otherwise be about the provinces selected on the map.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>The keys of the list (see the file header).</summary>
public sealed partial class ObjectBrowser
{
    // The keys of the list (see the file header).
    private void OnListKey(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (list.IsKeyboardFocusWithin)
        {
            e.Handled = command ? DoCommandKey(e.Key) : DoPlainKey(e.Key);
        }
        else if (e.Source is not TextBox)
        {
            // A button or a drop-down list of the control has the keyboard:
            // Enter and the arrows are for it, the other keys for the list.
            e.Handled = command ? DoCommandKey(e.Key) : IsDelete(e.Key) && DoPlainKey(e.Key);
        }
    }

    private bool DoCommandKey(Key key)
    {
        if (key == Key.A && kind.Several)
        {
            SelectAllShown();
            return true;
        }

        if (kind.Actions == null || (key != Key.C && key != Key.X && key != Key.V))
        {
            return false;
        }

        if (key == Key.V && CanPaste())
        {
            Paste();
        }
        else if (key != Key.V && SelectedIds.Count > 0)
        {
            Copy(key == Key.X);
        }

        return true;  // even with nothing to do: the key must not reach the map behind
    }

    private bool DoPlainKey(Key key)
    {
        List<ListEntry> selected = SelectedEntries();
        ListEntry? heading = selected.Count == 1 && selected[0].Row == null ? selected[0] : null;
        if (key == Key.Enter)
        {
            PickOrFold();
            return true;
        }

        if ((key == Key.Left || key == Key.Right) && heading != null)
        {
            SetFolded(heading, key == Key.Left);
            return true;
        }

        if (!IsDelete(key) || kind.Actions == null)
        {
            return false;
        }

        DeleteSelected();
        return true;  // even with nothing selected: the key must not reach the map behind
    }

    /// <summary>Does what the Delete key does: removes the folder whose heading is selected alone (not what is in it), else the selected objects.</summary>
    public void DeleteSelected()
    {

        ListFolder? folder = SelectedFolder;  // ObjectBrowserFolders.cs
        if (folder != null)
        {
            RemoveFolder(folder);
        }
        else if (SelectedIds.Count > 0)
        {
            kind.Actions?.Remove(SelectedIds);
        }
    }

    // Backspace too: it is the Mac's delete key.
    private static bool IsDelete(Key key)
    {
        return key == Key.Delete || key == Key.Back;
    }

    // The list lost the keyboard when its lines were swapped (Show): gives it
    // back, to the first selected line once it is made, so that the arrows go on from there.
    private void FocusLineAgain()
    {
        list.Focus();
        Dispatcher.UIThread.Post(() =>
        {
            if (list.IsFocused && list.SelectedIndex >= 0)
            {
                list.ContainerFromIndex(list.SelectedIndex)?.Focus();
            }
        });
    }

    // Enter: picks the selected object, or the first one shown. Down: goes to the list.
    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        int first = shown.FindIndex(entry => entry.Row != null);
        if (first < 0 || (e.Key != Key.Enter && e.Key != Key.Down))
        {
            return;
        }

        e.Handled = true;
        if (list.SelectedIndex < 0)
        {
            list.SelectedIndex = first;
        }

        if (e.Key == Key.Enter)
        {
            PickOrFold();
        }
        else
        {
            list.Focus();
        }
    }

    // A double click on a line, but not on its star or folding sign: those were already clicked twice.
    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) == null)
        {
            PickOrFold();
        }
    }

    // Picks the object of the selected line; a heading is folded or unfolded.
    private void PickOrFold()
    {
        ListEntry? entry = list.SelectedItem as ListEntry;
        if (entry?.Row != null)
        {
            Picked?.Invoke(this, entry.Row);
        }
        else if (entry != null)
        {
            SetFolded(entry, !entry.IsFolded);
        }
    }
}
