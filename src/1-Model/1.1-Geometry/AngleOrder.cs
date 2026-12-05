// AngleOrder.cs
//
// WHAT: sorts the borders leaving a junction point by their direction, going
// round the point like the hand of a clock turning backwards (from the
// direction "X growing", through "Y growing", and so on).
//
// WHY: to walk round a closed area (FaceFinder.cs), we must know, at each
// junction, which border comes "next" around the point. That needs the
// borders around each junction in angle order.
//
// WHY NO ARCTANGENT: CLAUDE.md rule 7 (plain arithmetic, identical results on
// Windows and macOS). Instead of computing angles, two directions are
// compared in two stages:
//   1. Which half of the circle is the direction in? Half 0 holds the
//      directions with Y > 0, plus the direction straight along +X; half 1
//      holds the rest. Every direction of half 0 comes before half 1.
//   2. Inside one half, the sign of the cross product says which of the two
//      directions comes first (positive: the first one does).
// Source: the standard "compare by half-plane, then cross product" method,
// for example in the competitive-programming literature on polar sorting
// (cp-algorithms.com, "Sorting points by polar angle").

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Sorts the border steps leaving one junction by direction (see the file header).</summary>
internal static class AngleOrder
{
    /// <summary>
    /// The direction in which a step leaves its first position: from that
    /// position to the next one along the walk.
    /// </summary>
    /// <param name="graph">The graph holding the border.</param>
    /// <param name="step">The step (a border walked forwards or backwards).</param>
    /// <returns>The direction as a position difference (X, Y).</returns>
    public static Position LeavingDirection(BorderGraph graph, BorderStep step)
    {
        Border border = graph.GetBorder(step.BorderId);
        Position start;
        Position next;
        if (!step.Reversed)
        {
            start = graph.GetPoint(border.StartPointId).Position;
            next = border.InnerLine.Count > 0 ? border.InnerLine[0] : graph.GetPoint(border.EndPointId).Position;
        }
        else
        {
            start = graph.GetPoint(border.EndPointId).Position;
            int last = border.InnerLine.Count - 1;
            next = last >= 0 ? border.InnerLine[last] : graph.GetPoint(border.StartPointId).Position;
        }

        return new Position(next.X - start.X, next.Y - start.Y);
    }

    /// <summary>Sorts steps that all leave the same point, by direction (see the file header).</summary>
    /// <param name="graph">The graph holding the borders.</param>
    /// <param name="steps">The steps, sorted in place.</param>
    public static void Sort(BorderGraph graph, List<BorderStep> steps)
    {
        // The directions are computed once, not at every comparison.
        Dictionary<BorderStep, Position> directions = new Dictionary<BorderStep, Position>();
        foreach (BorderStep step in steps)
        {
            directions[step] = LeavingDirection(graph, step);
        }

        steps.Sort((first, second) => Compare(directions[first], directions[second], first, second));
    }

    /// <summary>Compares two directions by angle; the steps only break an exact tie.</summary>
    /// <param name="a">First direction.</param>
    /// <param name="b">Second direction.</param>
    /// <param name="stepA">The step of the first direction.</param>
    /// <param name="stepB">The step of the second direction.</param>
    /// <returns>Negative if a comes first, positive if b does, 0 for the same step.</returns>
    public static int Compare(Position a, Position b, BorderStep stepA, BorderStep stepB)
    {
        int halfA = Half(a);
        int halfB = Half(b);
        if (halfA != halfB)
        {
            return halfA.CompareTo(halfB);
        }

        double cross = a.X * b.Y - a.Y * b.X;
        if (cross > 0)
        {
            return -1;
        }

        if (cross < 0)
        {
            return 1;
        }

        // Two borders leaving in exactly the same direction would overlap,
        // which a clean graph never has (step 2a). The ID only keeps the
        // sort well defined if a broken graph is ever given.
        int byId = string.CompareOrdinal(stepA.BorderId, stepB.BorderId);
        return byId != 0 ? byId : stepA.Reversed.CompareTo(stepB.Reversed);
    }

    // 0 for directions with Y > 0 or straight along +X, 1 for the others.
    private static int Half(Position direction)
    {
        if (direction.Y > 0 || (direction.Y == 0 && direction.X > 0))
        {
            return 0;
        }

        return 1;
    }
}
