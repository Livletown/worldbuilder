// SnapFinder.cs
//
// WHAT: the search behind BorderGraph.FindSnapTarget: the nearest junction
// within the snap distance, otherwise the nearest place on a border.
//
// WHY A SEPARATE FILE: the drawing tools (step 4) call this on every mouse
// move, so it must stay fast and simple to check. Every candidate is first
// tested with a rectangle (cheap), and only nearby ones are measured.

namespace Worldbuilder.Model.Geometry;

/// <summary>Finds what a position snaps to (see BorderGraph.FindSnapTarget).</summary>
internal static class SnapFinder
{
    /// <summary>The snap target of a position.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="where">The position.</param>
    /// <param name="snapDistance">How far to look, greater than 0.</param>
    /// <returns>The target (Kind None when nothing is near).</returns>
    public static SnapTarget Find(BorderGraph graph, Position where, double snapDistance)
    {
        LineAdder.CheckSnapDistance(snapDistance);
        BoundingBox searchBox = new BoundingBox(where.X, where.Y, where.X, where.Y).Grow(snapDistance);
        SnapTarget best = SnapTarget.Nothing(where);
        double bestDistance = double.MaxValue;

        // Points are read in no particular order (no sorting, to stay fast),
        // so ties are broken by position (see IsBetter): the answer never
        // depends on the order.
        foreach (MapPoint point in graph.PointsInAnyOrder)
        {
            if (!searchBox.Contains(point.Position))
            {
                continue;
            }

            double distance = SegmentMath.Distance(where, point.Position);
            if (distance <= snapDistance && IsBetter(distance, point.Position, point.Id, bestDistance, best))
            {
                best = SnapTarget.ToPoint(point.Position, point.Id);
                bestDistance = distance;
            }
        }

        if (best.Kind == SnapKind.Point)
        {
            return best;
        }

        foreach (Border border in graph.BordersInAnyOrder)
        {
            if (!graph.BoxOf(border.Id).Touches(searchBox))
            {
                continue;
            }

            System.Collections.Generic.List<Position> line = graph.FullLine(border);
            for (int i = 0; i + 1 < line.Count; i++)
            {
                if (!BoundingBox.OfSegment(line[i], line[i + 1]).Touches(searchBox))
                {
                    continue;
                }

                double t = SegmentMath.ClosestParameter(where, line[i], line[i + 1]);
                Position onBorder = SegmentMath.PointAt(line[i], line[i + 1], t);
                double distance = SegmentMath.Distance(where, onBorder);
                if (distance <= snapDistance && IsBetter(distance, onBorder, border.Id, bestDistance, best))
                {
                    best = SnapTarget.ToBorder(onBorder, border.Id);
                    bestDistance = distance;
                }
            }
        }

        return best;
    }

    // True when a candidate is nearer than the best so far or, equally near,
    // lies first in geometric order (GeometricOrder.cs). If two borders pass
    // through the very same position, the smaller ID wins.
    private static bool IsBetter(double distance, Position candidate, string candidateId, double bestDistance, SnapTarget best)
    {
        if (distance != bestDistance)
        {
            return distance < bestDistance;
        }

        int byPosition = GeometricOrder.ComparePositions(candidate, best.Where);
        if (byPosition != 0)
        {
            return byPosition < 0;
        }

        string bestId = best.PointId ?? best.BorderId ?? "";
        return string.CompareOrdinal(candidateId, bestId) < 0;
    }
}
