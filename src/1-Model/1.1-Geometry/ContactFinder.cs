// ContactFinder.cs
//
// WHAT: finds every place where a newly drawn line meets the existing network
// or itself: crossings, and near-misses closer than the snap distance.
//
// WHY: each such place must become a junction point, otherwise two borders
// would cross without meeting, and a province could leak through the gap.
// "Near-misses" matter as much as true crossings: a line that stops 0.1 units
// before a border was meant to touch it.
//
// The four kinds of contact (each is turned into a junction by LineAdder):
//   1. The line's two ends (always: every border ends at a junction).
//   2. An existing junction point closer than the snap distance to the line.
//   3. A crossing or near-miss with an existing border, found by comparing
//      every segment of the line with every segment of each nearby border:
//      a. the two segments cross;
//      b. an end of the new segment is near the old segment;
//      c. an end of the old segment is near the new segment.
//      Checks b and c also catch lines that overlap along the same direction,
//      which the crossing formula (a) cannot handle.
//   4. The line crossing or touching itself (a figure 8, a closed loop).
//
// Speed: only borders whose bounding box is near the line are examined, and
// for each segment of the line only the borders near that segment
// (BoundingBox.cs). Comparing segments pair by pair is the simple, slow-ish
// method; Bentley-Ottmann sweep algorithms are faster but much harder to read
// and to make robust (de Berg et al., "Computational Geometry", chapter 2).

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>The four kinds of contact of the file header, in the order they get their junctions.</summary>
internal enum ContactKind
{
    /// <summary>Kind 2: an existing junction point near the line.</summary>
    NearPoint = 0,

    /// <summary>Kind 3: a crossing or near-miss with an existing border.</summary>
    OnBorder = 1,

    /// <summary>Kind 4: the line meeting itself.</summary>
    OnItself = 2,

    /// <summary>Kind 1: one of the line's two ends.</summary>
    LineEnd = 3,
}

/// <summary>
/// One place where the new line meets something.
/// </summary>
/// <param name="Kind">What was met.</param>
/// <param name="Where">Where the junction should go.</param>
/// <param name="NewPlace">Place along the new line (segment number + parameter).</param>
/// <param name="BorderId">The existing border met (kind OnBorder), otherwise null.</param>
/// <param name="OtherPlace">Place along that border (OnBorder), or along the new line itself (OnItself), otherwise 0.</param>
internal sealed record Contact(ContactKind Kind, Position Where, double NewPlace, string? BorderId, double OtherPlace);

/// <summary>Finds the contacts of a new line (see the file header).</summary>
internal static class ContactFinder
{
    /// <summary>Finds all contacts of the line with the graph and with itself.</summary>
    /// <param name="graph">The existing network.</param>
    /// <param name="line">The new line, cleaned (at least 2 positions, no repeated neighbours).</param>
    /// <param name="snapDistance">The snap distance.</param>
    /// <returns>All contacts, in no particular order.</returns>
    public static List<Contact> FindAll(BorderGraph graph, List<Position> line, double snapDistance)
    {
        List<Contact> contacts = new List<Contact>();
        int last = line.Count - 1;
        contacts.Add(new Contact(ContactKind.LineEnd, line[0], 0, null, 0));
        contacts.Add(new Contact(ContactKind.LineEnd, line[last], last, null, 0));

        BoundingBox lineBox = BoundingBox.Around(line).Grow(snapDistance);
        AddPointContacts(graph, line, lineBox, snapDistance, contacts);

        // The order in which borders are visited does not matter: the
        // contacts are sorted afterwards (LineAdder.CompareContacts).
        foreach (Border border in graph.BordersInAnyOrder)
        {
            if (graph.BoxOf(border.Id).Touches(lineBox))
            {
                AddBorderContacts(graph, border, line, snapDistance, contacts);
            }
        }

        AddSelfContacts(line, snapDistance, contacts);
        return contacts;
    }

    // Kind 2: existing junction points near the line.
    private static void AddPointContacts(BorderGraph graph, List<Position> line, BoundingBox lineBox, double snapDistance, List<Contact> contacts)
    {
        foreach (MapPoint point in graph.PointsInAnyOrder)
        {
            if (!lineBox.Contains(point.Position))
            {
                continue;
            }

            for (int i = 0; i + 1 < line.Count; i++)
            {
                // Quick rectangle test first: most points are far from most segments.
                if (!BoundingBox.OfSegment(line[i], line[i + 1]).Grow(snapDistance).Contains(point.Position))
                {
                    continue;
                }

                double t = SegmentMath.ClosestParameter(point.Position, line[i], line[i + 1]);
                double distance = SegmentMath.Distance(point.Position, SegmentMath.PointAt(line[i], line[i + 1], t));
                if (distance <= snapDistance)
                {
                    contacts.Add(new Contact(ContactKind.NearPoint, point.Position, i + t, null, 0));
                }
            }
        }
    }

