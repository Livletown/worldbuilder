// RiverFollower.cs
//
// WHAT: where a traced border runs along a river, that part of the border
// is replaced by the river's own line, exactly (spec 4.6: "a border that
// runs along a river sits EXACTLY on the river line, like the river
// magnet, not a styled copy of it"). The border is cut into pieces: river
// pieces (kept exactly, no style) and free pieces (styled later).
//
// HOW, along the traced corners:
//   1. a corner is "near" a river when the river passes within 2.5 cells
//      (the growth stops where a step would cross the river line, so a
//      border along a river is within about one cell of it);
//   2. a run of near corners of the same river becomes a river piece when
//      it is at least 4 corners long and covers at least 3 cells of the
//      river's length. A border that only CROSSES the river has its near
//      corners all at the same place along the river, so it is left alone;
//   3. the first and last corners never move: other borders meet there.
//
// Same idea as RiverMagnet (subset 1.5) for pen lines, but here the river
// parts must stay unstyled, so the pieces are kept apart.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Splitting;

/// <summary>A piece of a new border: free (to be styled) or along a river (kept exactly).</summary>
/// <param name="Line">The positions, in map units, at least 2.</param>
/// <param name="OnRiver">True when the piece is a part of a river's line.</param>
public sealed record GuidePiece(List<Position> Line, bool OnRiver);

/// <summary>Puts borders that run along rivers exactly on them (see the file header).</summary>
public static class RiverFollower
{
    /// <summary>Cuts a traced border into free pieces and river pieces.</summary>
    /// <param name="corners">The border's positions (grid corners), at least 2.</param>
    /// <param name="maybeNear">For each corner: false when it is surely far from every river (a quick test on the grid's river cells).</param>
    /// <param name="rivers">The river lines.</param>
    /// <param name="cellSize">The grid's cell size, in map units.</param>
    /// <returns>The pieces, in order along the border; each starts where the previous ends.</returns>
    public static List<GuidePiece> Follow(List<Position> corners, bool[] maybeNear, IReadOnlyList<IReadOnlyList<Position>> rivers, double cellSize)
    {
        ArgumentNullException.ThrowIfNull(corners);
        ArgumentNullException.ThrowIfNull(maybeNear);
        ArgumentNullException.ThrowIfNull(rivers);
        RiverSpot?[] spots = new RiverSpot?[corners.Count];
        for (int i = 1; i + 1 < corners.Count; i++)
        {
            spots[i] = maybeNear[i] ? Nearest(corners[i], rivers, 2.5 * cellSize) : null;
        }

        List<GuidePiece> pieces = new List<GuidePiece>();
        List<Position> free = new List<Position> { corners[0] };
        int k = 1;
        while (k < corners.Count)
        {
            int end = RunEnd(spots, k);
            bool longEnough = spots[k] != null && end - k + 1 >= 4
                && Math.Abs(spots[end]!.Along - spots[k]!.Along) >= 3 * cellSize;
            if (!longEnough)
            {
                free.Add(corners[k]);
                k++;
                continue;
            }

            RiverSpot from = spots[k]!;
            RiverSpot to = spots[end]!;
            free.Add(from.Where);
            pieces.Add(new GuidePiece(free, false));
            pieces.Add(new GuidePiece(RiverPart(rivers[from.River], from, to), true));
            free = new List<Position> { to.Where };
            k = end + 1;
        }

        pieces.Add(new GuidePiece(free, false));
        return pieces;
    }

    // The last index of the run of corners near the same river that starts at k (k itself when no run).
    private static int RunEnd(RiverSpot?[] spots, int k)
    {
        if (spots[k] == null)
        {
            return k;
        }

        int end = k;
        while (end + 1 < spots.Length && spots[end + 1] != null && spots[end + 1]!.River == spots[k]!.River)
        {
            end++;
        }

        return end;
    }

    // The river's line between two spots (in the order from -> to).
    private static List<Position> RiverPart(IReadOnlyList<Position> river, RiverSpot from, RiverSpot to)
    {
        bool forwards = from.Along <= to.Along;
        RiverSpot low = forwards ? from : to;
        RiverSpot high = forwards ? to : from;
        List<Position> part = new List<Position> { low.Where };
        for (int i = low.Segment + 1; i <= high.Segment; i++)
        {
            if (river[i] != part[part.Count - 1])
            {
                part.Add(river[i]);
            }
        }

        if (high.Where != part[part.Count - 1])
        {
            part.Add(high.Where);
        }

        if (part.Count < 2)
        {
            part.Add(high.Where);
        }

        if (!forwards)
        {
            part.Reverse();
        }

        return part;
    }

    // The closest river point within the distance, or null.
    private static RiverSpot? Nearest(Position where, IReadOnlyList<IReadOnlyList<Position>> rivers, double distance)
    {
        RiverSpot? best = null;
        double bestDistance = distance;
        for (int r = 0; r < rivers.Count; r++)
        {
            IReadOnlyList<Position> river = rivers[r];
            double along = 0;
            for (int i = 0; i + 1 < river.Count; i++)
            {
                Position a = river[i];
                Position b = river[i + 1];
                double length = SegmentMath.Distance(a, b);
                if (BoundingBox.OfSegment(a, b).Grow(distance).Contains(where))
                {
                    double t = SegmentMath.ClosestParameter(where, a, b);
                    Position closest = SegmentMath.PointAt(a, b, t);
                    double gap = SegmentMath.Distance(where, closest);
                    if (gap <= bestDistance)
                    {
                        bestDistance = gap;
                        best = new RiverSpot(r, i, along + (t * length), closest);
                    }
                }

                along += length;
            }
        }

        return best;
    }

    // A point on a river: which river, which segment, how far along the river, and where.
    private sealed record RiverSpot(int River, int Segment, double Along, Position Where);
}
