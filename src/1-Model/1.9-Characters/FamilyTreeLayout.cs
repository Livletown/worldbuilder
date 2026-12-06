// FamilyTreeLayout.cs
//
// WHAT: places the boxes of a family tree around ONE person (the project
// owner's choice D2, CK3-like): ancestors above, descendants below,
// spouses to the right, brothers and sisters to the left. Clicking anyone
// in the window draws the tree again around them.
//
// HOW (four simple placements, each person at most once):
//   1. The person at X = 0, row 0; spouses at X = 1, 2... (by marriage
//      number); siblings at X = -1, -2... (by birth).
//   2. Ancestors as a "pedigree chart" (a binary tree upside down): in the
//      highest generation drawn, the slots are one box apart; each lower
//      ancestor sits midway between their two parents' slots. Ancestor
//      number i of generation g has their father at 2i and mother at
//      2i + 1 in generation g + 1 (the "Ahnentafel" numbering used by
//      genealogists since the 17th century). Adoptive parents of the
//      person go on the parents' row, to the right.
//   3. Descendants as a "tidy tree": each person is as wide as all their
//      descendants drawn together (at least one box), children side by
//      side from left to right by birth, each parent centred above their
//      children (the simple version of Reingold and Tilford's 1981 method;
//      it never lets two subtrees overlap, at the cost of some width).
//   4. Lines: for every two boxes that are parent and child, or spouses.
//
// SIZE LIMIT: at most MaxBoxes boxes (a few thousand characters per map,
// spec E2, but a tree of a whole dynasty would be unreadable and slow to
// draw); FamilyTree.CutShort then says some were left out.
//
// Plain arithmetic only (halves and whole numbers), so every computer
// gives the same picture (CLAUDE.md rule 7).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Places a family tree around one person (see the file header).</summary>
public static class FamilyTreeLayout
{
    /// <summary>The most boxes in one tree.</summary>
    public const int MaxBoxes = 400;

    /// <summary>The most generations drawn above or below the person.</summary>
    public const int MaxGenerations = 8;

    /// <summary>
    /// Lays out the tree.
    /// Example: <c>FamilyTreeLayout.Build(book, "ch-1", 3, 3)</c>: up to great-grandparents and great-grandchildren.
    /// </summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="focusId">The person in the middle.</param>
    /// <param name="generationsUp">How many generations of ancestors (0 to MaxGenerations; larger is cut).</param>
    /// <param name="generationsDown">How many generations of descendants (0 to MaxGenerations; larger is cut).</param>
    /// <returns>The tree; empty when the person is unknown.</returns>
    public static FamilyTree Build(CharacterBook book, string focusId, int generationsUp, int generationsDown)
    {
        ArgumentNullException.ThrowIfNull(book);
        Character? focus = book.Find(focusId);
        if (focus == null)
        {
            return new FamilyTree(new List<TreeBox>(), new List<TreeLine>(), false);
        }

        Placement placed = new Placement();
        placed.TryAdd(new TreeBox(focus.Id, 0, 0, TreeRole.Focus));
        PlaceSpousesAndSiblings(book, focus, placed);
        PlaceAncestors(book, focus, Math.Clamp(generationsUp, 0, MaxGenerations), placed);
        PlaceDescendants(book, focus, Math.Clamp(generationsDown, 0, MaxGenerations), placed);
        return new FamilyTree(placed.Boxes, FindLines(book, placed), placed.CutShort);
    }

    // Step 1: spouses to the right, siblings to the left.
    private static void PlaceSpousesAndSiblings(CharacterBook book, Character focus, Placement placed)
    {
        int right = 1;
        foreach (Marriage marriage in book.MarriagesOf(focus.Id))
        {
            if (placed.TryAdd(new TreeBox(marriage.OtherThan(focus.Id), right, 0, TreeRole.Spouse)))
            {
                right++;
            }
        }

        int left = -1;
        foreach (Character sibling in book.SiblingsOf(focus.Id))
        {
            if (placed.TryAdd(new TreeBox(sibling.Id, left, 0, TreeRole.Sibling)))
            {
                left--;
            }
        }
    }

