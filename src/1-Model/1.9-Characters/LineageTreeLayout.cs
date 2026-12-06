// LineageTreeLayout.cs
//
// WHAT: places the boxes of the house view (spec 4, "a dynasty of
// dynasties") around one lineage:
//   - every OLDER lineage it comes from, at any depth (above);
//   - every YOUNGER lineage that comes from it, at any depth (below);
//   - for a younger house born of two lineages, its OTHER older lineage
//     too (a "partner"), so the two parents of the house are both seen;
//     the partner's own family is not followed (click it to see it).
// At most MaxBoxes boxes; the rest is left out and CutShort says so.
//
// HOW (a "layered drawing", the method of Sugiyama, Tagawa and Toda,
// "Methods for visual understanding of hierarchical system structures",
// IEEE Transactions on Systems, Man and Cybernetics, 1981):
//   1. ROWS: each lineage goes one row below the LOWEST of its older
//      lineages in the view (the "longest path" from the top), so every
//      line goes downwards, even for a house whose two parents are of
//      different ages. The middle lineage's row is then called 0.
//   2. ORDER IN EACH ROW: lines cross less when each box sits under the
//      average place of its parents (going down) and above the average
//      place of its children (going up): the "barycentre" rule, repeated
//      a few times. Ties keep the order before, so the result is always
//      the same for the same lineages (plain arithmetic, rule 7).
//   3. Each row is centred on X = 0.
// Lineages are counted in tens or hundreds, so the plain loops are fast.
// Steps 2 and 3 are in the other part of this class, LineageTreeLayoutOrder.cs.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Lays out the house view (see the file header).</summary>
public static partial class LineageTreeLayout
{
    /// <summary>The most boxes drawn (a larger view would be unreadable anyway).</summary>
    public const int MaxBoxes = 300;

