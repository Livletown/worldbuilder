// BorderJoiner.cs
//
// WHAT: the last step of adding a line: tidies the junction points that the
// line created. A junction no border uses is removed; a junction where
// exactly two borders meet (and nothing else) is removed too, and its two
// borders are joined back into one.
//
// WHY: while a line is added, junctions are made at every contact first and
// checked later. Some turn out to be useless, for example along a stretch
// where the new line was a double of an existing border (DuplicateFinder.cs):
// the existing border was cut there, the double was dropped, and the border
// would stay chopped into many short pieces for nothing.
//
// Points that existed before the line was drawn are NEVER removed, even with
// two borders: the user may have placed them on purpose.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Removes useless junctions created by one added line (see the file header).</summary>
internal static class BorderJoiner
{
    /// <summary>Tidies the junctions created by the current line, in creation order.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tracker">The record of the current line's changes.</param>
    public static void TidyCreatedPoints(BorderGraph graph, ChangeTracker tracker)
    {
        foreach (string pointId in new List<string>(tracker.CreatedPointIds))
        {
            if (!graph.HasPoint(pointId))
            {
                continue;
            }

            int degree = graph.DegreeOf(pointId);
            if (degree == 0)
            {
                graph.RemovePoint(pointId);
            }
            else if (degree == 2)
            {
                List<string> ids = new List<string>(graph.BorderIdsAt(pointId));
                // ids[0] == ids[1] would be a loop through this point: the
                // point is then its only junction and must stay.
                if (ids[0] != ids[1])
                {
                    // Ordered by position, not by (random) ID: see GeometricOrder.cs.
                    GeometricOrder.SortBorders(graph, ids);
                    TryJoin(graph, pointId, ids[0], ids[1], tracker);
                }
            }
        }
    }

    // Joins the two borders meeting at the junction into one. The joined
    // border keeps the ID of one that existed before (if any) AND that
    // border's direction, so a border cut and joined back is unchanged.
    private static void TryJoin(BorderGraph graph, string junctionId, string idA, string idB, ChangeTracker tracker)
    {
        bool keepB = !tracker.WasThereBefore(idA) && tracker.WasThereBefore(idB);
        Border kept = graph.GetBorder(keepB ? idB : idA);
        Border other = graph.GetBorder(keepB ? idA : idB);

        // Walk "first" towards the junction, then "second" away from it.
        // If the kept border ends at the junction it goes first, otherwise second.
        bool keptEndsHere = kept.EndPointId == junctionId;
        Border first = keptEndsHere ? kept : other;
        Border second = keptEndsHere ? other : kept;

        bool firstEndsHere = first.EndPointId == junctionId;
        string newStart = firstEndsHere ? first.StartPointId : first.EndPointId;
        List<Position> inner = new List<Position>(first.InnerLine);
        if (!firstEndsHere)
        {
            inner.Reverse();
        }

        inner.Add(graph.GetPoint(junctionId).Position);

        bool secondStartsHere = second.StartPointId == junctionId;
        string newEnd = secondStartsHere ? second.EndPointId : second.StartPointId;
        List<Position> innerSecond = new List<Position>(second.InnerLine);
        if (!secondStartsHere)
        {
            innerSecond.Reverse();
        }

        inner.AddRange(innerSecond);

        // A loop needs 2 inner positions to enclose an area (see Border.cs).
        if (newStart == newEnd && inner.Count < 2)
        {
            return;
        }

        tracker.RememberBorder(idA);
        tracker.RememberBorder(idB);
        graph.RemoveBorder(idA);
        graph.RemoveBorder(idB);
        graph.PutBorder(new Border(kept.Id, newStart, newEnd, inner, kept.Extras));
        graph.RemovePoint(junctionId);
    }
}
