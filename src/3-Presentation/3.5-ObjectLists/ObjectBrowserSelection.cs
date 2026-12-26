// ObjectBrowserSelection.cs (subset 3.5 Object lists)
//
// WHAT: another part of the ObjectBrowser class ("partial class"): which
// lines are selected, and when the owner of the list is told.
//
// A SELECTED HEADING STANDS FOR EVERYTHING UNDER IT, folded or not (where
// several objects can be selected): a click on "France (12)" selects 12.
//
// WHICH OBJECTS STAY SELECTED: one hidden by a new search or filter is no
// longer selected, so an action never touches objects that are not on
// screen or counted in a heading. After a CHANGE OF THE MAP (Reload), a
// single selected object stays listed even when it no longer matches:
// someone given a lineage while the list shows "No lineage" must not vanish
// while being edited (but when a date used by the filter moved, and no
// typing waits to be saved, it goes). Several selected objects get no such
// favour, so "Remove these 50 characters" always means 50 that match.
//
// A SINGLE OBJECT THAT COMES BACK is selected again: while "1050" is typed
// as a year, the list goes through the years 1, 10 and 105, when the person
// selected was not born. Choosing any line forgets the one that was hidden.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>The selection of the list (see the file header).</summary>
public sealed partial class ObjectBrowser
{
    private string? droppedId;                              // the selected object last hidden (see the file header)
    private IReadOnlyList<string> reportedIds = Array.Empty<string>();  // the selected objects last told to the owner

    /// <summary>True when any line is selected, also the heading of an empty folder.</summary>
    public bool HasSelection
    {
        get { return list.Selection.Count > 0; }
    }

    /// <summary>The selected object (the highest one in the list when there are several), or null.</summary>
    public ObjectRow? SelectedRow
    {
        get
        {
            IReadOnlyList<string> ids = SelectedIds;
            return ids.Count == 0 ? null : allRows.Find(row => row.Id == ids[0]);
        }
    }

