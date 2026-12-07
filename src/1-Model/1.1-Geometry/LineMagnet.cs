// LineMagnet.cs
//
// WHAT: a magnet for lines (December 2026). Given a line someone drew and
// some "target" lines already on the map (rivers, or province borders), the
// parts of the drawn line that run along a target are put EXACTLY on it:
// they pass through every one of its nodes, not a shortcut beside them.
// Examples: a border drawn along a river becomes the river's own line
// (river magnet); a river drawn along a coast follows the coast's nodes.
//
// HOW, in five steps:
//   1. the drawn line gets extra positions every half magnet distance, so
//      a long straight piece that runs along a target is noticed all along;
//   2. each position looks for the nearest point of a target within the
//      magnet distance (a "spot"); a spot near one of the target's nodes
//      (within a third of the distance) jumps onto that node exactly;
//   3. a run of positions that only CROSSES a target is let go: its spots
//      lie within 3 magnet distances of the run's first spot. Without this,
//      every river crossing a border would get a small kink along it. A
//      shallow crossing (about 30 degrees or less) spreads further, so it
//      is kept and the line follows the target for a short stretch. A run
//      that holds the line's first or last position is always kept, so the
//      ends of a line stick to a coast or a junction they stop near;
//   4. the result is built: free positions as drawn (the extra ones from
//      step 1 are dropped again), stuck positions on the target, and
//      between two spots the target's own nodes (unless the way along the
//      target is more than 4 magnet distances: then the spots are on far
//      parts of it, and the line goes straight). When two spots are on two
//      targets that meet at a node (two borders at a junction), the line
//      follows the first to that node, then the second;
//   5. stuck positions in the middle of a straight stretch of a target add
//      nothing and are removed.
//
// WHY A NEW FILE IN GEOMETRY: until December 2026 the magnet only worked for
// pen lines near rivers (RiverMagnet, subset 1.5), and only for the
// positions of the stroke, so long straight pieces cut corners and rivers
// never stuck to province nodes (the project owner's report). The same
// rules now serve both directions; only plain positions are needed, so it
// belongs here.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>A position of a pulled line, and whether it lies on a target line.</summary>
/// <param name="Where">The position, in map units.</param>
/// <param name="Stuck">True when it lies exactly on a target (and the line between two stuck positions follows the target).</param>
public readonly record struct MagnetPosition(Position Where, bool Stuck);

/// <summary>Pulls lines onto target lines (see the file header).</summary>
public static partial class LineMagnet
{
    /// <summary>A run of spots shorter than this many magnet distances is a crossing, not a stretch along a target.</summary>
    public const double CrossingRunDistances = 3.0;

    /// <summary>Between two spots on a target, the line follows it only if the way along it is at most this many magnet distances (else: a detour, the line goes straight).</summary>
    public const double LongestWalkDistances = 4.0;

    /// <summary>Pulls a line onto the targets near it.</summary>
    /// <param name="line">The drawn line, in map units.</param>
    /// <param name="targets">The target lines (each at least 2 positions; shorter ones are ignored).</param>
    /// <param name="distance">The magnet distance in map units, above 0.</param>
    /// <returns>The new line, with each position marked stuck or free. Example: a line 2 units beside a target, with a distance of 3, comes back on the target.</returns>
    public static List<MagnetPosition> Pull(IReadOnlyList<Position> line, IReadOnlyList<IReadOnlyList<Position>> targets, double distance)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(targets);
        if (!(distance > 0))
        {
            throw new ArgumentException("The magnet distance must be above 0.", nameof(distance));
        }

        List<DensePosition> dense = Densify(line, distance / 2);
        BoundingBox[] boxes = BoxesOf(targets, distance);
        Spot?[] spots = new Spot?[dense.Count];
        for (int i = 0; i < dense.Count; i++)
        {
            spots[i] = FindSpot(dense[i].Where, targets, boxes, distance);
        }