    // Kind 3: one existing border against the new line, segment by segment.
    // Each new segment is first compared with the whole border's box, so a
    // long line drawn across a big map only looks closely at the few borders
    // each of its segments actually comes near.
    private static void AddBorderContacts(BorderGraph graph, Border border, List<Position> line, double snapDistance, List<Contact> contacts)
    {
        string borderId = border.Id;
        BoundingBox borderBox = graph.BoxOf(borderId);
        List<Position>? old = null;  // the border's line, read only if needed
        for (int i = 0; i + 1 < line.Count; i++)
        {
            Position a = line[i];
            Position b = line[i + 1];
            BoundingBox newBox = BoundingBox.OfSegment(a, b).Grow(snapDistance);
            if (!newBox.Touches(borderBox))
            {
                continue;
            }

            old ??= graph.FullLine(border);
            for (int j = 0; j + 1 < old.Count; j++)
            {
                Position c = old[j];
                Position d = old[j + 1];
                if (!newBox.Touches(BoundingBox.OfSegment(c, d)))
                {
                    continue;
                }

                // a. A true crossing.
                if (SegmentMath.TryCrossing(a, b, c, d, out SegmentCrossing crossing))
                {
                    contacts.Add(new Contact(ContactKind.OnBorder, crossing.Where, i + crossing.TOnFirst, borderId, j + crossing.TOnSecond));
                }

                // b. Ends of the new segment near the old segment. The end b is
                // checked only on the line's last segment, because every other
                // b is the a of the next segment (no need to find it twice).
                AddEndNearSegment(a, i, c, d, j, borderId, snapDistance, contacts, newIsNear: true);
                if (i + 2 == line.Count)
                {
                    AddEndNearSegment(b, i + 1, c, d, j, borderId, snapDistance, contacts, newIsNear: true);
                }

                // c. Ends of the old segment near the new segment (same rule for d).
                AddEndNearSegment(c, j, a, b, i, borderId, snapDistance, contacts, newIsNear: false);
                if (j + 2 == old.Count)
                {
                    AddEndNearSegment(d, j + 1, a, b, i, borderId, snapDistance, contacts, newIsNear: false);
                }
            }
        }
    }

    // A vertex (at place vertexPlace on its own line) near the segment p-q
    // (segment number segmentIndex of the other line). The junction goes on the
    // OLD geometry, so existing borders do not move: when the new vertex is
    // near (newIsNear), at the closest point of the old segment; otherwise at
    // the old vertex itself.
    private static void AddEndNearSegment(
        Position vertex, int vertexPlace, Position p, Position q, int segmentIndex,
        string borderId, double snapDistance, List<Contact> contacts, bool newIsNear)
    {
        double t = SegmentMath.ClosestParameter(vertex, p, q);
        Position closest = SegmentMath.PointAt(p, q, t);
        if (SegmentMath.Distance(vertex, closest) > snapDistance)
        {
            return;
        }

        if (newIsNear)
        {
            contacts.Add(new Contact(ContactKind.OnBorder, closest, vertexPlace, borderId, segmentIndex + t));
        }
        else
        {
            contacts.Add(new Contact(ContactKind.OnBorder, vertex, segmentIndex + t, borderId, vertexPlace));
        }
    }

    // Kind 4: the line meeting itself.
    private static void AddSelfContacts(List<Position> line, double snapDistance, List<Contact> contacts)
    {
        // Length along the line from its start to each vertex.
        double[] along = new double[line.Count];
        for (int k = 1; k < line.Count; k++)
        {
            along[k] = along[k - 1] + SegmentMath.Distance(line[k - 1], line[k]);
        }

        for (int i = 0; i + 1 < line.Count; i++)
        {
            // True crossings with every later segment that does not share a
            // vertex with this one.
            for (int k = i + 2; k + 1 < line.Count; k++)
            {
                if (SegmentMath.TryCrossing(line[i], line[i + 1], line[k], line[k + 1], out SegmentCrossing crossing))
                {
                    contacts.Add(new Contact(ContactKind.OnItself, crossing.Where, i + crossing.TOnFirst, null, k + crossing.TOnSecond));
                }
            }

            // Near-misses: a vertex that comes back near this segment. A vertex
            // that is near only because it follows closely along the line (the
            // next few points of a smooth curve) does not count: it must be
            // more than 3 snap distances away when walking along the line.
            for (int v = 0; v < line.Count; v++)
            {
                double t = SegmentMath.ClosestParameter(line[v], line[i], line[i + 1]);
                Position closest = SegmentMath.PointAt(line[i], line[i + 1], t);
                double alongClosest = along[i] + t * (along[i + 1] - along[i]);
                bool farAlongTheLine = System.Math.Abs(along[v] - alongClosest) > 3 * snapDistance;
                if (farAlongTheLine && SegmentMath.Distance(line[v], closest) <= snapDistance)
                {
                    contacts.Add(new Contact(ContactKind.OnItself, closest, i + t, null, v));
                }
            }
        }
    }
}
