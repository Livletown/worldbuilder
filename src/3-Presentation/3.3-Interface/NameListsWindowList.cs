// NameListsWindowList.cs (subset 3.3 Interface)
//
// WHAT: another part of the NameListsWindow class ("partial class"): the
// list on the left (NameListBrowser.cs, 0.59.0): what happens when other
// lists are selected, and its actions: copy, paste, remove, folders.
//
// ITS OWN CTRL+Z: the name lists are not part of the map, so the map's undo
// does not know them. The window therefore remembers how to take back each
// removal, paste and change of folders made in it, the last one first. Only
// those, not the names typed: a text box has its own Ctrl+Z. After a list is
// renamed nothing older can be taken back, because the steps point to lists
// by name. Closing the window forgets the steps.
//
// WHY AN EDITED COPY STAYS when its paste is undone: the names typed in it
// since would be lost, and there is no "redo" here to bring them back.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The list on the left of the Name lists window (see the file header).</summary>
public sealed partial class NameListsWindow : INameListOwner
{
    // A step that can be taken back: its name, and what gives the library without it.
    private sealed record DoneStep(string What, Func<NameLibrary, NameLibrary> TakeBack);

    // The lists copied, whole, and the folder each lay in.
    private sealed record CopiedLists(IReadOnlyList<NameList> Lists, FolderBook Folders);

    private readonly List<DoneStep> doneSteps = new List<DoneStep>();

    /// <inheritdoc />
    NameLibrary INameListOwner.Lists => working;

    /// <inheritdoc />
    FolderBook IListFolders.Folders => working.Folders;

    /// <inheritdoc />
    string IListFolders.DoneNote => "done (Ctrl+Z in this window to undo).";

    /// <inheritdoc />
    object IObjectActions.Source => keeper;

    /// <inheritdoc />
    ListMemory IListFolders.MemoryOf(string listKey)
    {
        return keeper.ListMemory;
    }

    /// <inheritdoc />
    string? IListFolders.Run(IFolderCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        FolderBook before = working.Folders;
        try
        {
            working = working.WithFolders(command.Apply(before));
        }
        catch (ArgumentException problem)
        {
            return problem.Message;
        }

        if (working.Folders != before)
        {
            doneSteps.Add(new DoneStep(command.Name, library => library.WithFolders(before)));
        }

        return null;
    }

    /// <inheritdoc />
    object IObjectActions.Copy(IReadOnlyList<string> ids)
    {
        ReadBoxes();  // with the names typed just now
        return new CopiedLists(FindAll(ids), working.Folders);
    }

    /// <inheritdoc />
    bool IObjectActions.CanPaste(object copied)
    {
        return copied is CopiedLists;
    }

    /// <inheritdoc />
    IReadOnlyCollection<string> IObjectActions.Paste(object copied, string? folderId)
    {
        ReadBoxes();
        CopiedLists source = (CopiedLists)copied;
        List<NameList> copies = new List<NameList>();
        foreach (NameList list in source.Lists)
        {
            NameList copy = list.Renamed(working.FreeName(list.Name));  // "Runian names (2)"
            copies.Add(copy);
            working = working.WithList(copy);
            string? folder = folderId ?? source.Folders.PlaceOf(list.Name);
            if (working.Folders.Find(folder) != null)
            {
                working = working.WithFolders(working.Folders.WithPlaced(new[] { copy.Name }, folder));
            }
        }

        doneSteps.Add(new DoneStep("Paste " + Counted(copies.Count), library => WithoutUnchanged(library, copies)));
        Dispatcher.UIThread.Post(() => FillDefaults());  // not at once: the list is being changed
        statusText.Text = Counted(copies.Count) + " pasted (Ctrl+Z in this window to undo).";
        return copies.ConvertAll(copy => copy.Name);
    }

    /// <inheritdoc />
    void IObjectActions.SetTag(IReadOnlyList<string> ids, string tag, bool has)
    {
        // Name lists have no tags (HasTags is false in NameListBrowser.cs).
    }

    /// <inheritdoc />
    void IObjectActions.Remove(IReadOnlyList<string> ids)
    {
        ReadBoxes();  // keeps a default list or a share just chosen
        NameLibrary before = working;
        List<NameList> removed = FindAll(ids);
        if (removed.Count == 0)
        {
            statusText.Text = "These lists have another name now: select them again.";
            return;
        }

        foreach (NameList list in removed)
        {
            working = working.WithoutList(list.Name);
        }

        doneSteps.Add(new DoneStep("Remove " + Counted(removed.Count), library => WithBack(library, before, removed)));
        shownList = null;
        FillLists(null);
        ShowFirstWhenNone();
        string what = removed.Count == 1 ? "List '" + removed[0].Name + "'" : removed.Count + " lists";
        statusText.Text = what + " removed (Ctrl+Z in this window to undo).";
    }

