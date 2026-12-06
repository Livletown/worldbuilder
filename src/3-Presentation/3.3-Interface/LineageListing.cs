// LineageListing.cs (subset 3.3 Interface)
//
// WHAT: the rows of lineage lists (format 1.14): one row per lineage, in
// the same shape as a character's row (CharacterRow), so the searchable
// list and the "choose" window of the characters serve lineages too:
//   - name: the label and the name ("House Valois");
//   - second part: when it was founded ("founded c. 987"), or "";
//   - third part: how many members it has ("12 members");
//   - search also looks in the older lineages' names and the notes.
// Sorted by full name.
//
// WHY APART FROM THE WINDOWS: the Lineages window, the "choose a lineage"
// window and the house view's "Go to..." show the same list; the rules
// are plain code, tested without a window.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Builds the rows of lineage lists (see the file header).</summary>
public static class LineageListing
{
    /// <summary>One row per lineage, sorted by full name.</summary>
    /// <param name="book">The characters and lineages.</param>
    /// <returns>A new list.</returns>
    public static List<CharacterRow> RowsOf(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<Lineage> lineages = new List<Lineage>(book.Lineages);
        lineages.Sort((a, b) => string.Compare(a.FullName, b.FullName, StringComparison.CurrentCultureIgnoreCase));
        List<CharacterRow> rows = new List<CharacterRow>(lineages.Count);
        foreach (Lineage lineage in lineages)
        {
            string founded = lineage.Founded.IsUnknown ? "" : "founded " + lineage.Founded.Shown;
            int members = book.MembersOf(lineage.Id).Count;
            string count = members == 1 ? "1 member" : members + " members";
            string search = lineage.Notes;
            foreach (string parentId in lineage.ParentIds())
            {
                search += " " + book.FindLineage(parentId)?.Name;
            }

            rows.Add(new CharacterRow(lineage.Id, lineage.FullName, founded, count, search));
        }

        return rows;
    }

    /// <summary>The rows of every lineage but some (for example the lineage being edited).</summary>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="leftOut">The IDs to leave out.</param>
    /// <returns>A new list.</returns>
    public static List<CharacterRow> RowsWithout(CharacterBook book, params string?[] leftOut)
    {
        List<CharacterRow> rows = RowsOf(book);
        rows.RemoveAll(row => Array.IndexOf(leftOut, row.Id) >= 0);
        return rows;
    }
}
