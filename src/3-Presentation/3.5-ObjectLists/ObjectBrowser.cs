// ObjectBrowser.cs (subset 3.5 Object lists)
//
// WHAT: the list control every kind of object uses (README.md). From top
// to bottom: a search box; "Group by", "then by", "Sort by"; the filter,
// if any; the lines (ObjectTree.cs); how many there are, "Select all
// shown" and the "Actions" menu. It tells its owner:
//   - SelectionChanged: other objects are selected;
//   - Picked: an object was double-clicked, or Enter was pressed;
//   - StarClicked: an object's star was clicked (the owner changes the
//     object, then calls Reload).
//
// THE PARTS of this class: this file (what is shown), ObjectBrowserLayout.cs
// (the controls), ObjectBrowserSelection.cs (what is selected),
// ObjectBrowserActions.cs (the menu), ObjectBrowserKeys.cs (the keys),
// ObjectBrowserFolders.cs (folders), ObjectBrowserDrag.cs (dragging onto a folder).
//
// WHY A VIRTUALISING LIST: a map may hold thousands of objects; Avalonia's
// ListBox builds only the lines on screen, as long as it has a limited
// height (so it is NOT put inside a ScrollViewer).

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>The list control of every kind of object (see the file header).</summary>
public sealed partial class ObjectBrowser : UserControl
{
    private readonly ObjectListKind kind;
    private readonly IListFilter? filter;
    private List<ObjectRow> allRows = new List<ObjectRow>();
    private List<ListEntry> shown = new List<ListEntry>();   // the lines on the list, folded ones left out
    private int matchingCount;                               // objects left by the search and the filter, folded ones included
    private IReadOnlyList<ListGrouping> groupings = Array.Empty<ListGrouping>();
    private List<double?> datesShown = new List<double?>();  // the filter's dates when the rows were last read
    private string foldedSearch = "";                        // the search for which foldedWhileSearching holds
    private readonly HashSet<string> foldedWhileSearching = new HashSet<string>(StringComparer.Ordinal);
    private bool showing;                                    // true while the list or its choices are being set by code

    /// <summary>Creates the list, empty until <see cref="Reload"/>.</summary>
    /// <param name="kind">What it lists.</param>
    /// <param name="filter">A filter to show under the search box (also a Control), or null for none.</param>
    public ObjectBrowser(ObjectListKind kind, IListFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        this.kind = kind;
        this.filter = filter;
        MakeControls();
    }

    /// <summary>Raised when an object was double-clicked or Enter was pressed.</summary>
    public event EventHandler<ObjectRow>? Picked;

    /// <summary>Raised when other objects (or none) are selected.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Raised when an object's star is clicked.</summary>
    public event EventHandler<ObjectRow>? StarClicked;

