// ObjectBrowserFolders.cs (subset 3.5 Object lists)
//
// WHAT: another part of the ObjectBrowser class ("partial class"): the
// user's own folders in the menu:
//   - New folder...: with the selected objects in it; with one folder
//     selected, a folder inside that one;
//   - Put in folder: a menu of the folders, and "(no folder)";
//   - on one folder: Rename, Hide or Show, Move folder, Remove folder.
// The names are typed in a line that appears under the list (AskName),
// used for tags too.
//
// HIDING A FOLDER hides it and everything in it in this list, however the
// list is grouped, on every computer (it is saved in the map file). The map
// itself does not change. "Show hidden" brings it back, marked "(hidden)".

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>The folders in the list (see the file header).</summary>
public sealed partial class ObjectBrowser
{
    // The one folder whose heading is selected alone, or null.
    private ListFolder? SelectedFolder
    {
        get
        {
            List<ListEntry> entries = SelectedEntries();
            return entries.Count == 1 ? entries[0].Folder : null;
        }
    }

    // Where pasted objects go: the folder selected, else the one the
    // selected objects all lie in, else null.
    private string? TargetFolderId()
    {
        return SelectedFolder?.Id ?? SharedFolderId(SelectedIds);
    }

    private string? SharedFolderId(IReadOnlyList<string> ids)
    {
        string? shared = ids.Count == 0 ? null : kind.Folders?.Folders.PlaceOf(ids[0]);
        foreach (string id in ids)
        {
            shared = kind.Folders?.Folders.PlaceOf(id) == shared ? shared : null;
        }

        return shared;
    }

    // The folder lines of the menu.
    private void AddFolderActions(List<ListAction> actions, IReadOnlyList<string> ids)
    {
        if (kind.Folders == null || kind.Actions == null)
        {
            return;  // a list that only chooses shows the folders without changing them
        }

        ListFolder? folder = SelectedFolder;
        if (folder != null)
        {
            actions.Add(new ListAction("New folder inside...", () => AskNewFolder(folder.Id, Array.Empty<string>())));
            actions.Add(new ListAction("Rename folder...", () => AskName("New name of the folder", folder.Name,
                name => RunFolderCommand(new ChangeFolderCommand(folder with { Name = name }, "Rename folder")))));
            actions.Add(new ListAction(folder.Hidden ? "Show folder again" : "Hide folder",
                () => RunFolderCommand(new ChangeFolderCommand(folder with { Hidden = !folder.Hidden }, folder.Hidden ? "Show folder" : "Hide folder"))));
            actions.Add(new ListAction("Move folder", null)
            {
                Smaller = FolderLines(folder, target => RunFolderCommand(new ChangeFolderCommand(folder with { ParentId = target }, "Move folder"))),
            });
            actions.Add(new ListAction("Remove folder (keeps what is in it)", () => RemoveFolder(folder)) { Key = "Delete" });
        }
        else
        {
            string text = ids.Count == 0 ? "New folder..." : "New folder with the selected " + kind.Noun + "(s)...";
            actions.Add(new ListAction(text, () => AskNewFolder(SharedFolderId(ids), ids)));
        }

        if (ids.Count > 0 && folder == null && kind.Folders.Folders.FoldersOf(kind.FolderKey).Count > 0)
        {
            actions.Add(new ListAction("Put in folder", null) { Smaller = FolderLines(null, target => PutInFolder(ids, target)) });
        }
    }

    // "(no folder)", then every folder, those inside others moved to the
    // right. "without" and the folders in it are left out (a folder cannot
    // be moved into itself).
    private List<ListAction> FolderLines(ListFolder? without, Action<string?> choose)
    {
        List<ListAction> lines = new List<ListAction> { new ListAction("(no folder)", () => choose(null)) };
        AddLinesInside(null, "", without, choose, lines);
        return lines;
    }

