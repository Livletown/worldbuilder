// ObjectBrowserDrag.cs (subset 3.5 Object lists)
//
// WHAT: another part of the ObjectBrowser class ("partial class"):
// dragging the selected objects (or one folder) onto a folder with the
// mouse. Dropped on a folder, or on an object lying in one, they go in that
// folder; dropped on an object that lies in none, they leave theirs.
//
// WHY NOT AVALONIA'S OWN DRAG AND DROP: it is made for exchanging things
// between programs. Inside one list, following the mouse is shorter, and
// works the same on Windows and macOS.
//
// A PRESS ON ONE OF SEVERAL SELECTED LINES waits for the release: the list
// would at once select that line only, and the drag would take one object
// instead of all.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>Dragging lines onto a folder (see the file header).</summary>
public sealed partial class ObjectBrowser
{
    // How far the mouse must move, in pixels, before a press becomes a drag.
    private const double DragDistance = 6;

    private Point? pressedAt;         // where the button went down on a line, or null
    private ListEntry? pressedEntry;  // that line
    private bool selectOnRelease;     // the press was kept from the list (see the file header)
    private bool dragging;

    // True when the list is grouped by "My folders": else an object dropped by
    // accident would change folder without anything to be seen.
    private bool ShowsFolders
    {
        get
        {
            ListMemory memory = kind.Memory;
            return kind.Folders != null && (memory.FirstGrouping == ObjectListKind.MyFolders
                || (memory.SecondGrouping == ObjectListKind.MyFolders && memory.FirstGrouping != ObjectListKind.NoGrouping));
        }
    }

    private void ConnectDrag()
    {
        list.AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
        list.AddHandler(PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel);
        list.AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel);
        list.PointerCaptureLost += (sender, e) => EndDrag();
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        EndDrag();
        ListEntry? entry = EntryAt(e.GetPosition(list));
        PointerPointProperties buttons = e.GetCurrentPoint(list).Properties;
        if (entry != null && buttons.IsRightButtonPressed && !SelectedEntries().Contains(entry))
        {
            list.SelectedIndex = shown.IndexOf(entry);  // the menu is about the line under the mouse
        }

        if (entry == null || !buttons.IsLeftButtonPressed || !ShowsFolders || kind.Actions == null || e.KeyModifiers != KeyModifiers.None
            || (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) != null)
        {
            return;
        }

        pressedAt = e.GetPosition(list);
        pressedEntry = entry;
        List<ListEntry> selected = SelectedEntries();
        if (selected.Count > 1 && selected.Contains(entry) && e.ClickCount == 1)
        {
            selectOnRelease = true;
            e.Handled = true;
            e.Pointer.Capture(list);
            list.Focus();
        }
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (pressedAt == null)
        {
            return;
        }

        Vector moved = e.GetPosition(list) - pressedAt.Value;
        if (!dragging && moved.Length > DragDistance)
        {
            dragging = true;
            e.Pointer.Capture(list);
            list.Cursor = new Cursor(StandardCursorType.DragMove);
        }

        if (dragging)
        {
            e.Handled = true;
            countText.Text = "Drop on: " + TargetWords(EntryAt(e.GetPosition(list)));
        }
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        ListEntry? pressed = pressedEntry;
        bool wasDragging = dragging;
        bool selectIt = selectOnRelease;
        EndDrag();
        if (wasDragging || selectIt)
        {
            e.Pointer.Capture(null);  // only when taken here: a button of the line (star, folding sign) needs its own to be clicked
        }

        if (wasDragging)
        {
            e.Handled = true;
            Drop(pressed!, EntryAt(e.GetPosition(list)));
        }
        else if (selectIt)
        {
            list.SelectedIndex = shown.IndexOf(pressed!);
        }
    }

    private void EndDrag()
    {
        if (dragging)
        {
            list.Cursor = Cursor.Default;
            dragging = false;
            ReportSelection();  // writes the count again
        }

        pressedAt = null;
        pressedEntry = null;
        selectOnRelease = false;
    }

    // Puts what was dragged where it was dropped (see the file header).
    private void Drop(ListEntry dragged, ListEntry? target)
    {
        if (target == null || target == dragged || (target.Row == null && target.Folder == null))
        {
            return;  // outside the lines, or on an automatic group: nothing moves
        }

        if (SelectedEntries().Count > 1 && SelectedEntries().Exists(entry => entry.Folder != null))
        {
            kind.Report("Drag one folder at a time, or only objects.");
            return;
        }

        string? folderId = target.Folder?.Id ?? kind.Folders!.Folders.PlaceOf(target.Row!.Id);
        if (dragged.Folder != null)
        {
            if (folderId != dragged.Folder.Id)
            {
                RunFolderCommand(new ChangeFolderCommand(dragged.Folder with { ParentId = folderId }, "Move folder"));
            }

            return;
        }

        // The press already selected the line dragged, unless it was one of several selected.
        IReadOnlyList<string> ids = SelectedIds;
        if (ids.Count > 0)
        {
            PutInFolder(ids, folderId);
        }
    }

    private string TargetWords(ListEntry? target)
    {
        if (target == null || (target.Row == null && target.Folder == null))
        {
            return "a folder";
        }

        ListFolder? folder = target.Folder ?? kind.Folders!.Folders.Find(kind.Folders.Folders.PlaceOf(target.Row!.Id));
        return folder == null ? "(no folder)" : folder.ShownName;
    }

    // The line under a point of the list, or null.
    private ListEntry? EntryAt(Point point)
    {
        Visual? under = list.GetVisualAt(point);
        return under?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as ListEntry;
    }
}