    /// <summary>The objects shown now (not those under a folded heading), in order, each once.</summary>
    public IReadOnlyList<ObjectRow> ShownRows
    {
        get
        {
            List<ObjectRow> rows = new List<ObjectRow>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ListEntry entry in shown)
            {
                if (entry.Row != null && seen.Add(entry.Row.Id))
                {
                    rows.Add(entry.Row);
                }
            }

            return rows;
        }
    }

    /// <summary>The lines shown now: headings and objects, in order.</summary>
    public IReadOnlyList<ListEntry> ShownEntries
    {
        get { return shown; }
    }

    /// <summary>The search text (setting it filters the list at once).</summary>
    public string SearchText
    {
        get
        {
            return searchBox.Text ?? "";
        }

        set
        {
            searchBox.Text = value;
            Show();  // at once: the box tells of its change a moment later
        }
    }

    /// <summary>Puts the keyboard in the search box (call once the window is shown).</summary>
    public void FocusSearch()
    {
        searchBox.Focus();
    }

    /// <summary>True while the lines of the list (not the search box) have the keyboard.</summary>
    public bool ListHasKeyboard
    {
        get { return list.IsKeyboardFocusWithin; }
    }

    /// <summary>Gives the keyboard back to the selected line, for a window that took the control out and put it back.</summary>
    public void FocusList()
    {
        FocusLineAgain();  // ObjectBrowserKeys.cs
    }

    /// <summary>True when an object has a line on the list now: selecting another one would clear the search or unhide folders.</summary>
    /// <param name="id">The object's ID.</param>
    /// <returns>True when it is shown.</returns>
    public bool IsShown(string id)
    {
        return shown.Exists(entry => entry.Row?.Id == id);
    }

    /// <summary>
    /// Reads the rows again after a change. The selected objects stay
    /// selected; a single one stays listed even when it no longer matches the
    /// search or the filter, unless a date used by the filter moved
    /// (ObjectBrowserSelection.cs says why).
    /// </summary>
    /// <param name="selectId">The object to select afterwards, or null to keep the selected ones.</param>
    /// <param name="selectedIsEdited">True while the selected object's details hold typing not saved yet: it then stays listed whatever changed.</param>
    public void Reload(string? selectId = null, bool selectedIsEdited = false)
    {
        List<double?> datesBefore = datesShown;
        ReadRows();
        bool dateMoved = false;  // the filter follows the date shown, and another one is shown now
        for (int i = 0; i < datesBefore.Count && i < datesShown.Count; i++)
        {
            dateMoved = dateMoved || datesShown[i] != datesBefore[i];
        }

        IReadOnlyList<string> selected = SelectedIds;
        Show(selected.Count == 1 && (!dateMoved || selectedIsEdited) ? selected[0] : null);
        if (selectId != null)
        {
            SelectRows(new HashSet<string>(StringComparer.Ordinal) { selectId });
        }
    }

    // Reads the rows, the filter's choices and the groupings from the map.
    private void ReadRows()
    {
        filter?.Follow();
        datesShown = new List<double?>(filter?.Dates ?? Array.Empty<double?>());
        allRows = kind.Rows();
        FillGroupings();
    }

    // Shows the rows left by the search, the filter and "Show hidden", plus
    // the one with the ID "alwaysListed". Swapping the lines clears and sets
    // the selection; the owner hears of it once, and only if it changed.
    private void Show(string? alwaysListed = null)
    {
        bool hadKeyboard = list.IsKeyboardFocusWithin;
        SelectedLines before = RememberSelection();
        List<ObjectRow> rows = RowsToShow(alwaysListed);
        matchingCount = rows.Count;
        FolderBook folders = kind.Folders?.Folders ?? FolderBook.Empty;
        ListGrouping? first = GroupingNamed(kind.Memory.FirstGrouping);
        ListGrouping? second = GroupingNamed(kind.Memory.SecondGrouping);
        bool byFolderFirst = first?.Name == ObjectListKind.MyFolders;
        showing = true;
        try
        {
            shown = ObjectTree.Build(
                ObjectListing.Sorted(rows, CurrentOrder()),
                first,
                first == null || second?.Name == first.Name ? null : second,
                FoldedNow(),
                byFolderFirst && !IsNarrowed ? VisibleFolders(folders) : Array.Empty<ListFolder>(),
                folders);
            list.Selection.Clear();  // else Avalonia searches the new list for each line selected: slow for thousands
            list.ItemsSource = shown;
            PutSelectionBack(before);
        }
        finally
        {
            showing = false;
        }

        if (hadKeyboard)
        {
            FocusLineAgain();  // ObjectBrowserKeys.cs
        }

        ShowWhatApplies();
        ReportSelection();
    }

    // The rows left by the search, the filter and "Show hidden" (see Show).
    private List<ObjectRow> RowsToShow(string? alwaysListed)
    {
        HashSet<string> matching = new HashSet<string>(StringComparer.Ordinal);
        foreach (ObjectRow row in ObjectListing.Matching(allRows, SearchText))
        {
            matching.Add(row.Id);
        }

        return allRows.FindAll(row => row.Id == alwaysListed
            || (matching.Contains(row.Id) && (filter == null || filter.Keeps(row)) && (ShowsHidden || !IsHidden(row))));
    }

    // True while a search or a filter leaves out rows.
    private bool IsNarrowed
    {
        get { return SearchText.Trim().Length > 0 || filter?.IsUsed == true; }
    }

    // True when hidden folders and objects are shown.
    private bool ShowsHidden
    {
        get { return kind.Memory.ShowHidden || kind.AppShowsHidden(); }
    }

    // An object is hidden by itself (where the kind follows that), or by a hidden folder it lies in.
    private bool IsHidden(ObjectRow row)
    {
        return (row.Hidden && kind.LeavesOutHidden) || IsInHiddenFolder(kind.Folders?.Folders.PlaceOf(row.Id));
    }

    // The folded headings. While searching, everything starts unfolded, so
    // that what is found is seen; what is folded then is forgotten afterwards.
    private HashSet<string> FoldedNow()
    {
        if (!IsNarrowed)
        {
            foldedWhileSearching.Clear();
            return kind.Memory.Folded;
        }

        if (foldedSearch != SearchText)
        {
            foldedSearch = SearchText;
            foldedWhileSearching.Clear();
        }

        return foldedWhileSearching;
    }

    // The grouping with a name, or null for "Nothing" (or one that is gone, such as a removed attribute).
    private ListGrouping? GroupingNamed(string name)
    {
        foreach (ListGrouping grouping in groupings)
        {
            if (grouping.Name == name)
            {
                return name == ObjectListKind.MyFolders ? ObjectTree.ByFolder(kind.Folders!.Folders, kind.FolderKey) : grouping;
            }
        }

        return null;
    }

    private ListOrder CurrentOrder()
    {
        foreach (ListOrder order in kind.Orders)
        {
            if (order.Name == kind.Memory.Order)
            {
                return order;
            }
        }

        return kind.Orders[0];
    }

    // Folds or unfolds a heading.
    private void SetFolded(ListEntry heading, bool folded)
    {
        bool changed = folded ? FoldedNow().Add(heading.Key) : FoldedNow().Remove(heading.Key);
        if (changed)
        {
            Show();
        }
    }
}
