// FamilyTreeLanes.cs
//
// WHAT: gives each family of a tree (parents and their children) its own
// height for the horizontal part of its lines ("lane"), when several
// families share the room between two generations.
//
// WHY: a grown tree (FamilyTreeGrowth) has several couples in one
// generation. With one height for all, the horizontal lines of two families
// lie on each other, and one can no longer tell whose child is whose.
//
// HOW: families from left to right, each in the first lane that is free at
// that place ("interval partitioning", the greedy method, which uses the
// fewest lanes possible).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>A lane: number <paramref name="Lane"/> (0 is the highest) of <paramref name="Count"/> above this row.</summary>
/// <param name="Lane">The lane's number.</param>
/// <param name="Count">How many lanes there are above this generation.</param>
public sealed record TreeLane(int Lane, int Count);

/// <summary>Gives lanes to the lines of a family tree (see the file header).</summary>
public static class FamilyTreeLanes
{
    // Less than half a box: two families whose lines nearly touch still get two lanes.
    private const double Gap = 0.2;

    private sealed class Span
    {
        public double Left { get; set; } = double.MaxValue;

        public double Right { get; set; } = double.MinValue;

        public List<TreeLine> Lines { get; } = new List<TreeLine>();

        public void Include(double x)
        {
            Left = Math.Min(Left, x);
            Right = Math.Max(Right, x);
        }
    }

    /// <summary>The lane of each line from a parent to a child.</summary>
    /// <param name="tree">The laid-out tree.</param>
    /// <returns>Each Birth or Adoptive line with its lane (marriages have none).</returns>
    public static Dictionary<TreeLine, TreeLane> Of(FamilyTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        Dictionary<string, TreeBox> boxes = new Dictionary<string, TreeBox>(StringComparer.Ordinal);
        foreach (TreeBox box in tree.Boxes)
        {
            boxes[box.CharacterId] = box;
        }

        Dictionary<TreeLine, TreeLane> lanes = new Dictionary<TreeLine, TreeLane>();
        foreach (List<Span> families in FamiliesByRow(tree, boxes).Values)
        {
            families.Sort((a, b) => a.Left != b.Left ? a.Left.CompareTo(b.Left) : a.Right.CompareTo(b.Right));
            List<double> laneEnds = new List<double>();
            List<int> chosen = new List<int>();
            foreach (Span family in families)
            {
                int lane = laneEnds.FindIndex(end => end + Gap < family.Left);
                if (lane < 0)
                {
                    lane = laneEnds.Count;
                    laneEnds.Add(0);
                }

                laneEnds[lane] = family.Right;
                chosen.Add(lane);
            }

            for (int i = 0; i < families.Count; i++)
            {
                foreach (TreeLine line in families[i].Lines)
                {
                    lanes[line] = new TreeLane(chosen[i], laneEnds.Count);
                }
            }
        }

        return lanes;
    }

    // The families whose children are in each row, with the width their lines take.
    private static Dictionary<int, List<Span>> FamiliesByRow(FamilyTree tree, Dictionary<string, TreeBox> boxes)
    {
        // The parents of each child, by birth and by adoption apart: "Birth ch-1 ch-2".
        Dictionary<(string Child, TreeLineKind Kind), string> parentsOf = new Dictionary<(string Child, TreeLineKind Kind), string>();
        foreach (TreeLine line in tree.Lines)
        {
            if (line.Kind != TreeLineKind.Marriage)
            {
                parentsOf[(line.ToId, line.Kind)] = parentsOf.GetValueOrDefault((line.ToId, line.Kind), line.Kind.ToString()) + " " + line.FromId;
            }
        }

        Dictionary<(string Parents, int Row), Span> spans = new Dictionary<(string Parents, int Row), Span>();
        Dictionary<int, List<Span>> byRow = new Dictionary<int, List<Span>>();
        foreach (TreeLine line in tree.Lines)
        {
            if (line.Kind == TreeLineKind.Marriage)
            {
                continue;
            }

            int row = boxes[line.ToId].Row;
            (string, int) family = (parentsOf[(line.ToId, line.Kind)], row);
            if (!spans.TryGetValue(family, out Span? span))
            {
                span = new Span();
                spans.Add(family, span);
                if (!byRow.TryGetValue(row, out List<Span>? list))
                {
                    list = new List<Span>();
                    byRow.Add(row, list);
                }

                list.Add(span);
            }

            span.Lines.Add(line);
            span.Include(boxes[line.FromId].X);
            span.Include(boxes[line.ToId].X);
        }

        return byRow;
    }
}
