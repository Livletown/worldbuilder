// ObjectBrowserActions.cs (subset 3.5 Object lists)
//
// WHAT: another part of the ObjectBrowser class ("partial class"): the
// menu of the list ("Actions" button, or a right-click) and the keys:
//   Enter               picks the object (or folds the heading)
//   Left / Right        fold / unfold the heading selected
//   Delete              removes the selected objects; on a folder alone,
//                       removes only the folder (what is in it stays)
//   Ctrl+C, X, V, A     copy, cut, paste, select all (Cmd on a Mac)
// The list handles these keys itself, so in the main window's side panel
// Ctrl+C copies attributes and not the provinces selected on the map.
//
// WHY THE MENU IS FIRST A PLAIN LIST OF ACTIONS (ListAction): what is
// offered, and what each line does, can then be tested without opening a menu.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>One line of the list's menu. Example: "Copy", or "Put in folder" with a smaller menu.</summary>
/// <param name="Text">Its words.</param>
/// <param name="Run">What it does, or null for a line that only opens a smaller menu.</param>
public sealed record ListAction(string Text, Action? Run)
{
    /// <summary>The key that does the same, as shown beside the words; "" for none.</summary>
    public string Key { get; init; } = "";

    /// <summary>The smaller menu it opens; empty for none.</summary>
    public IReadOnlyList<ListAction> Smaller { get; init; } = Array.Empty<ListAction>();
}

/// <summary>The menu and the keys of the list (see the file header).</summary>
public sealed partial class ObjectBrowser
{
    /// <summary>What the menu offers now, for the lines selected.</summary>
    /// <returns>The lines of the menu.</returns>
    public IReadOnlyList<ListAction> AvailableActions()
    {
        List<ListAction> actions = new List<ListAction>();
        IReadOnlyList<string> ids = SelectedIds;
        AddFolderActions(actions, ids);  // ObjectBrowserFolders.cs
        if (kind.Actions != null)
        {
            if (ids.Count > 0)
            {
                actions.Add(new ListAction("Copy", () => Copy(false)) { Key = "Ctrl+C" });
                actions.Add(new ListAction("Cut", () => Copy(true)) { Key = "Ctrl+X" });
            }

            if (CanPaste())
            {
                actions.Add(new ListAction("Paste (" + ObjectClipboard.Current!.Ids.Count + ")", Paste) { Key = "Ctrl+V" });
            }

            if (ids.Count > 0)
            {
                AddTagActions(actions, ids);
                actions.Add(new ListAction(RemoveWords(ids.Count), () => kind.Actions.Remove(ids)) { Key = "Delete" });
            }
        }

        if (shown.Exists(entry => entry.Row == null))
        {
            actions.Add(new ListAction("Fold every group", () => FoldAll(true)));
            actions.Add(new ListAction("Unfold every group", () => FoldAll(false)));
        }

        return actions;
    }

    // "Remove this character", "Remove these 12 characters".
    private string RemoveWords(int count)
    {
        return count == 1 ? "Remove this " + kind.Noun : "Remove these " + count + " " + kind.Noun + "s";
    }

    // "Add tag...", and "Take tag away" with the tags the selected objects have.
    private void AddTagActions(List<ListAction> actions, IReadOnlyList<string> ids)
    {
        actions.Add(new ListAction("Add tag...", () => AskName("Tag for " + ids.Count + " " + kind.Noun + "(s)", "", tag => kind.Actions!.SetTag(ids, tag, true))));
        HashSet<string> selected = new HashSet<string>(ids, StringComparer.Ordinal);
        List<string> tags = new List<string>();
        foreach (ObjectRow row in allRows.FindAll(row => selected.Contains(row.Id)))
        {
            tags.AddRange(row.Tags);
        }

        List<ListAction> lines = new List<ListAction>();
        foreach (string tag in TagList.Clean(tags))
        {
            lines.Add(new ListAction(tag, () => kind.Actions!.SetTag(ids, tag, false)));
        }

        if (lines.Count > 0)
        {
            lines.Sort((a, b) => ObjectListing.CompareNames(a.Text, b.Text));
            actions.Add(new ListAction("Take tag away", null) { Smaller = lines });
        }
    }

