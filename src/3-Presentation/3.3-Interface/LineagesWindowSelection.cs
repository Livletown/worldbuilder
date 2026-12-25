// LineagesWindowSelection.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineagesWindow class ("partial class"): the
// right side while several lineages are selected (0.58.0,
// SeveralSelected.cs), with the people and branches that would lose them.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The details of several lineages (see the file header).</summary>
public sealed partial class LineagesWindow
{
    private void ShowSelectionDetails(IReadOnlyList<string> selectedIds)
    {
        CharacterBook book = session.Editor.Characters;
        HashSet<string> selected = new HashSet<string>(selectedIds, StringComparer.Ordinal);
        HashSet<string> branches = new HashSet<string>(StringComparer.Ordinal);
        List<string> names = new List<string>();
        int members = 0;
        foreach (string id in selectedIds)
        {
            names.Add(book.FindLineage(id)?.FullName ?? "");
            members += book.MembersOf(id).Count;
            foreach (Lineage branch in book.BranchesOf(id))
            {
                branches.Add(branch.Id);
            }
        }

        branches.ExceptWith(selected);
        List<string> effects = new List<string>();
        if (members > 0)
        {
            effects.Add("people who would belong to no lineage: " + members);
        }

        if (branches.Count > 0)
        {
            effects.Add("younger lineages that would forget them: " + branches.Count);
        }

        SeveralSelected.Show(details, "lineages", names, effects, () => Run(new RemoveLineagesCommand(selectedIds)));
        details.Children.Add(problemText);
    }
}
