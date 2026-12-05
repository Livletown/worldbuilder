// JunctionPicker.cs
//
// WHAT: decides which junction point a contact (a crossing or near-miss of a
// new line) is attached to: an existing point within the snap distance, or
// else a new point right at the contact.
//
// WHY: this is where "snapping" happens, and where rounding errors are
// absorbed: two computations of the same crossing that differ by a tiny
// amount both find the same nearby junction (LineAdder.cs, "why this way").
// Points created here count as existing for the next contacts, so contacts
// closer to each other than the snap distance share one junction.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Finds or creates the junction for each contact.</summary>
internal sealed class JunctionPicker
{
    private readonly BorderGraph graph;
    private readonly ChangeTracker tracker;
    private readonly double snapDistance;

    // The points a contact may snap to: existing points near the current
    // line, plus every junction created since.
    private readonly List<MapPoint> candidates = new List<MapPoint>();

    /// <summary>Creates a picker.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tracker">Told about every point created.</param>
    /// <param name="snapDistance">The snap distance.</param>
    public JunctionPicker(BorderGraph graph, ChangeTracker tracker, double snapDistance)
    {
        this.graph = graph;
        this.tracker = tracker;
        this.snapDistance = snapDistance;
    }

    /// <summary>
    /// Gets ready for a new line: collects the existing points near it. A
    /// contact lies at most one snap distance from the line, and its junction
    /// at most one more, hence a margin of two snap distances.
    /// </summary>
    /// <param name="line">The line about to be added.</param>
    public void PrepareFor(List<Position> line)
    {
        candidates.Clear();
        BoundingBox area = BoundingBox.Around(line).Grow(2 * snapDistance);
        foreach (MapPoint point in graph.PointsInAnyOrder)
        {
            if (area.Contains(point.Position))
            {
                candidates.Add(point);
            }
        }
    }

    /// <summary>The junction for a position: the nearest candidate within the snap distance, or a new point there.</summary>
    /// <param name="where">The contact's position.</param>
    /// <returns>The junction's ID.</returns>
    public string JunctionFor(Position where)
    {
        MapPoint? best = null;
        double bestDistance = double.MaxValue;
        foreach (MapPoint candidate in candidates)
        {
            double distance = SegmentMath.Distance(where, candidate.Position);
            if (distance > snapDistance)
            {
                continue;
            }

            // Two candidates at exactly the same distance: the one first in
            // position order wins (not the smaller random ID, see GeometricOrder.cs).
            bool better = best == null || distance < bestDistance
                || (distance == bestDistance && GeometricOrder.ComparePositions(candidate.Position, best.Position) < 0);
            if (better)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        if (best != null)
        {
            return best.Id;
        }

        MapPoint created = new MapPoint(StableIds.NewPointId(), where);
        graph.AddPoint(created);
        tracker.PointCreated(created.Id);
        candidates.Add(created);
        return created.Id;
    }
}
