// OutlineFitter.cs
//
// WHAT: the arithmetic of "fit a moved province to its neighbours" (step 6b):
//   - Densify: add positions along long straight segments of an outline, so
//     that no two neighbouring positions are farther apart than a given step;
//   - SnapToBorders: move every position that lies within the fit distance
//     of an existing border onto that border;
//   - DistanceToOutline: how far a position is from a closed outline.
//
// WHY: a province dragged next to others never lands exactly against them:
// thin gaps and overlaps remain. Pulling the outline's positions onto the
// nearby borders closes them. Densifying first matters: a long straight
// segment has only its two ends, and a gap along its middle would stay open.
// What remains after snapping is only slivers between two snapped positions;
// ProvinceMover.cs hands those to the moved province ("gap rule").

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>Outline arithmetic for fitting a moved province (see the file header).</summary>
internal static class OutlineFitter
{
    /// <summary>
    /// Adds evenly spaced positions along every segment longer than the step.
    /// Example: the segment (0,0)-(10,0) with a step of 4 becomes
    /// (0,0), (3.33,0), (6.67,0), (10,0).
    /// </summary>
    /// <param name="outline">The positions, in order (a closed outline repeats its first position at the end).</param>
    /// <param name="step">The largest gap allowed between neighbouring positions, greater than 0.</param>
    /// <returns>A new list.</returns>
    public static List<Position> Densify(IReadOnlyList<Position> outline, double step)
    {
        List<Position> result = new List<Position>();
        if (outline.Count == 0)
        {
            return result;
        }

        result.Add(outline[0]);
        for (int i = 1; i < outline.Count; i++)
        {
            Position a = outline[i - 1];
            Position b = outline[i];
            int pieces = (int)Math.Ceiling(SegmentMath.Distance(a, b) / step);
            for (int k = 1; k < pieces; k++)
            {
                result.Add(SegmentMath.PointAt(a, b, (double)k / pieces));
            }

            result.Add(b);
        }

        return result;
    }

    /// <summary>
    /// Moves each position that lies within the fit distance of a junction
    /// or border onto it (the nearest junction first, as the pen does), and
    /// drops positions that land on the one before them.
    /// </summary>
    /// <param name="graph">The borders to fit to.</param>
    /// <param name="outline">A closed outline (first position repeated at the end).</param>
    /// <param name="fitDistance">How far a position may be pulled, greater than 0.</param>
    /// <returns>A new closed outline.</returns>
    public static List<Position> SnapToBorders(BorderGraph graph, IReadOnlyList<Position> outline, double fitDistance)
    {
        List<Position> result = new List<Position>();
        for (int i = 0; i < outline.Count; i++)
        {
            Position moved = SnapFinder.Find(graph, outline[i], fitDistance).Where;
            if (result.Count == 0 || result[result.Count - 1] != moved)
            {
                result.Add(moved);
            }
        }

        // Keep the outline closed even if its first position moved.
        if (result.Count > 1 && result[result.Count - 1] != result[0])
        {
            result.Add(result[0]);
        }

        return result;
    }

    /// <summary>The shortest distance from a position to any segment of an outline.</summary>
    /// <param name="outline">The outline's positions, in order.</param>
    /// <param name="where">The position.</param>
    /// <returns>The distance (0 on the outline).</returns>
    public static double DistanceToOutline(IReadOnlyList<Position> outline, Position where)
    {
        double best = double.MaxValue;
        for (int i = 0; i + 1 < outline.Count; i++)
        {
            best = Math.Min(best, SegmentMath.DistanceToSegment(where, outline[i], outline[i + 1]));
        }

        return best;
    }

    /// <summary>True when every corner of an area lies within a distance of an outline (a thin gap along it).</summary>
    /// <param name="area">The outlines of the area (outer one first).</param>
    /// <param name="outline">The outline the gap lies along.</param>
    /// <param name="distance">The largest distance allowed.</param>
    /// <returns>True for a thin gap.</returns>
    public static bool LiesAlong(IReadOnlyList<IReadOnlyList<Position>> area, IReadOnlyList<Position> outline, double distance)
    {
        BoundingBox near = BoundingBox.Around(outline).Grow(distance);
        foreach (IReadOnlyList<Position> ring in area)
        {
            foreach (Position corner in ring)
            {
                if (!near.Contains(corner) || DistanceToOutline(outline, corner) > distance)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
