// ObjectBrowserActions.cs (subset 3.5 Object lists)
//
// WHAT: another part of the ObjectBrowser class ("partial class"): the
// menu of the list ("Actions" button, or a right-click), and what its
// lines do. The keys that do the same are in ObjectBrowserKeys.cs.
//
// WHY THE MENU IS FIRST A PLAIN LIST OF ACTIONS (ListAction): what is
// offered, and what each line does, can then be tested without opening a menu.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Look;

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

/// <summary>The menu of the list (see the file header).</summary>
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
                if (!FolderIsSelected)
                {
                    actions.Add(new ListAction("Cut", () => Copy(true)) { Key = "Ctrl+X" });
                }
            }

            if (CanPaste())
            {
                actions.Add(new ListAction("Paste (" + ObjectClipboard.Current!.Ids.Count + ")", Paste) { Key = "Ctrl+V" });
            }

            if (ids.Count > 0)
            {
                if (kind.HasTags)
                {
                    AddTagActions(actions, ids);
                }

                actions.Add(new ListAction(RemoveWords(ids.Count), () => kind.Actions.Remove(ids))
                {
                    Key = SelectedFolder == null ? "Delete" : "",  // on a folder, the key removes only the folder
                });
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
        return count == 1 ? "Remove this " + kind.Noun : "Remove these " + CountWords.Of(count, kind.Noun);
    }

    // "Add tag...", and "Take tag away" with the tags the selected objects have.
    private void AddTagActions(List<ListAction> actions, IReadOnlyList<string> ids)
    {
        actions.Add(new ListAction("Add tag...", () => AskName("Tag for " + CountWords.Of(ids.Count, kind.Noun), "", tag => kind.Actions!.SetTag(ids, tag, true))));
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

    private MenuItem MakeMenuItem(ListAction action)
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
                    AfterClick(() =>
                    {
                        list.Focus();  // the keys then go on working in the list
                        action.Run();
                    });
                }
            };
        }

        return item;
    }

    // True when a folder's heading is among the lines selected. Folders are
    // moved by dragging or with "Move folder": cutting one would take the
    // objects out of it and leave it empty.
    private bool FolderIsSelected
    {
        get { return SelectedEntries().Exists(entry => entry.Folder != null); }
    }

    private void Copy(bool isCut)
    {
        if (isCut && FolderIsSelected)
        {
            kind.Report("A folder is moved by dragging it, or with Actions > Move folder.");
            return;
        }

        IReadOnlyList<string> ids = SelectedIds;
        ObjectClipboard.Current = new CopiedObjects(ids, kind.Actions!.Copy(ids), isCut, kind.Actions.Source, kind.FolderKey);
        kind.Report(CountWords.Of(ids.Count, kind.Noun) + " " + (isCut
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
            // Those removed since are passed over. When refused (no folder
            // chosen yet), the objects stay cut for the next try.
            HashSet<string> cut = new HashSet<string>(copied.Ids, StringComparer.Ordinal);
            List<string> stillThere = allRows.FindAll(row => cut.Contains(row.Id)).ConvertAll(row => row.Id);
            if (stillThere.Count == 0 || PutInFolder(stillThere, TargetFolderId()))  // ObjectBrowserFolders.cs
            {
                ObjectClipboard.Current = null;
            }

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
