// FamilyTreeDescendants.cs
//
// WHAT: the other part of the FamilyTreeLayout class ("partial class"):
// step 3, the descendants below the person, as a "tidy tree" (see the
// header of FamilyTreeLayout.cs for the method and its source).
//   1. Who is drawn under whom: each person once, the first time they are
//      met, generation by generation, birth and adopted children by birth.
//   2. Each person's width: 1, or the sum of their drawn children's widths.
//   3. The places: children side by side under their parent's span, each
//      centred over their own span.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The descendants part of the family tree's layout (see the file header).</summary>
public static partial class FamilyTreeLayout
{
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
}
