// CharacterBrowserSelection.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharacterBrowser class ("partial class"): which
// rows are selected, how they are selected by code, and when the owner of
// the list is told.
//
// WHICH ROWS STAY SELECTED: a row hidden by a new search or filter is no
// longer selected, so an action never touches people who are not on
// screen. After a CHANGE OF THE MAP (Reload), a single selected row stays
// listed even when it no longer matches: someone given a lineage while the
// list shows "No lineage" must not vanish while being edited (but when a
// date used by the filter moved, and no typing waits to be saved, they go). Several
// selected rows get no such favour: those that no longer match are dropped,
// so "Remove these 50 characters" always means 50 people who match.
//
// A SINGLE ROW THAT COMES BACK is selected again: while "1050" is typed as
// a year, the list goes through the years 1, 10 and 105, when the person
// selected was not born. Choosing any row forgets the one that was hidden.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The selection of the searchable list (see the file header).</summary>
public sealed partial class CharacterBrowser
{
    /// <summary>The IDs of every selected row, in the list's order (at most one unless several can be selected).</summary>
    public IReadOnlyList<string> SelectedIds
    {
        get
        {
            List<string> ids = new List<string>();
            foreach (object? item in list.Selection.SelectedItems)
            {
                if (item is CharacterRow row)
                {
                    ids.Add(row.Id);
                }
            }

            return ids;
        }
    }

    /// <summary>
    /// Selects these rows and no others. When the search or the filter hides
    /// one of them, both are cleared, so that every selected row can be seen.
    /// </summary>
    /// <param name="ids">The rows' IDs (unknown ones are passed over; when none is known, nothing changes).</param>
    public void SelectRows(IReadOnlySet<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        int known = allRows.FindAll(row => ids.Contains(row.Id)).Count;
        if (known == 0)
        {
            return;
        }

        if (shown.FindAll(row => ids.Contains(row.Id)).Count < known)
        {
            searchBox.Text = "";
            filter?.Clear();
            ReadRows();
            Show();
        }

        showing = true;
        try
        {
            SelectInList(ids, null);
        }
        finally
        {
            showing = false;
        }

        ReportSelection();
    }

    // The rows to select after the list changed: those selected before or, when
    // none is, the single one hidden earlier, if it is back (see the file header).
    private IReadOnlySet<string> WithDroppedRow(HashSet<string> selected)
    {
        if (selected.Count == 0 && droppedId != null && shown.Exists(row => row.Id == droppedId))
        {
            return new HashSet<string>(StringComparer.Ordinal) { droppedId };
        }

        if (selected.Count == 1)
        {
            foreach (string id in selected)
            {
                droppedId = shown.Exists(row => row.Id == id) ? null : id;
            }
        }
        else if (selected.Count > 1)
        {
            droppedId = null;
        }

        return selected;
    }

    // The row from which Shift+click selects a range (the last one clicked), or null.
    private string? AnchorId
    {
        get
        {
            int index = list.Selection.AnchorIndex;
            return index >= 0 && index < shown.Count ? shown[index].Id : null;
        }
    }

    // Selects the shown rows with these IDs. "anchorId" is the row clicked
    // last, kept as the start of the next Shift+click; null when the rows
    // are chosen by code. Scrolls to the first row, except when the user is
    // picking several: the list would jump away from where they are.
    private void SelectInList(IReadOnlySet<string> ids, string? anchorId)
    {
        int first = -1;
        using (list.Selection.BatchUpdate())
        {
            list.Selection.Clear();
            for (int i = 0; i < shown.Count; i++)
            {
                if (ids.Contains(shown[i].Id))
                {
                    list.Selection.Select(i);
                    first = first < 0 ? i : first;
                }
            }
        }

        int anchor = anchorId == null ? -1 : shown.FindIndex(row => row.Id == anchorId);
        if (anchor >= 0)
        {
            list.Selection.AnchorIndex = anchor;
        }

        if (first >= 0 && (ids.Count == 1 || anchorId == null))
        {
            list.ScrollIntoView(first);
        }
    }

    // "12 of 300 character(s), 5 selected".
    private void ShowCount(int selectedCount)
    {
        string count = shown.Count == allRows.Count
            ? allRows.Count + " " + noun + "(s)"
            : shown.Count + " of " + allRows.Count + " " + noun + "(s)";
        if (filteredAliveAt != null)
        {
            count += ", ages at " + CharacterDate.NumberText(filteredAliveAt.Value);  // the details tell the age at the date shown
        }

        countText.Text = selectedCount > 1 ? count + ", " + selectedCount + " selected" : count;
    }

    private void ReportSelection()
    {
        List<string> ids = new List<string>(SelectedIds);
        ShowCount(ids.Count);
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