    // The lists of these names, in the library's order (names that are gone are passed over).
    private List<NameList> FindAll(IReadOnlyList<string> names)
    {
        HashSet<string> wanted = new HashSet<string>(names, StringComparer.Ordinal);
        return new List<NameList>(working.Lists).FindAll(list => wanted.Contains(list.Name));
    }

    // The library with removed lists back in their place, their folder and, for the default list, its role.
    private static NameLibrary WithBack(NameLibrary library, NameLibrary before, List<NameList> removed)
    {
        List<string> order = before.ListNames();
        foreach (NameList list in removed)
        {
            if (library.Find(list.Name) != null)
            {
                continue;  // a new list took the name since: it stays
            }

            library = library.WithListAt(list, order.IndexOf(list.Name));
            string? folder = before.Folders.PlaceOf(list.Name);
            if (library.Folders.Find(folder) != null)
            {
                library = library.WithFolders(library.Folders.WithPlaced(new[] { list.Name }, folder));
            }

            if (before.Find(before.DefaultListName) == list && library.DefaultListName.Length == 0)  // not when another was chosen since
            {
                library = library.WithDefaultList(list.Name);
            }
        }

        return library;
    }

    // The library without the copies nobody edited since (see the file header).
    private static NameLibrary WithoutUnchanged(NameLibrary library, List<NameList> copies)
    {
        foreach (NameList copy in copies)
        {
            NameList? now = library.Find(copy.Name);
            if (now != null && HaveSameNames(now, copy))
            {
                library = library.WithoutList(copy.Name);
            }
        }

        return library;
    }

    private static bool HaveSameNames(NameList one, NameList other)
    {
        foreach ((NameKind part, string words) in Parts)
        {
            if (NameList.ToLines(one.Names(part)) != NameList.ToLines(other.Names(part)))
            {
                return false;
            }
        }

        return true;
    }

    private static string Counted(int count)
    {
        return count + (count == 1 ? " list" : " lists");
    }

    // Ctrl+Z (Cmd+Z on a Mac), except in a text box, which has its own.
    private void OnUndoKey(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (!command || e.Key != Key.Z || (e.KeyModifiers & KeyModifiers.Shift) != 0 || e.Source is TextBox)
        {
            return;
        }

        e.Handled = true;
        ReadBoxes();
        if (doneSteps.Count == 0)
        {
            statusText.Text = "Nothing to undo in this window.";
            return;
        }

        DoneStep last = doneSteps[doneSteps.Count - 1];
        doneSteps.RemoveAt(doneSteps.Count - 1);
        working = last.TakeBack(working);
        FillLists(null);
        ShowFirstWhenNone();
        statusText.Text = "Undone: " + last.What;
    }

    // Other lists were selected. The boxes of the list left are read back
    // first (its typed name too: a rename typed then a click on another list
    // is not lost).
    private void OnListsSelected()
    {
        if (filling)
        {
            return;
        }

        string? before = shownList;
        NameList? listBefore = working.Find(before);
        ReadBoxes();
        NameList? listAfter = working.Find(shownList);
        string? newName = shownList;
        HashSet<string> selected = new HashSet<string>(browser.SelectedIds, StringComparer.Ordinal);
        bool renamedOneSelected = newName != before && before != null && newName != null && selected.Remove(before) && selected.Add(newName);
        bool changed = newName != before || (listBefore != null && listAfter != null && !HaveSameNames(listBefore, listAfter));
        if (changed)
        {
            // The list's name or its count changed: its line is written
            // again, but not now, in the middle of the list's own work.
            Dispatcher.UIThread.Post(() =>
            {
                FillLists(null);  // keeps the selected lines, except one that has a new name
                if (renamedOneSelected && !new List<string>(browser.SelectedIds).Contains(newName!))
                {
                    browser.SelectRows(selected);
                }
            });
            return;
        }

        ShowSelected();
    }

    // Shows on the right what is selected: one list, several, or none.
    private void ShowSelected()
    {
        IReadOnlyList<string> ids = browser.SelectedIds;
        if (ids.Count <= 1)
        {
            ShowList(ids.Count == 0 ? null : ids[0]);
            return;
        }

        ShowList(null);  // no list's boxes are shown
        details.Children.Clear();
        SeveralSelected.Show(details, "lists", ids, Array.Empty<string>(), () => ((IObjectActions)this).Remove(ids));
    }

    // Selects the first list shown when nothing is selected.
    private void ShowFirstWhenNone()
    {
        if (browser.SelectedIds.Count == 0 && browser.ShownRows.Count > 0)
        {
            FillLists(browser.ShownRows[0].Id);
        }
    }
}
