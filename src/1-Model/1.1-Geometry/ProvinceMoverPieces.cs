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

    private static bool IsOnOutlines(IReadOnlyList<IReadOnlyList<Position>> outlines, Position where, double tolerance)
    {
        foreach (IReadOnlyList<Position> outline in outlines)
        {
            // Stored outlines do not repeat their first position: close them here.
            List<Position> closed = new List<Position>(outline);
            closed.Add(outline[0]);
            if (OutlineFitter.DistanceToOutline(closed, where) <= tolerance)
            {
                return true;
            }
        }

        return false;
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
