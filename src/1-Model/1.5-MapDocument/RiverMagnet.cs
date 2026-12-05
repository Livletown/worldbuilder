// RiverMagnet.cs
//
// WHAT: the river "magnet" (step 7b): before a pen line is drawn, the parts
// of it that pass near a river whose magnet is on are pulled onto the
// river, and follow its exact course between two pulled positions.
// Example: a border drawn roughly along a river becomes the river itself.
//
// HOW, position by position along the pen line:
//   1. find the closest point of a magnet river, if it is within the
//      magnet distance;
//   2. if found, the position moves there; if the PREVIOUS position was also
//      pulled onto the same river, the river's own bends between the two
//      are added first (forwards or backwards along the river), so the line
//      follows every meander, not a shortcut across it.
//
// WHY BEFORE THE COMMAND: the magnet changes no map and no river: it only
// changes the line given to DrawLineCommand, so the pen's command stays one
// undo step, as before.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Pulls pen lines onto magnet rivers (see the file header).</summary>
public static class RiverMagnet
{
    /// <summary>Pulls a pen line onto the magnet rivers near it.</summary>
    /// <param name="line">The pen line, in map units.</param>
    /// <param name="features">The map's rivers (only those with the magnet on count).</param>
    /// <param name="distance">How near a position must be to be pulled, in map units.</param>
    /// <param name="pulled">True when at least one position was pulled.</param>
    /// <returns>The new line (a new list; the given one is not changed).</returns>
    public static List<Position> Pull(IReadOnlyList<Position> line, MapFeatures features, double distance, out bool pulled)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(features);
        pulled = false;
        List<Position> result = new List<Position>();
        RiverSpot? previous = null;
        foreach (Position position in line)
        {
            RiverSpot? spot = FindSpot(position, features, distance);
            if (spot == null)
            {
                AddIfNew(result, position);
                previous = null;
                continue;
            }

            pulled = true;
            if (previous != null && ReferenceEquals(previous.River, spot.River))
            {
                AddBendsBetween(result, spot.River.Line, previous, spot);
            }

            AddIfNew(result, spot.Where);
            previous = spot;
        }

        return result;
    }

    // Step 2: the river's own positions between two spots on it. A spot on
    // piece k lies between the river's positions k and k + 1.
    private static void AddBendsBetween(List<Position> result, IReadOnlyList<Position> river, RiverSpot from, RiverSpot to)
    {
        if (from.Piece < to.Piece)
        {
            for (int k = from.Piece + 1; k <= to.Piece; k++)
            {
                AddIfNew(result, river[k]);
            }
        }
        else if (from.Piece > to.Piece)
        {
            for (int k = from.Piece; k >= to.Piece + 1; k--)
            {
                AddIfNew(result, river[k]);
            }
        }
    }

    // Step 1: the closest point of a magnet river within the distance, or null.
    private static RiverSpot? FindSpot(Position position, MapFeatures features, double distance)
    {
        RiverSpot? best = null;
        double bestDistance = distance;
        foreach (River river in features.Rivers)
        {
            if (!river.Effects.Magnet)
            {
                continue;
            }

            for (int k = 0; k + 1 < river.Line.Count; k++)
            {
                double t = SegmentMath.ClosestParameter(position, river.Line[k], river.Line[k + 1]);
                Position where = SegmentMath.PointAt(river.Line[k], river.Line[k + 1], t);
                double away = SegmentMath.Distance(position, where);
                if (away <= bestDistance)
                {
                    bestDistance = away;
                    best = new RiverSpot(river, k, where);
                }
            }
        }

        return best;
    }

    private static void AddIfNew(List<Position> line, Position position)
    {
        if (line.Count == 0 || line[line.Count - 1] != position)
        {
            line.Add(position);
        }
    }

    // A point on a river: which river, which piece of it, and where.
    private sealed record RiverSpot(River River, int Piece, Position Where);
}