    /// <summary>Lays out the house view around one lineage.</summary>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="focusId">The lineage in the middle.</param>
    /// <returns>The boxes and lines (empty when there is no such lineage).</returns>
    public static LineageTree Build(CharacterBook book, string focusId)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindLineage(focusId) == null)
        {
            return LineageTree.Empty;
        }

        Dictionary<string, LineageRole> roles = new Dictionary<string, LineageRole>(StringComparer.Ordinal);
        List<string> order = new List<string>();  // the lineages in the order they were found
        bool cut = !Collect(book, focusId, roles, order);
        Dictionary<string, int> rows = Rows(book, order, roles);
        int focusRow = rows[focusId];
        List<List<string>> byRow = GroupByRow(order, rows);
        Dictionary<string, double> x = Arrange(book, byRow, roles);

        List<LineageBox> boxes = new List<LineageBox>();
        foreach (string id in order)
        {
            boxes.Add(new LineageBox(id, x[id], rows[id] - focusRow, roles[id]));
        }

        return new LineageTree(boxes, Lines(book, order, roles), cut);
    }

    // Finds the lineages to show (see the file header). False when the size limit was reached.
    private static bool Collect(CharacterBook book, string focusId, Dictionary<string, LineageRole> roles, List<string> order)
    {
        Add(focusId, LineageRole.Focus, roles, order);
        bool olderAllIn = CollectOlder(book, focusId, roles, order);
        bool youngerAllIn = CollectYounger(book, focusId, roles, order);
        return olderAllIn && youngerAllIn;
    }

    // Every older lineage, at any depth, walking up. False when one was left out.
    private static bool CollectOlder(CharacterBook book, string focusId, Dictionary<string, LineageRole> roles, List<string> order)
    {
        bool allIn = true;
        Queue<string> up = new Queue<string>();
        up.Enqueue(focusId);
        while (up.Count > 0)
        {
            foreach (string parentId in book.FindLineage(up.Dequeue())!.ParentIds())
            {
                if (roles.ContainsKey(parentId))
                {
                    continue;
                }

                if (Add(parentId, LineageRole.Older, roles, order))
                {
                    up.Enqueue(parentId);
                }
                else
                {
                    allIn = false;
                }
            }
        }

        return allIn;
    }

    // Every younger lineage, at any depth, walking down, with the other
    // parent of each two-parent house as a "partner". False when one was left out.
    private static bool CollectYounger(CharacterBook book, string focusId, Dictionary<string, LineageRole> roles, List<string> order)
    {
        bool allIn = true;
        Queue<string> down = new Queue<string>();
        down.Enqueue(focusId);
        while (down.Count > 0)
        {
            foreach (Lineage branch in book.BranchesOf(down.Dequeue()))
            {
                if (roles.TryGetValue(branch.Id, out LineageRole known) && known != LineageRole.Partner)
                {
                    continue;  // already seen (a house that comes from two lineages of this view)
                }

                roles.Remove(branch.Id);  // a partner that turns out to be younger is shown as younger
                order.Remove(branch.Id);
                if (!Add(branch.Id, LineageRole.Younger, roles, order))
                {
                    allIn = false;
                    continue;
                }

                down.Enqueue(branch.Id);
                foreach (string parentId in branch.ParentIds())
                {
                    if (!roles.ContainsKey(parentId) && !Add(parentId, LineageRole.Partner, roles, order))
                    {
                        allIn = false;
                    }
                }
            }
        }

        return allIn;
    }

    // Adds one lineage unless the view is full. False when it was not added.
    private static bool Add(string id, LineageRole role, Dictionary<string, LineageRole> roles, List<string> order)
    {
        if (order.Count >= MaxBoxes)
        {
            return false;
        }

        roles[id] = role;
        order.Add(id);
        return true;
    }

    // Step 1: each lineage one row below its lowest older lineage in the view.
    // The lineages are taken in an order where parents come first ("Kahn's
    // topological sort", A. B. Kahn, Communications of the ACM, 1962).
    private static Dictionary<string, int> Rows(CharacterBook book, List<string> order, Dictionary<string, LineageRole> roles)
    {
        Dictionary<string, int> waiting = new Dictionary<string, int>(StringComparer.Ordinal);
        Queue<string> ready = new Queue<string>();
        foreach (string id in order)
        {
            waiting[id] = ParentsInView(book, id, roles).Count;
            if (waiting[id] == 0)
            {
                ready.Enqueue(id);
            }
        }

        Dictionary<string, int> rows = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string id in order)
        {
            rows[id] = 0;
        }

        while (ready.Count > 0)
        {
            string id = ready.Dequeue();
            foreach (string childId in ChildrenInView(book, id, roles))
            {
                rows[childId] = Math.Max(rows[childId], rows[id] + 1);
                waiting[childId]--;
                if (waiting[childId] == 0)
                {
                    ready.Enqueue(childId);
                }
            }
        }

        // A partner (its own family not shown) sits just above its highest younger house.
        foreach (string id in order)
        {
            List<string> children = ChildrenInView(book, id, roles);
            if (roles[id] == LineageRole.Partner && children.Count > 0)
            {
                int highest = int.MaxValue;
                foreach (string childId in children)
                {
                    highest = Math.Min(highest, rows[childId]);
                }

                rows[id] = highest - 1;
            }
        }

        return rows;
    }

    // The lineages of each row, top row first, in the order they were found.
    private static List<List<string>> GroupByRow(List<string> order, Dictionary<string, int> rows)
    {
        int lowest = 0;
        foreach (int row in rows.Values)
        {
            lowest = Math.Max(lowest, row);
        }

        List<List<string>> byRow = new List<List<string>>();
        for (int row = 0; row <= lowest; row++)
        {
            byRow.Add(new List<string>());
        }

        foreach (string id in order)
        {
            byRow[rows[id]].Add(id);
        }

        return byRow;
    }

    // A line from each older lineage in the view to each younger one in the view.
    private static List<LineageLine> Lines(CharacterBook book, List<string> order, Dictionary<string, LineageRole> roles)
    {
        List<LineageLine> lines = new List<LineageLine>();
        foreach (string id in order)
        {
            bool fromTwo = book.FindLineage(id)!.SecondParentId != null;
            foreach (string parentId in ParentsInView(book, id, roles))
            {
                lines.Add(new LineageLine(parentId, id, fromTwo));
            }
        }

        return lines;
    }

    // The older lineages of one lineage that are in the view. A partner's
    // own older lineages are left out (its family is not followed).
    private static List<string> ParentsInView(CharacterBook book, string id, Dictionary<string, LineageRole> roles)
    {
        List<string> parents = new List<string>();
        if (roles[id] == LineageRole.Partner)
        {
            return parents;
        }

        foreach (string parentId in book.FindLineage(id)!.ParentIds())
        {
            if (roles.ContainsKey(parentId))
            {
                parents.Add(parentId);
            }
        }

        return parents;
    }

    // The younger lineages of one lineage that are in the view (the reverse of ParentsInView).
    private static List<string> ChildrenInView(CharacterBook book, string id, Dictionary<string, LineageRole> roles)
    {
        List<string> children = new List<string>();
        foreach (Lineage branch in book.BranchesOf(id))
        {
            if (roles.ContainsKey(branch.Id) && ParentsInView(book, branch.Id, roles).Contains(id))
            {
                children.Add(branch.Id);
            }
        }

        return children;
    }
}
