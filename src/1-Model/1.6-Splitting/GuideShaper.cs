// GuideShaper.cs
//
// WHAT: turns a traced border (grid corners, a staircase) into a guide: a
// rough line like one drawn by hand, which a border style then makes
// natural (spec 4.1).
//   - Coast ends: a border's end on the coast is a grid corner, up to a
//     cell away from the real outline. It is moved onto the nearest point
//     of the outline, so the border meets the coast exactly and the
//     outline never changes shape (a point is only added on it). If the
//     last step towards that point would cross the outline elsewhere (a
//     sharp bend of the coast), the step starts from an earlier corner.
//   - Simplifying: the staircase is simplified (Douglas-Peucker, D.
//     Douglas and T. Peucker 1973, LineSimplifier in 1.1) with a tolerance
//     of 1.5 cells, as in the prototype. A closed loop is simplified in two
//     halves, so it keeps its area (prototype lesson).
//
// WHY: a styled line follows its guide's general course; a staircase guide
// would give staircase borders.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Splitting;

/// <summary>Makes guides from traced borders (see the file header).</summary>
public static class GuideShaper
{
    /// <summary>The simplifying tolerance, in cells.</summary>
    public const double ToleranceInCells = 1.5;

    /// <summary>Moves a coast end onto the outline (see the file header).</summary>
    /// <param name="line">The border's positions, at least 2; changed in place.</param>
    /// <param name="atStart">True for the first end, false for the last.</param>
    /// <param name="outlines">The split province's outlines.</param>
    /// <returns>How many corners next to the end were dropped (0 in most cases).</returns>
    public static int PutEndOnCoast(List<Position> line, bool atStart, IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(outlines);
        int end = atStart ? 0 : line.Count - 1;
        Position onCoast = NearestOnOutlines(line[end], outlines);
        line[end] = onCoast;
        int dropped = 0;

        // Drop the corners next to the end while the step to the end crosses the outline.
        while (line.Count > 2)
        {
            int neighbour = atStart ? 1 : line.Count - 2;
            if (!CrossesOutline(line[neighbour], onCoast, outlines))
            {
                break;
            }

            line.RemoveAt(neighbour);
            dropped++;
        }

        return dropped;
    }

    /// <summary>Simplifies a piece of guide (see the file header).</summary>
    /// <param name="line">The positions, at least 2.</param>
    /// <param name="cellSize">The grid's cell size, in map units.</param>
    /// <returns>A new, shorter list with the same ends.</returns>
    public static List<Position> Simplify(List<Position> line, double cellSize)
    {
        ArgumentNullException.ThrowIfNull(line);
        double tolerance = ToleranceInCells * cellSize;
        bool closed = line.Count > 3 && line[0] == line[line.Count - 1];
        if (!closed)
        {
            return LineSimplifier.Simplify(line, tolerance);
        }

        int half = line.Count / 2;
        List<Position> result = LineSimplifier.Simplify(line.GetRange(0, half + 1), tolerance);
        List<Position> second = LineSimplifier.Simplify(line.GetRange(half, line.Count - half), tolerance);
        result.AddRange(second.GetRange(1, second.Count - 1));
        return result;
    }

    /// <summary>The nearest point on any of the outlines.</summary>
    /// <param name="where">A position.</param>
    /// <param name="outlines">Outlines; each last position connects back to the first.</param>
    /// <returns>The nearest point.</returns>
    public static Position NearestOnOutlines(Position where, IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        Position best = where;
        double bestDistance = double.MaxValue;
        foreach (IReadOnlyList<Position> ring in outlines)
        {
            // The last position connects back to the first (outlines may or may not repeat it).
            for (int i = 0; i < ring.Count; i++)
            {
                Position a = ring[i];
                Position b = ring[(i + 1) % ring.Count];
                Position closest = SegmentMath.PointAt(a, b, SegmentMath.ClosestParameter(where, a, b));
                double distance = SegmentMath.Distance(where, closest);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = closest;
                }
            }
        }

        return best;
    }

    // True when the step from a position to a point ON the outline crosses
    // the outline before reaching that point.
    private static bool CrossesOutline(Position from, Position onCoast, IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        foreach (IReadOnlyList<Position> ring in outlines)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                if (SegmentMath.TryCrossing(from, onCoast, ring[i], ring[(i + 1) % ring.Count], out SegmentCrossing crossing)
                    && crossing.TOnFirst < 1 - 1e-9)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
