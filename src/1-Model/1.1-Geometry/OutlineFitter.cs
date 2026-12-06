// OutlineFitter.cs
//
// WHAT: the arithmetic of "fit a moved province to its neighbours" (step 6b):
//   - Densify: add positions along long straight segments of an outline, so
//     that no two neighbouring positions are farther apart than a given step;
//   - FitToBorders: densify, then move every position that lies within the
//     fit distance of an existing border onto that border (the nearest
//     junction first, as the pen does), then take out again the added
//     positions that were not needed (0.17.1);
//   - DistanceToOutline: how far a position is from a closed outline.
//
// WHY: a province dragged next to others never lands exactly against them:
// thin gaps and overlaps remain. Pulling the outline's positions onto the
// nearby borders closes them. Densifying first matters: a long straight
// segment has only its two ends, and a gap along its middle would stay open.
// What remains after snapping is only slivers between two snapped positions;
// ProvinceMover.cs hands those to the moved province ("gap rule", LiesAlong).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Outline arithmetic for fitting a moved province (see the file header).</summary>
internal static class OutlineFitter
{
    /// <summary>Densify adds no more than about this many positions.</summary>
    public const int MaxDensePositions = 5000;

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
        // At most about MaxDensePositions new positions, whatever the zoom:
        // past that, the step grows (fitting a whole continent zoomed in
        // would otherwise make millions of positions).
        double length = 0;
        for (int i = 1; i < outline.Count; i++)
        {
            length += SegmentMath.Distance(outline[i - 1], outline[i]);
        }

        step = Math.Max(step, length / MaxDensePositions);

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
    /// Fits a closed outline to the borders near it: <see cref="Densify"/>
    /// (step: half the fit distance), then each position within the fit
    /// distance of a junction or border is moved onto it (a position that
    /// lands on the one before it is dropped). Last, the positions Densify
    /// added are taken out again where they were not pulled and their two
    /// neighbours were not pulled either. Such a position lies on a
    /// straight segment of the outline between two unmoved positions of that
    /// same segment, so taking it out leaves the drawn line exactly the same.
    /// Its neighbours may be taken out too: the nearest kept ones are still
    /// unmoved and on the same segment (the first and last positions are
    /// the original's, never taken out).
    /// WHY (0.17.1): without this, every move or resize with "Fit to
    /// neighbours" filled the borders with useless positions (a coast of
    /// 300 positions became one of 2,000 at a close zoom): bigger files,
    /// slower drawing, and the border no longer matched its styled line, so
    /// its recipe was lost and the next resize stretched it (RecipePieces.cs).
    /// </summary>
    /// <param name="graph">The borders to fit to.</param>
    /// <param name="outline">A closed outline (first position repeated at the end).</param>
    /// <param name="fitDistance">How far a position may be pulled, greater than 0.</param>
    /// <param name="movedAny">Set to true when at least one position was pulled.</param>
    /// <returns>A new closed outline.</returns>
    public static List<Position> FitToBorders(BorderGraph graph, IReadOnlyList<Position> outline, double fitDistance, out bool movedAny)
    {
        List<Position> dense = Densify(outline, fitDistance / 2);
        List<bool> added = AddedByDensify(outline, dense);
        NearbyElements nearby = new NearbyElements(graph, BoundingBox.Around(dense), fitDistance);
        List<Position> pulled = new List<Position>();
        List<bool> stayed = new List<bool>();
        movedAny = false;
        foreach (Position p in dense)
        {
            Position moved = nearby.Snap(p);
            pulled.Add(moved);
            stayed.Add(moved == p);
            movedAny = movedAny || moved != p;
        }

        List<Position> result = new List<Position>();
        for (int i = 0; i < pulled.Count; i++)
        {
            bool useless = i > 0 && i < pulled.Count - 1 && added[i] && stayed[i - 1] && stayed[i] && stayed[i + 1];
            if (!useless && (result.Count == 0 || result[result.Count - 1] != pulled[i]))
            {
                result.Add(pulled[i]);
            }
        }

        // Keep the outline closed even if its first position moved.
        if (result.Count > 1 && result[result.Count - 1] != result[0])
        {
            result.Add(result[0]);
        }

        return result;
    }

    // For each position of the densified outline: true when Densify added
    // it, false when it is one of the original outline's (Densify keeps
    // them all, in order, and adds positions only between them).
    private static List<bool> AddedByDensify(IReadOnlyList<Position> original, List<Position> dense)
    {
        List<bool> added = new List<bool>();
        int next = 0;
        foreach (Position p in dense)
        {
            if (next < original.Count && p == original[next])
            {
                added.Add(false);
                next++;
            }
            else
            {
                added.Add(true);
            }
        }

        return added;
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

    /// <summary>
    /// True for a thin gap along an outline: every corner of the area, and a
    /// position well inside it, lie within a distance of the outline. (The
    /// inside position matters: a wide bay can have all its corners on the
    /// outline and still be far from it in its middle.)
    /// </summary>
    /// <param name="area">The outlines of the area (outer one first).</param>
    /// <param name="inside">A position well inside the area (PolygonMath.InnerPosition).</param>
    /// <param name="outline">The outline the gap lies along.</param>
    /// <param name="distance">The largest distance allowed.</param>
    /// <returns>True for a thin gap.</returns>
    public static bool LiesAlong(IReadOnlyList<IReadOnlyList<Position>> area, Position inside, IReadOnlyList<Position> outline, double distance)
    {
        if (DistanceToOutline(outline, inside) > distance)
        {
            return false;
        }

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
