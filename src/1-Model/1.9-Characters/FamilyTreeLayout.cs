// FamilyTreeLayout.cs
//
// WHAT: places the boxes of a family tree around ONE person (the project
// owner's choice D2, CK3-like): ancestors above, descendants below,
// spouses to the right, brothers and sisters to the left. This is the tree
// at the start; FamilyTreeGrowth.cs makes it grow from there.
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
// Step 3 (descendants) is in the other part of this class,
// FamilyTreeDescendants.cs.
//
// Plain arithmetic only (halves and whole numbers), so every computer
// gives the same picture (CLAUDE.md rule 7).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Places a family tree around one person (see the file header).</summary>
public static partial class FamilyTreeLayout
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
        return new FamilyTree(placed.Boxes, FindLines(book, placed.Boxes), placed.CutShort);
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
        List<Character?[]> rows = AncestorRows(book, focus, generations);
        int highest = rows.Count - 1;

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

        // Adoptive parents on the parents' row, right of the father and mother.
        double next = rightmost + 1;
        foreach (string adoptiveId in focus.AdoptiveParentIds)
        {
            if (placed.TryAdd(new TreeBox(adoptiveId, next, -1, TreeRole.AdoptiveParent)))
            {
                next++;
            }
        }
    }

    // The ancestors, generation by generation: row g holds 2^g places, in
    // Ahnentafel order (father of place i at 2i, mother at 2i + 1), null
    // where nobody is known. Row 0 is the person. Stops at the first
    // generation where nobody is known.
    private static List<Character?[]> AncestorRows(CharacterBook book, Character focus, int generations)
    {
        List<Character?[]> rows = new List<Character?[]> { new Character?[] { focus } };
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
        }

        return rows;
    }

    /// <summary>Step 4: the lines between the boxes of a tree (also used by TreeGrower).</summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="boxes">The boxes, each person once.</param>
    /// <returns>The lines.</returns>
    internal static List<TreeLine> FindLines(CharacterBook book, IReadOnlyList<TreeBox> boxes)
    {
        HashSet<string> placed = new HashSet<string>(StringComparer.Ordinal);
        foreach (TreeBox box in boxes)
        {
            placed.Add(box.CharacterId);
        }

        List<TreeLine> lines = new List<TreeLine>();
        foreach (TreeBox box in boxes)
        {
            Character character = book.Find(box.CharacterId)!;
            foreach (string? parentId in new[] { character.FatherId, character.MotherId })
            {
                if (parentId != null && placed.Contains(parentId))
                {
                    lines.Add(new TreeLine(parentId, character.Id, TreeLineKind.Birth));
                }
            }

            foreach (string adoptiveId in character.AdoptiveParentIds)
            {
                if (placed.Contains(adoptiveId))
                {
                    lines.Add(new TreeLine(adoptiveId, character.Id, TreeLineKind.Adoptive));
                }
            }
        }

        foreach (Marriage marriage in book.Marriages)
        {
            if (placed.Contains(marriage.FirstId) && placed.Contains(marriage.SecondId))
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
