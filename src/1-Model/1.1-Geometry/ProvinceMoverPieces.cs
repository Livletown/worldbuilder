// ProvinceMoverPieces.cs
//
// WHAT: the second part of ProvinceMover ("partial class"): the small
// helpers of its steps 4 and 5: recognising the pieces of the new outline,
// removing a border with the points it leaves unused, and joining the
// pieces of the moved province that touch each other.
//
// WHY A SEPARATE FILE: ProvinceMover.cs reads as the five steps of a move;
// these helpers would hide them, and keep the file under 300 lines.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Helpers of ProvinceMover (see the file header).</summary>
internal static partial class ProvinceMover
{
    // After step 5, the moved province may be in several pieces that touch
    // each other: a thin gap given to it by the fit rule, or a part cut off
    // by a lone line it was dropped on, is a separate area, because a border
    // runs between it and the rest. Such pieces are merged back (their
    // shared borders removed, as ProvinceMerger does). Pieces that do not
    // touch (separated by a neighbour's land) stay separate provinces.
    // Every province ADDED by step 5 is a piece of the moved province: the
    // neighbours are never cut (step 4) and unclaimed areas stay empty.
    private static ProvinceChanges JoinTouchingPieces(BorderGraph graph, ProvinceStore store, string provinceId, ProvinceChanges changes)
    {
        List<string> pieces = new List<string>(changes.AddedProvinceIds);
        List<string> removedBorders = new List<string>(changes.Borders.RemovedBorderIds);
        List<string> removedPoints = new List<string>(changes.RemovedPointIds);
        bool progress = true;
        while (progress)
        {
            progress = false;
            for (int i = 0; i < pieces.Count; i++)
            {
                ProvinceChanges merged = ProvinceMerger.Merge(graph, store, provinceId, pieces[i]);
                if (!merged.WasRefused)
                {
                    removedBorders.AddRange(merged.Borders.RemovedBorderIds);
                    removedPoints.AddRange(merged.RemovedPointIds);
                    pieces.RemoveAt(i);
                    i--;
                    progress = true;
                }
            }
        }

        List<string> addedBorders = new List<string>();
        foreach (string id in changes.Borders.AddedBorderIds)
        {
            if (graph.HasBorder(id))
            {
                addedBorders.Add(id);
            }
        }

        AddLineResult borders = new AddLineResult(addedBorders, changes.Borders.ChangedBorderIds, removedBorders, changes.Borders.AddedPointIds);
        return new ProvinceChanges(pieces, changes.ChangedProvinceIds, changes.RemovedProvinceIds, borders, removedPoints);
    }

    // Stored outlines do not repeat their first position: copies closed
    // here once, so the checks below do not copy them again for every point.
    private static List<List<Position>> ClosedOutlines(IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        List<List<Position>> closed = new List<List<Position>>();
        foreach (IReadOnlyList<Position> outline in outlines)
        {
            List<Position> copy = new List<Position>(outline);
            copy.Add(outline[0]);
            closed.Add(copy);
        }

        return closed;
    }

    private static bool IsOnOutlines(List<List<Position>> closedOutlines, Position where, double tolerance)
    {
        foreach (List<Position> outline in closedOutlines)
        {
            if (OutlineFitter.DistanceToOutline(outline, where) <= tolerance)
            {
                return true;
            }
        }

        return false;
    }

    // True when the whole line lies within the tolerance (above 0, checked
    // by the caller) of one of the closed outlines. It is checked at its
    // positions and at points along each segment. Checking only the
    // positions is not enough: a straight piece from one side of a
    // neighbour to the other has both ends on its outline but its middle
    // deep inside. The points are "tolerance" apart, but at most 32 per
    // segment: zoomed far in, the tolerance is tiny and a long segment
    // would otherwise need many thousands of checks. 32 is still safe: a
    // piece crossing a neighbour lies deep inside it over a long stretch.
    private static bool AllOnOutlines(List<List<Position>> closedOutlines, List<Position> line, double tolerance)
    {
        if (!IsOnOutlines(closedOutlines, line[0], tolerance))
        {
            return false;
        }

        for (int i = 1; i < line.Count; i++)
        {
            double length = SegmentMath.Distance(line[i - 1], line[i]);
            int parts = Math.Min(MostChecksPerSegment, Math.Max(1, (int)Math.Ceiling(length / tolerance)));
            for (int k = 1; k <= parts; k++)
            {
                Position p = SegmentMath.PointAt(line[i - 1], line[i], (double)k / parts);
                if (!IsOnOutlines(closedOutlines, p, tolerance))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool AllOnOutline(List<Position> line, List<Position> outline, double tolerance)
    {
        foreach (Position p in line)
        {
            if (OutlineFitter.DistanceToOutline(outline, p) > tolerance)
            {
                return false;
            }
        }

        return true;
    }

    private static Position MiddleOfLongestSegment(List<Position> line)
    {
        int longest = 0;
        for (int i = 1; i + 1 < line.Count; i++)
        {
            if (SegmentMath.Distance(line[i], line[i + 1]) > SegmentMath.Distance(line[longest], line[longest + 1]))
            {
                longest = i;
            }
        }

        return SegmentMath.PointAt(line[longest], line[longest + 1], 0.5);
    }

    private static void AddOwner(ProvinceStore store, HashSet<string> owners, BorderStep step)
    {
        string? owner = store.OwnerOf(step);
        if (owner != null)
        {
            owners.Add(owner);
        }
    }

    private static void RemoveBorderAndLonePoints(BorderGraph graph, string borderId, List<string> removedPoints)
    {
        Border border = graph.GetBorder(borderId);
        graph.RemoveBorder(borderId);
        foreach (string pointId in new[] { border.StartPointId, border.EndPointId })
        {
            if (graph.HasPoint(pointId) && graph.DegreeOf(pointId) == 0)
            {
                graph.RemovePoint(pointId);
                removedPoints.Add(pointId);
            }
        }
    }
}