    // Step 2: the pedigree chart, then the adoptive parents.
    private static void PlaceAncestors(CharacterBook book, Character focus, int generations, Placement placed)
    {
        // Each generation as a list of (Ahnentafel index within it, person or null).
        List<Character?[]> rows = new List<Character?[]> { new Character?[] { focus } };
        int highest = 0;
        for (int g = 1; g <= generations; g++)
        {
            Character?[] below = rows[g - 1];
            Character?[] row = new Character?[below.Length * 2];
            bool anyone = false;
            for (int i = 0; i < below.Length; i++)
            {
                row[2 * i] = below[i] == null ? null : book.Find(below[i]!.FatherId);
                row[2 * i + 1] = below[i] == null ? null : book.Find(below[i]!.MotherId);
                anyone = anyone || row[2 * i] != null || row[2 * i + 1] != null;
            }

            if (!anyone)
            {
                break;
            }

            rows.Add(row);
            highest = g;
        }

        // Slot of ancestor i in generation g: (i + 0.5) * 2^(highest - g) - 2^highest / 2,
        // so the highest generation is one box apart and the person sits at 0.
        double topWidth = Math.Pow(2, highest);
        double rightmost = 0;
        for (int g = 1; g <= highest; g++)
        {
            double slotWidth = Math.Pow(2, highest - g);
            for (int i = 0; i < rows[g].Length; i++)
            {
                Character? ancestor = rows[g][i];
                double x = (i + 0.5) * slotWidth - topWidth / 2;
                if (ancestor != null && placed.TryAdd(new TreeBox(ancestor.Id, x, -g, TreeRole.Ancestor)) && g == 1)
                {
                    rightmost = Math.Max(rightmost, x);
                }
            }
        }

        if (generations == 0)
        {
            return;
        }

        double next = rightmost + 1;
        foreach (string adoptiveId in focus.AdoptiveParentIds)
        {
            if (placed.TryAdd(new TreeBox(adoptiveId, next, -1, TreeRole.AdoptiveParent)))
            {
                next++;
            }
        }
    }

    // Step 3: the tidy tree of descendants.
    private static void PlaceDescendants(CharacterBook book, Character focus, int generations, Placement placed)
    {
        // First the tree itself: who is drawn under whom (each person once,
        // the first time they are met, walking generation by generation).
        Dictionary<string, List<string>> drawnChildren = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal) { focus.Id };
        List<string> generation = new List<string> { focus.Id };
        int counted = placed.Boxes.Count;
        for (int depth = 1; depth <= generations && generation.Count > 0; depth++)
        {
            List<string> nextGeneration = new List<string>();
            foreach (string parentId in generation)
            {
                List<string> children = new List<string>();
                foreach (Character child in ChildrenInOrder(book, parentId))
                {
                    if (counted < MaxBoxes && !placed.Has(child.Id) && taken.Add(child.Id))
                    {
                        children.Add(child.Id);
                        nextGeneration.Add(child.Id);
                        counted++;
                    }
                    else if (counted >= MaxBoxes)
                    {
                        placed.CutShort = true;
                    }
                }

                drawnChildren[parentId] = children;
            }

            generation = nextGeneration;
        }

