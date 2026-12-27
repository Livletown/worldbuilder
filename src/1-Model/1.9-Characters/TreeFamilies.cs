// TreeFamilies.cs
//
// WHAT: the family trees shown together in the window, each grown by its own
// TreeGrower:
//   - the tree around one person: a single family;
//   - the tree of an office (0.82.0): one family for each group of related
//     holders and claimants (SuccessionFamilies.cs), with the people in between.
// The steps (open, fold, reach) go to the family that shows the person.
//
// WHERE THE FAMILIES STAND: side by side, in the order of the first holder of
// each. The first holder of a family is on the same line as the holder they
// follow. So a dynasty goes down, the next one begins at its right where it
// ended, and presidents without family ties stand on one line, read like a text.
//
// NOBODY IS SHOWN TWICE: a person of one family is not opened in another one.
// Two families can only meet that way through people the user opened.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>One or several family trees shown together (see the file header).</summary>
internal sealed class TreeFamilies
{
    // The room between two families, in box widths.
    private const double FamilyGap = 0.6;

    private readonly CharacterBook book;
    private readonly List<TreeGrower> growers = new List<TreeGrower>();
    private readonly List<string> holders = new List<string>();

    private TreeFamilies(CharacterBook book)
    {
        this.book = book;
    }

    /// <summary>The tree around one person.</summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="tree">The tree of the start (FamilyTreeLayout.Build).</param>
    /// <returns>The single family.</returns>
    public static TreeFamilies AroundPerson(CharacterBook book, FamilyTree tree)
    {
        TreeFamilies families = new TreeFamilies(book);
        families.Add(tree);
        return families;
    }

    /// <summary>The trees of the holders of an office.</summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="functionId">The office.</param>
    /// <returns>One family for each group of related holders; none when nobody held the office.</returns>
    public static TreeFamilies OfOffice(CharacterBook book, string functionId)
    {
        TreeFamilies families = new TreeFamilies(book);
        families.holders.AddRange(SuccessionFamilies.PeopleOf(book, functionId));
        Queue<List<string>> groups = new Queue<List<string>>(SuccessionFamilies.Group(book, families.holders));
        while (groups.Count > 0)
        {
            List<string> related = groups.Dequeue();
            TreeBox first = new TreeBox(related[0], 0, 0, TreeRole.Focus);
            TreeGrower grower = families.Add(new FamilyTree(new List<TreeBox> { first }, new List<TreeLine>(), false));

            // The nearest holder first, each time: a later holder may be the link between two earlier ones.
            HashSet<string> waiting = new HashSet<string>(related, StringComparer.Ordinal);
            waiting.Remove(related[0]);
            while (waiting.Count > 0 && grower.ReachNearest(waiting, withSiblings: false, SuccessionFamilies.MostTies))
            {
                waiting.RemoveWhere(grower.Shows);
            }

            // No way left (it goes through someone shown in another family, or
            // the tree is full): they begin a family of their own, so that every holder is seen.
            if (waiting.Count > 0)
            {
                groups.Enqueue(related.FindAll(waiting.Contains));  // in the order of time again
            }
        }

        return families;
    }

    /// <summary>Does one step where the person is shown; "Reach" tries each family in turn.</summary>
    /// <param name="step">The step; nothing happens when it cannot be done.</param>
    public void Do(TreeStep step)
    {
        TreeGrower? home = growers.Find(grower => grower.Shows(step.CharacterId));
        switch (step.Kind)
        {
            case TreeStepKind.Open:
                home?.Open(step.CharacterId);
                break;
            case TreeStepKind.Fold:
                home?.Fold(step.CharacterId);
                break;
            default:
                for (int i = 0; i < growers.Count && home == null; i++)
                {
                    growers[i].Reach(step.CharacterId);
                    home = growers[i].Shows(step.CharacterId) ? growers[i] : null;
                }

                break;
        }
    }

    /// <summary>All the families, placed side by side (see the file header).</summary>
    /// <returns>The boxes (the very first person first), the lines, and who can be opened or folded.</returns>
    public GrownTree Result()
    {
        if (growers.Count == 1)
        {
            return growers[0].Result();
        }

        List<TreeBox> boxes = new List<TreeBox>();
        List<TreeLine> lines = new List<TreeLine>();
        Dictionary<string, int> hidden = new Dictionary<string, int>(StringComparer.Ordinal);
        Dictionary<string, int> through = new Dictionary<string, int>(StringComparer.Ordinal);
        Dictionary<string, int> rowOf = new Dictionary<string, int>(StringComparer.Ordinal);
        bool cutShort = false;
        double right = 0;  // the right end of the families already placed
        foreach (TreeGrower grower in growers)
        {
            GrownTree family = grower.Result();
            IReadOnlyList<TreeBox> theirs = family.Tree.Boxes;
            double left = 0;
            foreach (TreeBox box in theirs)
            {
                left = Math.Min(left, box.X);
            }

            // The very first person stays at X = 0, as in any other tree.
            double across = boxes.Count == 0 ? 0 : right + 1 + FamilyGap - left;
            int down = RowOfTheOneBefore(theirs[0].CharacterId, rowOf);
            foreach (TreeBox box in theirs)
            {
                TreeBox placed = box with { X = box.X + across, Row = box.Row + down };
                boxes.Add(placed);
                right = Math.Max(right, placed.X);
                rowOf[box.CharacterId] = placed.Row;
                hidden[box.CharacterId] = family.HiddenRelatives(box.CharacterId);
                through[box.CharacterId] = family.ReachedThrough(box.CharacterId);
            }

            lines.AddRange(family.Tree.Lines);
            cutShort = cutShort || family.Tree.CutShort;
        }

        return new GrownTree(new FamilyTree(boxes, lines, cutShort), hidden, through);
    }

    private TreeGrower Add(FamilyTree tree)
    {
        TreeGrower added = new TreeGrower(book, tree);
        added.ShownElsewhere = id => growers.Exists(other => other != added && other.Shows(id));
        growers.Add(added);
        return added;
    }

    // The row of the holder just before this one, 0 when there is none (or they are not shown).
    private int RowOfTheOneBefore(string holderId, Dictionary<string, int> rowOf)
    {
        int place = holders.IndexOf(holderId);
        return place <= 0 ? 0 : rowOf.GetValueOrDefault(holders[place - 1]);
    }
}
