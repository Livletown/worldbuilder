// BorderGraph.cs
//
// WHAT: the network of junction points and border lines that the map is
// drawn with, as one object that can be changed: lines are added, borders
// are split where they cross, and nearby points are snapped together.
//
// WHY: shared borders (design decision 6) only work if the network stays
// clean: every place where two lines cross must be a junction point, and two
// points closer than the "snap distance" must be the same point. Otherwise a
// province could leak through a tiny gap. This class keeps those rules; the
// actual line-adding algorithm is in LineAdder.cs, the calculations in
// SegmentMath.cs.
//
// WHAT IT DOES NOT DO (yet): provinces. Splitting a border changes border IDs
// that provinces refer to; finding the closed areas between borders and
// keeping provinces up to date is step 2b. The graph is a working structure:
// the map document (1.5) is built from it, and later changes go through
// commands (step 4), never directly.
//
// Speed: borders keep a bounding box, so a new line is only compared with the
// borders near it (see BoundingBox.cs).

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>
/// A changeable network of junction points and borders.
/// Example: <c>graph.AddLine(new[] { new Position(0, 0), new Position(10, 0) }, 1)</c>
/// adds a straight border with a new junction point at each end.
/// </summary>
public sealed class BorderGraph
{
    // Every collection is keyed by ID with "Ordinal" comparison: plain
    // character codes, identical on every computer whatever its language.
    private readonly Dictionary<string, MapPoint> points = new Dictionary<string, MapPoint>(StringComparer.Ordinal);
    private readonly Dictionary<string, Border> borders = new Dictionary<string, Border>(StringComparer.Ordinal);
    private readonly Dictionary<string, BoundingBox> borderBoxes = new Dictionary<string, BoundingBox>(StringComparer.Ordinal);

    // For each point, the borders that end there. A loop border appears twice
    // (it leaves and comes back), so the list length is the point's "degree".
    private readonly Dictionary<string, List<string>> bordersAtPoint = new Dictionary<string, List<string>>(StringComparer.Ordinal);

    /// <summary>Creates an empty graph.</summary>
    public BorderGraph()
    {
    }

    /// <summary>Creates a graph holding existing points and borders, for example from an opened map.</summary>
    /// <param name="points">The junction points.</param>
    /// <param name="borders">The borders; each must end at points from the first list.</param>
    /// <exception cref="ArgumentException">On a repeated ID or a border whose end point is missing.</exception>
    public BorderGraph(IEnumerable<MapPoint> points, IEnumerable<Border> borders)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(borders);
        foreach (MapPoint point in points)
        {
            if (this.points.ContainsKey(point.Id))
            {
                throw new ArgumentException($"Point ID '{point.Id}' appears twice.", nameof(points));
            }

            AddPoint(point);
        }