        // Then the widths, deepest first, and the places, from the top down.
        Dictionary<string, double> widths = new Dictionary<string, double>(StringComparer.Ordinal);
        double width = WidthOf(focus.Id, drawnChildren, widths);
        PlaceChildren(focus.Id, -width / 2, 1, drawnChildren, widths, placed);
    }

    // Birth children and adopted children together, by birth.
    private static List<Character> ChildrenInOrder(CharacterBook book, string parentId)
    {
        List<Character> all = book.ChildrenOf(parentId, false);
        foreach (Character adopted in book.ChildrenOf(parentId, true))
        {
            int place = all.Count;
            while (place > 0 && CharacterBook.CompareByBirth(adopted, all[place - 1]) < 0)
            {
                place--;
            }

            all.Insert(place, adopted);
        }

        return all;
    }

    // A person's width: 1 with no child drawn, else the sum of the children's widths.
    // Walked with an explicit stack (deep families must not overflow it).
    private static double WidthOf(string rootId, Dictionary<string, List<string>> drawnChildren, Dictionary<string, double> widths)
    {
        Stack<(string Id, bool ChildrenDone)> stack = new Stack<(string, bool)>();
        stack.Push((rootId, false));
        while (stack.Count > 0)
        {
            (string id, bool childrenDone) = stack.Pop();
            List<string> children = drawnChildren.TryGetValue(id, out List<string>? found) ? found : new List<string>();
            if (!childrenDone)
            {
                stack.Push((id, true));
                foreach (string child in children)
                {
                    stack.Push((child, false));
                }

                continue;
            }

            double sum = 0;
            foreach (string child in children)
            {
                sum += widths[child];
            }

            widths[id] = Math.Max(1, sum);
        }

        return widths[rootId];
    }

    // Places the children of one person side by side under their span, then theirs.
    private static void PlaceChildren(string rootId, double rootLeft, int rootRow, Dictionary<string, List<string>> drawnChildren,
        Dictionary<string, double> widths, Placement placed)
    {
        Queue<(string Id, double Left, int Row)> queue = new Queue<(string, double, int)>();
        queue.Enqueue((rootId, rootLeft, rootRow));
        while (queue.Count > 0)
        {
            (string parentId, double left, int row) = queue.Dequeue();
            if (!drawnChildren.TryGetValue(parentId, out List<string>? children))
            {
                continue;
            }

            double start = left;
            foreach (string childId in children)
            {
                double childWidth = widths[childId];
                // X is a box's centre: the middle of the span its descendants take.
                double centre = start + childWidth / 2;
                placed.TryAdd(new TreeBox(childId, centre, row, TreeRole.Descendant));
                queue.Enqueue((childId, start, row + 1));
                start += childWidth;
            }
        }
    }

    // Step 4: the lines between boxes already placed.
    private static List<TreeLine> FindLines(CharacterBook book, Placement placed)
    {
        List<TreeLine> lines = new List<TreeLine>();
        foreach (TreeBox box in placed.Boxes)
        {
            Character character = book.Find(box.CharacterId)!;
            foreach (string? parentId in new[] { character.FatherId, character.MotherId })
            {
                if (parentId != null && placed.Has(parentId))
                {
                    lines.Add(new TreeLine(parentId, character.Id, TreeLineKind.Birth));
                }
            }

            foreach (string adoptiveId in character.AdoptiveParentIds)
            {
                if (placed.Has(adoptiveId))
                {
                    lines.Add(new TreeLine(adoptiveId, character.Id, TreeLineKind.Adoptive));
                }
            }
        }

        foreach (Marriage marriage in book.Marriages)
        {
            if (placed.Has(marriage.FirstId) && placed.Has(marriage.SecondId))
            {
                lines.Add(new TreeLine(marriage.FirstId, marriage.SecondId, TreeLineKind.Marriage));
            }
        }

        return lines;
    }

    // The boxes placed so far, each character at most once, at most MaxBoxes.
    private sealed class Placement
    {
        private readonly HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

        public List<TreeBox> Boxes { get; } = new List<TreeBox>();

        public bool CutShort { get; set; }

        public bool Has(string id)
        {
            return ids.Contains(id);
        }

        // Adds the box unless the person is already in the tree or the tree is full.
        public bool TryAdd(TreeBox box)
        {
            if (ids.Contains(box.CharacterId))
            {
                return false;
            }

            if (Boxes.Count >= MaxBoxes)
            {
                CutShort = true;
                return false;
            }

            ids.Add(box.CharacterId);
            Boxes.Add(box);
            return true;
        }
    }
}