    /// <summary>The IDs of every selected object, in the list's order, each once.</summary>
    public IReadOnlyList<string> SelectedIds
    {
        get
        {
            List<string> ids = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ListEntry entry in SelectedEntries())
            {
                if (entry.Row != null && seen.Add(entry.Row.Id))
                {
                    ids.Add(entry.Row.Id);
                }
                else if (entry.Row == null && kind.Several)
                {
                    ids.AddRange(NotSeenYet(entry.IdsInside, seen));
                }
            }

            return ids;
        }
    }

    /// <summary>
    /// Selects these objects and no others. When the search, the filter, a
    /// folded heading or "hidden" keeps one of them off the list, that is
    /// undone, so that every selected object can be seen.
    /// </summary>
    /// <param name="ids">The objects' IDs (unknown ones are passed over; when none is known, nothing changes).</param>
    public void SelectRows(IReadOnlySet<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        List<ObjectRow> known = allRows.FindAll(row => ids.Contains(row.Id));
        if (known.Count == 0)
        {
            return;
        }

        MakeVisible(known);
        showing = true;
        try
        {
            HashSet<string> wanted = new HashSet<string>(ids, StringComparer.Ordinal);
            SelectLines(entry => entry.Row != null && wanted.Remove(entry.Row.Id), null);  // only the first line of each
        }
        finally
        {
            showing = false;
        }

        ReportSelection();
    }

    // Undoes what keeps these rows off the list (see SelectRows).
    private void MakeVisible(List<ObjectRow> rows)
    {
        List<ObjectRow> left = RowsToShow(null);
        HashSet<string> leftIds = new HashSet<string>(left.ConvertAll(row => row.Id), StringComparer.Ordinal);
        if (!rows.TrueForAll(row => leftIds.Contains(row.Id)))
        {
            kind.Memory.ShowHidden = kind.Memory.ShowHidden || rows.Exists(IsHidden);
            showing = true;
            showHidden.IsChecked = kind.Memory.ShowHidden;
            showing = false;
            searchBox.Text = "";
            filter?.Clear();
            ReadRows();
            Show();
        }

        // Unfolds each heading over a row that has no line of its own yet; a
        // heading inside it appears then, so this goes on until none is left.
        bool unfolded = true;
        while (unfolded)
        {
            unfolded = false;
            HashSet<string> missing = new HashSet<string>(rows.ConvertAll(row => row.Id), StringComparer.Ordinal);
            missing.ExceptWith(shown.FindAll(entry => entry.Row != null).ConvertAll(entry => entry.Row!.Id));
            foreach (ListEntry entry in shown.FindAll(entry => entry.IsFolded && missing.Overlaps(entry.IdsInside)))
            {
                unfolded = FoldedNow().Remove(entry.Key) || unfolded;
            }

            if (unfolded)
            {
                Show();
            }
        }
    }

    // Selects every line the search and the filter leave.
    private void SelectAllShown()
    {
        Show();  // a row kept listed by Reload although it no longer matches goes first
        list.Selection.SelectAll();
    }

    // The selected lines, from the top of the list to the bottom.
    private List<ListEntry> SelectedEntries()
    {
        List<ListEntry> entries = new List<ListEntry>();
        foreach (object? item in list.Selection.SelectedItems)
        {
            if (item is ListEntry entry)
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    private static List<string> NotSeenYet(IEnumerable<string> ids, HashSet<string> seen)
    {
        List<string> fresh = new List<string>();
        foreach (string id in ids)
        {
            if (seen.Add(id))
            {
                fresh.Add(id);
            }
        }

        return fresh;
    }

    // The user selected another line.
    private void OnSelectionChangedByUser()
    {
        if (!showing)
        {
            droppedId = null;  // the user chose: nothing hidden comes back any more
            ReportSelection();
        }
    }

    // What was selected before the lines are swapped: the lines' keys, the
    // objects selected by a line of their own, and the line clicked last.
    private sealed record SelectedLines(HashSet<string> Keys, HashSet<string> RowIds, string? AnchorKey);

    private SelectedLines RememberSelection()
    {
        HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> rowIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ListEntry entry in SelectedEntries())
        {
            keys.Add(entry.Key);
            if (entry.Row != null)
            {
                rowIds.Add(entry.Row.Id);
            }
        }

        int anchor = list.Selection.AnchorIndex;
        return new SelectedLines(keys, rowIds, anchor >= 0 && anchor < shown.Count ? shown[anchor].Key : null);
    }

    // Selects again what was selected before the lines were swapped: the same
    // lines, else (an object moved to another heading) its first line. When
    // nothing was, the single object hidden earlier, if it is back.
    private void PutSelectionBack(SelectedLines before)
    {
        HashSet<string> elsewhere = new HashSet<string>(before.RowIds, StringComparer.Ordinal);
        foreach (ListEntry entry in shown)
        {
            if (entry.Row != null && before.Keys.Contains(entry.Key))
            {
                elsewhere.Remove(entry.Row.Id);
            }
        }

        if (before.Keys.Count == 0 && droppedId != null)
        {
            elsewhere.Add(droppedId);
        }

        SelectLines(entry => before.Keys.Contains(entry.Key) || (entry.Row != null && elsewhere.Remove(entry.Row.Id)), before.AnchorKey);
        if (before.RowIds.Count == 1 && before.Keys.Count == 1)
        {
            droppedId = elsewhere.Count == 0 ? null : new List<string>(elsewhere)[0];
        }
        else if (before.Keys.Count > 0)
        {
            droppedId = null;
        }
    }

    // Selects the lines that pass a test. "anchorKey" is the line clicked
    // last, kept as the start of the next Shift+click; null when the lines
    // are chosen by code. Scrolls to the first line, except when the user is
    // picking several: the list would jump away from where they are.
    private void SelectLines(Func<ListEntry, bool> wanted, string? anchorKey)
    {
        int first = -1;
        int count = 0;
        int anchor = -1;
        using (list.Selection.BatchUpdate())
        {
            list.Selection.Clear();
            for (int i = 0; i < shown.Count; i++)
            {
                if (wanted(shown[i]))
                {
                    list.Selection.Select(i);
                    first = first < 0 ? i : first;
                    count++;
                }

                anchor = shown[i].Key == anchorKey ? i : anchor;
            }
        }

        if (anchor >= 0)
        {
            list.Selection.AnchorIndex = anchor;
        }

        if (first >= 0 && (count == 1 || anchorKey == null))
        {
            list.ScrollIntoView(first);
        }
    }

    // Writes the count, and tells the owner when other objects are selected.
    private void ReportSelection()
    {
        IReadOnlyList<string> ids = SelectedIds;
        string count = matchingCount == allRows.Count
            ? CountWords.Of(allRows.Count, kind.Noun)
            : matchingCount + " of " + CountWords.Of(allRows.Count, kind.Noun);
        count += filter?.CountNote ?? "";
        countText.Text = ids.Count > 1 ? count + ", " + ids.Count + " selected" : count;

        bool same = ids.Count == reportedIds.Count;
        for (int i = 0; same && i < ids.Count; i++)
        {
            same = ids[i] == reportedIds[i];
        }

        if (!same)
        {
            reportedIds = ids;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