    private void AddLinesInside(string? parentId, string indent, ListFolder? without, Action<string?> choose, List<ListAction> lines)
    {
        List<ListFolder> inside = kind.Folders!.Folders.FoldersOf(kind.FolderKey).FindAll(folder => folder.ParentId == parentId && folder.Id != without?.Id);
        inside.Sort((a, b) => ObjectListing.CompareNames(a.ShownName, b.ShownName));
        foreach (ListFolder folder in inside)
        {
            lines.Add(new ListAction(indent + folder.ShownName, () => choose(folder.Id)));
            AddLinesInside(folder.Id, indent + "    ", without, choose, lines);
        }
    }

    // Asks the name of a new folder, then makes it with these objects in it.
    private void AskNewFolder(string? parentId, IReadOnlyList<string> ids)
    {
        AskName("Name of the new folder", "", name =>
        {
            ListFolder folder = new ListFolder(StableIds.NewFolderId(), kind.FolderKey, name) { ParentId = parentId };
            if (kind.Memory.FirstGrouping != ObjectListKind.MyFolders && kind.Memory.SecondGrouping != ObjectListKind.MyFolders)
            {
                kind.Memory.FirstGrouping = ObjectListKind.MyFolders;  // else the new folder would not be seen
            }

            RunFolderCommand(new AddFolderCommand(folder, ids));
        });
    }

    // Returns true when done.
    private bool PutInFolder(IReadOnlyList<string> ids, string? folderId)
    {
        return RunFolderCommand(new PlaceInFolderCommand(ids, folderId));
    }

    private void RemoveFolder(ListFolder folder)
    {
        RunFolderCommand(new RemoveFolderCommand(folder.Id));
    }

    // Runs a folder command, tells the result and shows the list again. Returns true when done.
    private bool RunFolderCommand(IFolderCommand command)
    {
        string? problem = kind.Folders!.Run(command);
        kind.Report(command.Name + ": " + (problem ?? kind.Folders.DoneNote));
        ReadRows();
        Show();
        return problem == null;
    }

    // Shows the line under the list where a name is typed: Enter or "OK"
    // uses it, Escape or "Cancel" closes the line.
    private void AskName(string question, string start, Action<string> use)
    {
        TextBox box = new TextBox { Text = start, MinWidth = 140 };
        Button ok = new Button { Content = "OK" };
        Button cancel = new Button { Content = "Cancel" };
        Action close = () =>
        {
            nameLine.IsVisible = false;
            nameLine.Children.Clear();
            list.Focus();
        };
        Action accept = () =>
        {
            string name = (box.Text ?? "").Trim();
            if (name.Length > 0)
            {
                close();
                use(name);
            }
        };
        ok.Click += (sender, e) => accept();
        cancel.Click += (sender, e) => close();
        box.KeyDown += (sender, e) =>
        {
            if (e.Key == Key.Enter || e.Key == Key.Escape)
            {
                e.Handled = true;  // else Escape would close the whole window
                Action answer = e.Key == Key.Enter ? accept : close;
                answer();
            }
        };

        DockPanel line = new DockPanel { HorizontalSpacing = 6 };
        DockPanel.SetDock(cancel, Dock.Right);
        DockPanel.SetDock(ok, Dock.Right);
        line.Children.Add(cancel);
        line.Children.Add(ok);
        line.Children.Add(box);
        nameLine.Children.Clear();
        nameLine.Children.Add(new TextBlock { Text = question, VerticalAlignment = VerticalAlignment.Center });
        nameLine.Children.Add(line);
        nameLine.IsVisible = true;
        box.Focus();
        box.SelectAll();
    }

    // The folders of this list that are shown: all of them, or those that are not hidden (nor in a hidden one).
    private List<ListFolder> VisibleFolders(FolderBook book)
    {
        return book.FoldersOf(kind.FolderKey).FindAll(folder => ShowsHidden || !IsInHiddenFolder(folder.Id));
    }

    // True when a folder, or one it lies in, is hidden.
    private bool IsInHiddenFolder(string? folderId)
    {
        FolderBook? book = kind.Folders?.Folders;
        for (ListFolder? folder = book?.Find(folderId); folder != null; folder = book!.Find(folder.ParentId))
        {
            if (folder.Hidden)
            {
                return true;
            }
        }

        return false;
    }
}
