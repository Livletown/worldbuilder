// NearbyElements.cs
//
// WHAT: the junction points and border segments near one outline, sorted
// into square cells, so that "what is the nearest junction or border to
// this position?" can be answered by looking at a few cells only.
//
// WHY: fitting a moved province (OutlineFitter.cs) asks that question for
// every position of the outline, often thousands. SnapFinder.cs answers it
// by looking at every point and border of the map, which on a map of 5,000
// provinces would take seconds for a large province. Here the elements near
// the outline are collected ONCE, into cells twice as wide as the search
// distance. A segment is entered in the cells of positions sampled along it
// every half distance; then anything within the distance of a position has
// a sample less than 1.5 distances away, so in the position's cell or one
// of the 8 cells around it, and only those 9 cells are searched.
//
// The rule differs a little from SnapFinder's: any CORNER of a border (a
// junction or one of the positions along its line) within the distance
// wins over a place in the middle of a segment. So a fitted outline goes
// from corner to corner of the neighbour's border and follows it exactly,
// instead of cutting across its bends. Equally near candidates are decided
// by position (GeometricOrder.cs), never by storage order.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Points and border segments near an outline, by cell (see the file header).</summary>
internal sealed class NearbyElements
{
    private readonly double cell;
    private readonly double distance;
    private readonly Dictionary<(long, long), List<Position>> points = new Dictionary<(long, long), List<Position>>();
    private readonly Dictionary<(long, long), List<(Position A, Position B)>> segments =
        new Dictionary<(long, long), List<(Position A, Position B)>>();

    /// <summary>Collects the elements of a graph that lie within a distance of an area.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="area">The box around the outline.</param>
    /// <param name="distance">The search distance, greater than 0.</param>
    public NearbyElements(BorderGraph graph, BoundingBox area, double distance)
    {
        this.distance = distance;
        cell = 2 * distance;
        BoundingBox near = area.Grow(distance);
        foreach (MapPoint point in graph.PointsInAnyOrder)
        {
            if (near.Contains(point.Position))
            {
                ListAt(points, CellOf(point.Position)).Add(point.Position);
            }
        }

        foreach (Border border in graph.BordersInAnyOrder)
        {
            if (!graph.BoxOf(border.Id).Touches(near))
            {
                continue;
            }

            List<Position> line = graph.FullLine(border);
            for (int i = 1; i + 1 < line.Count; i++)
            {
                // The corners along the line (its two ends are junctions, entered above).
                if (near.Contains(line[i]))
                {
                    ListAt(points, CellOf(line[i])).Add(line[i]);
                }
            }

            for (int i = 0; i + 1 < line.Count; i++)
            {
                if (BoundingBox.OfSegment(line[i], line[i + 1]).Touches(near))
                {
                    AddSegment(line[i], line[i + 1], near);
                }
            }
        }
    }

    /// <summary>
    /// Where a position snaps to: the nearest corner of a border within the
    /// distance, otherwise the nearest place on a border within it, otherwise itself.
    /// </summary>
    /// <param name="where">The position.</param>
    /// <returns>The snapped position.</returns>
    public Position Snap(Position where)
    {
        (long cx, long cy) = CellOf(where);
        Position? best = null;
        double bestDistance = double.MaxValue;
        for (long x = cx - 1; x <= cx + 1; x++)
        {
            for (long y = cy - 1; y <= cy + 1; y++)
            {
                if (points.TryGetValue((x, y), out List<Position>? here))
                {
                    foreach (Position p in here)
                    {
                        Consider(p, SegmentMath.Distance(where, p), ref best, ref bestDistance);
                    }
                }
            }
        }

        if (best != null)
        {
            return best.Value;
        }

        for (long x = cx - 1; x <= cx + 1; x++)
        {
            for (long y = cy - 1; y <= cy + 1; y++)
            {
                if (segments.TryGetValue((x, y), out List<(Position A, Position B)>? here))
                {
                    foreach ((Position a, Position b) in here)
                    {
                        Position onSegment = SegmentMath.PointAt(a, b, SegmentMath.ClosestParameter(where, a, b));
                        Consider(onSegment, SegmentMath.Distance(where, onSegment), ref best, ref bestDistance);
                    }
                }
            }
        }

        return best ?? where;
    }

    private void Consider(Position candidate, double d, ref Position? best, ref double bestDistance)
    {
        if (d > distance)
        {
            return;
        }

        bool better = d < bestDistance
            || (d == bestDistance && best != null && GeometricOrder.ComparePositions(candidate, best.Value) < 0);
        if (better)
        {
            best = candidate;
            bestDistance = d;
        }
    }

    // A segment is entered in the cell of a sample position every half
    // distance along it (see the file header), only for the part of the
    // segment inside the searched area, so a long border costs no more
    // than the area it crosses.
    private void AddSegment(Position a, Position b, BoundingBox near)
    {
        if (!ClipToBox(a, b, near, out double tStart, out double tEnd))
        {
            return;
        }

        double length = SegmentMath.Distance(a, b) * (tEnd - tStart);
        int samples = (int)Math.Ceiling(length / (distance / 2));
        (long, long)? lastCell = null;
        for (int k = 0; k <= samples; k++)
        {
            double t = samples == 0 ? tStart : tStart + (tEnd - tStart) * k / samples;
            (long, long) here = CellOf(SegmentMath.PointAt(a, b, t));
            if (lastCell != here)
            {
                ListAt(segments, here).Add((a, b));
                lastCell = here;
            }
        }
    }

    // The part of segment a-b inside a box, as a range of t (0 = a, 1 = b).
    // Method: Liang and Barsky's line clipping (1984): each of the box's
    // four sides cuts away the part of the range outside it.
    private static bool ClipToBox(Position a, Position b, BoundingBox box, out double tStart, out double tEnd)
    {
        tStart = 0;
        tEnd = 1;
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double[] p = { -dx, dx, -dy, dy };
        double[] q = { a.X - box.MinX, box.MaxX - a.X, a.Y - box.MinY, box.MaxY - a.Y };
        for (int i = 0; i < 4; i++)
        {
            if (p[i] == 0)
            {
                if (q[i] < 0)
                {
                    return false;  // parallel to this side and outside it
                }

                continue;
            }

            double t = q[i] / p[i];
            if (p[i] < 0)
            {
                tStart = Math.Max(tStart, t);
            }
            else
            {
                tEnd = Math.Min(tEnd, t);
            }
        }

        return tStart <= tEnd;
    }

    private (long X, long Y) CellOf(Position p)
    {
        return ((long)Math.Floor(p.X / cell), (long)Math.Floor(p.Y / cell));
    }

    private static List<T> ListAt<T>(Dictionary<(long, long), List<T>> cells, (long, long) key)
    {
        if (!cells.TryGetValue(key, out List<T>? list))
        {
            list = new List<T>();
            cells.Add(key, list);
        }

        return list;
    }
}
