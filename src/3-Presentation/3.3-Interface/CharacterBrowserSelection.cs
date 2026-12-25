// CharacterBrowserSelection.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharacterBrowser class ("partial class"): which
// rows are selected, how they are selected by code, and when the owner of
// the list is told.
//
// WHICH ROWS STAY SELECTED: a row hidden by a new search or filter is no
// longer selected, so an action never touches people who are not on
// screen. But after a CHANGE OF THE MAP the selected rows stay listed even
// when they no longer match (Reload): someone given a lineage while the
// list shows "No lineage" must not vanish while being edited.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Selection;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The selection of the searchable list (see the file header).</summary>
public sealed partial class CharacterBrowser
{
    /// <summary>The IDs of every selected row, in the list's order (at most one without a filter).</summary>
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
            filteredIds = null;
            Show();
        }

        showing = true;
        try
        {
            SelectInList(ids);
        }
        finally
        {
            showing = false;
        }

        ReportSelection();
    }

    // Selects the shown rows with these IDs, and scrolls to the first one.
    private void SelectInList(IReadOnlySet<string> ids)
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

        if (first >= 0)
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