        ReleaseCrossings(spots, distance);
        List<Built> built = Build(dense, spots, targets, distance);
        return RemoveInlineSpots(built);
    }

    /// <summary>Just the positions of a pulled line.</summary>
    /// <param name="pulled">A result of <see cref="Pull"/>.</param>
    /// <returns>A new list of the positions.</returns>
    public static List<Position> PositionsOf(IReadOnlyList<MagnetPosition> pulled)
    {
        ArgumentNullException.ThrowIfNull(pulled);
        List<Position> result = new List<Position>(pulled.Count);
        foreach (MagnetPosition position in pulled)
        {
            result.Add(position.Where);
        }

        return result;
    }

    // Step 1: extra positions so that no piece is longer than "step".
    private static List<DensePosition> Densify(IReadOnlyList<Position> line, double step)
    {
        List<DensePosition> dense = new List<DensePosition>();
        for (int i = 0; i < line.Count; i++)
        {
            if (i > 0)
            {
                double length = SegmentMath.Distance(line[i - 1], line[i]);
                int pieces = (int)Math.Ceiling(length / step);
                for (int k = 1; k < pieces; k++)
                {
                    dense.Add(new DensePosition(SegmentMath.PointAt(line[i - 1], line[i], (double)k / pieces), true));
                }
            }

            dense.Add(new DensePosition(line[i], false));
        }

        return dense;
    }

    // Each target's box, grown by the distance: a quick test that skips far targets.
    private static BoundingBox[] BoxesOf(IReadOnlyList<IReadOnlyList<Position>> targets, double distance)
    {
        BoundingBox[] boxes = new BoundingBox[targets.Count];
        for (int t = 0; t < targets.Count; t++)
        {
            boxes[t] = targets[t].Count < 2 ? default : BoundingBox.Around(targets[t]).Grow(distance);
        }

        return boxes;
    }

    // Step 2: the nearest point of a target within the distance, or null.
    private static Spot? FindSpot(Position position, IReadOnlyList<IReadOnlyList<Position>> targets, BoundingBox[] boxes, double distance)
    {
        Spot? best = null;
        double bestDistance = distance;
        for (int t = 0; t < targets.Count; t++)
        {
            IReadOnlyList<Position> target = targets[t];
            if (target.Count < 2 || !boxes[t].Contains(position))
            {
                continue;
            }

            for (int k = 0; k + 1 < target.Count; k++)
            {
                double along = SegmentMath.ClosestParameter(position, target[k], target[k + 1]);
                Position where = SegmentMath.PointAt(target[k], target[k + 1], along);
                double away = SegmentMath.Distance(position, where);
                if (away <= bestDistance)
                {
                    bestDistance = away;
                    best = OntoNode(new Spot(t, k, where, false), target, distance / 3);
                }
            }
        }

        return best;
    }

    // Step 2, end: a spot near one of its piece's two nodes jumps onto it.
    private static Spot OntoNode(Spot spot, IReadOnlyList<Position> target, double near)
    {
        Position start = target[spot.Piece];
        Position end = target[spot.Piece + 1];
        double toStart = SegmentMath.Distance(spot.Where, start);
        double toEnd = SegmentMath.Distance(spot.Where, end);
        if (toStart <= near && toStart <= toEnd)
        {
            return spot with { Where = start, OnNode = true };
        }

        if (toEnd <= near)
        {
            return spot with { Where = end, OnNode = true };
        }

        return spot;
    }

    // Step 3: lets go of runs that only cross a target.
    private static void ReleaseCrossings(Spot?[] spots, double distance)
    {
        int i = 0;
        while (i < spots.Length)
        {
            if (spots[i] == null)
            {
                i++;
                continue;
            }

            int end = i;
            while (end + 1 < spots.Length && spots[end + 1] != null)
            {
                end++;
            }

            bool atAnEnd = i == 0 || end == spots.Length - 1;
            if (!atAnEnd && LargestSpread(spots, i, end) < CrossingRunDistances * distance)
            {
                for (int k = i; k <= end; k++)
                {
                    spots[k] = null;
                }
            }

            i = end + 1;
        }
    }

    // How far the spots of a run (first to last) lie from the run's first spot, at most.
    private static double LargestSpread(Spot?[] spots, int first, int last)
    {
        double largest = 0;
        for (int k = first + 1; k <= last; k++)
        {
            largest = Math.Max(largest, SegmentMath.Distance(spots[first]!.Where, spots[k]!.Where));
        }

        return largest;
    }

    // A drawn position, and whether step 1 added it.
    private readonly record struct DensePosition(Position Where, bool Added);

    // A point on a target: which target, which piece of it (between its
    // positions Piece and Piece + 1), where, and whether it is a node.
    private sealed record Spot(int Target, int Piece, Position Where, bool OnNode);

    // A position of the result being built: stuck or not, and whether it
    // is a node of a target (never removed in step 5).
    private readonly record struct Built(Position Where, bool Stuck, bool Node);
}