        foreach (Border border in borders)
        {
            if (this.borders.ContainsKey(border.Id))
            {
                throw new ArgumentException($"Border ID '{border.Id}' appears twice.", nameof(borders));
            }

            if (!this.points.ContainsKey(border.StartPointId) || !this.points.ContainsKey(border.EndPointId))
            {
                throw new ArgumentException($"Border '{border.Id}' ends at a point that does not exist.", nameof(borders));
            }

            PutBorder(border);
        }
    }

    /// <summary>How many junction points there are.</summary>
    public int PointCount
    {
        get { return points.Count; }
    }

    /// <summary>How many borders there are.</summary>
    public int BorderCount
    {
        get { return borders.Count; }
    }

    /// <summary>All points, sorted by ID (a new list each time, so the order never depends on history).</summary>
    public IReadOnlyList<MapPoint> Points
    {
        get
        {
            List<MapPoint> list = new List<MapPoint>(points.Values);
            list.Sort((first, second) => string.CompareOrdinal(first.Id, second.Id));
            return list;
        }
    }

    /// <summary>All borders, sorted by ID (a new list each time).</summary>
    public IReadOnlyList<Border> Borders
    {
        get
        {
            List<Border> list = new List<Border>(borders.Values);
            list.Sort((first, second) => string.CompareOrdinal(first.Id, second.Id));
            return list;
        }
    }

    /// <summary>True if a point with this ID exists.</summary>
    /// <param name="pointId">The ID to look for.</param>
    /// <returns>True if found.</returns>
    public bool HasPoint(string pointId)
    {
        return points.ContainsKey(pointId);
    }

    /// <summary>True if a border with this ID exists.</summary>
    /// <param name="borderId">The ID to look for.</param>
    /// <returns>True if found.</returns>
    public bool HasBorder(string borderId)
    {
        return borders.ContainsKey(borderId);
    }

    /// <summary>Finds a point by ID.</summary>
    /// <param name="pointId">An existing point's ID.</param>
    /// <returns>The point.</returns>
    /// <exception cref="KeyNotFoundException">When there is no such point.</exception>
    public MapPoint GetPoint(string pointId)
    {
        return points[pointId];
    }

    /// <summary>Finds a border by ID.</summary>
    /// <param name="borderId">An existing border's ID.</param>
    /// <returns>The border.</returns>
    /// <exception cref="KeyNotFoundException">When there is no such border.</exception>
    public Border GetBorder(string borderId)
    {
        return borders[borderId];
    }

    /// <summary>
    /// How many border ends touch a point. A loop border counts twice.
    /// Example: the middle of a "+" shape has degree 4; a line's loose end has degree 1.
    /// </summary>
    /// <param name="pointId">An existing point's ID.</param>
    /// <returns>The number of border ends at the point.</returns>
    public int DegreeOf(string pointId)
    {
        return bordersAtPoint[pointId].Count;
    }

    /// <summary>The IDs of the borders ending at a point (a loop is listed twice), sorted.</summary>
    /// <param name="pointId">An existing point's ID.</param>
    /// <returns>A new sorted list.</returns>
    public IReadOnlyList<string> BorderIdsAt(string pointId)
    {
        List<string> list = new List<string>(bordersAtPoint[pointId]);
        list.Sort(string.CompareOrdinal);
        return list;
    }

    /// <summary>
    /// The whole line of a border: its start point, its inner positions, its end point.
    /// </summary>
    /// <param name="border">A border of this graph.</param>
    /// <returns>A new list of at least 2 positions.</returns>
    public List<Position> FullLine(Border border)
    {
        ArgumentNullException.ThrowIfNull(border);
        List<Position> line = new List<Position>(border.InnerLine.Count + 2);
        line.Add(points[border.StartPointId].Position);
        line.AddRange(border.InnerLine);
        line.Add(points[border.EndPointId].Position);
        return line;
    }

    /// <summary>
    /// Finds what a position would snap to: the nearest junction point within
    /// the distance, otherwise the nearest place on a border within the
    /// distance, otherwise nothing. Points win over borders so that lines join
    /// existing junctions instead of creating new ones right beside them.
    /// The drawing tools (step 4) use this to show where a click will land.
    /// </summary>
    /// <param name="where">The position, for example under the mouse.</param>
    /// <param name="snapDistance">How far to look, in map units (greater than 0).</param>
    /// <returns>The snap target; its Kind is None when nothing is near.</returns>
    public SnapTarget FindSnapTarget(Position where, double snapDistance)
    {
        LineAdder.CheckSnapDistance(snapDistance);
        SnapTarget best = SnapTarget.Nothing(where);
        double bestDistance = double.MaxValue;

        // The dictionaries are read in no particular order (no sorting, to
        // stay fast under a moving mouse), so a tie in distance is broken by
        // the smaller ID: the answer never depends on the order.
        foreach (MapPoint point in points.Values)
        {
            double distance = SegmentMath.Distance(where, point.Position);
            if (distance <= snapDistance && IsBetter(distance, point.Id, bestDistance, best.PointId))
            {
                best = SnapTarget.ToPoint(point.Position, point.Id);
                bestDistance = distance;
            }
        }

        if (best.Kind == SnapKind.Point)
        {
            return best;
        }

        BoundingBox searchBox = new BoundingBox(where.X, where.Y, where.X, where.Y).Grow(snapDistance);
        foreach (Border border in borders.Values)
        {
            if (!borderBoxes[border.Id].Touches(searchBox))
            {
                continue;
            }

            List<Position> line = FullLine(border);
            for (int i = 0; i + 1 < line.Count; i++)
            {
                double t = SegmentMath.ClosestParameter(where, line[i], line[i + 1]);
                Position onBorder = SegmentMath.PointAt(line[i], line[i + 1], t);
                double distance = SegmentMath.Distance(where, onBorder);
                if (distance <= snapDistance && IsBetter(distance, border.Id, bestDistance, best.BorderId))
                {
                    best = SnapTarget.ToBorder(onBorder, border.Id);
                    bestDistance = distance;
                }
            }
        }

        return best;
    }

    // True when a candidate is nearer than the best so far, or equally near
    // with a smaller ID.
    private static bool IsBetter(double distance, string id, double bestDistance, string? bestId)
    {
        if (distance != bestDistance)
        {
            return distance < bestDistance;
        }

        return bestId == null || string.CompareOrdinal(id, bestId) < 0;
    }

    /// <summary>
    /// Adds a drawn line to the network. Where it crosses or touches existing
    /// borders, both are split and a junction point is placed; its ends and
    /// any crossing closer than the snap distance to an existing point join
    /// that point; parts that run along an existing border are not doubled.
    /// See LineAdder.cs for the full list of rules.
    /// </summary>
    /// <param name="line">The drawn positions, in order, at least 2.</param>
    /// <param name="snapDistance">Positions closer than this (in map units) count as the same place. Greater than 0.</param>
    /// <returns>Which borders and points were added, changed or removed.</returns>
    /// <exception cref="ArgumentException">Fewer than 2 positions, a position that is not a finite number, or a snap distance that is not a positive number.</exception>
    public AddLineResult AddLine(IReadOnlyList<Position> line, double snapDistance)
    {
        LineAdder adder = new LineAdder(this, snapDistance);
        return adder.Add(line);
    }

    // ----- Low-level changes, used only by the algorithms of this folder. -----
    // They keep the lookup tables (degrees, boxes) in step with the borders.

    /// <summary>Adds a point with no borders yet.</summary>
    internal void AddPoint(MapPoint point)
    {
        points.Add(point.Id, point);
        bordersAtPoint.Add(point.Id, new List<string>());
    }

    /// <summary>Removes a point that no border uses any more.</summary>
    internal void RemovePoint(string pointId)
    {
        if (bordersAtPoint[pointId].Count != 0)
        {
            throw new InvalidOperationException($"Point '{pointId}' is still used by a border.");
        }

        points.Remove(pointId);
        bordersAtPoint.Remove(pointId);
    }

    /// <summary>Adds a border, or replaces the border that has the same ID.</summary>
    internal void PutBorder(Border border)
    {
        if (borders.ContainsKey(border.Id))
        {
            RemoveBorder(border.Id);
        }

        borders.Add(border.Id, border);
        borderBoxes.Add(border.Id, BoundingBox.Around(FullLine(border)));
        bordersAtPoint[border.StartPointId].Add(border.Id);
        bordersAtPoint[border.EndPointId].Add(border.Id);
    }

    /// <summary>Removes a border (its end points stay).</summary>
    internal void RemoveBorder(string borderId)
    {
        Border border = borders[borderId];
        borders.Remove(borderId);
        borderBoxes.Remove(borderId);
        bordersAtPoint[border.StartPointId].Remove(borderId);
        bordersAtPoint[border.EndPointId].Remove(borderId);
    }

    /// <summary>The bounding box of a border's whole line.</summary>
    internal BoundingBox BoxOf(string borderId)
    {
        return borderBoxes[borderId];
    }
}