    // Opens the menu under the button, or at the mouse for a right-click.
    private void OpenMenu(Control at)
    {
        MenuFlyout menu = new MenuFlyout();
        foreach (ListAction action in AvailableActions())
        {
            menu.Items.Add(MakeMenuItem(action));
        }

        if (menu.Items.Count == 0)
        {
            menu.Items.Add(new MenuItem { Header = "Nothing to do here", IsEnabled = false });
        }

        menu.ShowAt(at, showAtPointer: at == list);
    }

    private static MenuItem MakeMenuItem(ListAction action)
    {
        // An underscore in a menu's text marks its shortcut letter; a doubled one is shown as typed.
        string text = action.Text.Replace("_", "__");
        MenuItem item = new MenuItem { Header = action.Key.Length > 0 ? text + "   " + action.Key : text };
        foreach (ListAction smaller in action.Smaller)
        {
            item.Items.Add(MakeMenuItem(smaller));
        }

        if (action.Run != null)
        {
            item.Click += (sender, e) =>
            {
                if (ReferenceEquals(e.Source, item))  // not the click of a line of its smaller menu
                {
                    AfterClick(action.Run);
                }
            };
        }

        return item;
    }

    // The keys of the list (see the file header).
    private void OnListKey(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        e.Handled = command ? DoCommandKey(e.Key) : DoPlainKey(e.Key);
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

        if (key != Key.Delete || kind.Actions == null)
        {
            return false;
        }

        if (heading?.Folder != null)
        {
            RemoveFolder(heading.Folder);  // ObjectBrowserFolders.cs
        }
        else if (SelectedIds.Count > 0)
        {
            kind.Actions.Remove(SelectedIds);
        }

        return true;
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

    private void Copy(bool isCut)
    {
        IReadOnlyList<string> ids = SelectedIds;
        ObjectClipboard.Current = new CopiedObjects(ids, kind.Actions!.Copy(ids), isCut, kind.Actions.Source, kind.FolderKey);
        kind.Report(ids.Count + " " + kind.Noun + "(s) " + (isCut
            ? "cut: select a folder and paste to move them there."
            : "copied: paste adds copies, here or in another map."));
    }

    // True when the objects cut come from this very list: they are then moved, not copied.
    private bool PasteMoves
    {
        get
        {
            CopiedObjects? copied = ObjectClipboard.Current;
            return copied != null && copied.IsCut && kind.Folders != null && copied.Source == kind.Actions?.Source && copied.FolderKey == kind.FolderKey;
        }
    }

    private bool CanPaste()
    {
        return kind.Actions != null && ObjectClipboard.Current != null && (PasteMoves || kind.Actions.CanPaste(ObjectClipboard.Current.Content));
    }

    private void Paste()
    {
        CopiedObjects copied = ObjectClipboard.Current!;
        if (PasteMoves)
        {
            PutInFolder(copied.Ids, TargetFolderId());  // ObjectBrowserFolders.cs
            ObjectClipboard.Current = null;             // moved: pasting again would do nothing
            return;
        }

        IReadOnlyCollection<string> added = kind.Actions!.Paste(copied.Content, TargetFolderId());
        if (added.Count > 0)
        {
            ReadRows();
            Show();
            SelectRows(new HashSet<string>(added, StringComparer.Ordinal));
        }
    }

    private void FoldAll(bool folded)
    {
        HashSet<string> keys = FoldedNow();
        if (folded)
        {
            foreach (ListEntry entry in shown.FindAll(entry => entry.Row == null))
            {
                keys.Add(entry.Key);
            }
        }
        else
        {
            keys.Clear();
        }

        Show();
    }
}
