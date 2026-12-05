// GraphChecks.cs
//
// WHAT: checks the rules a clean border network must always follow, used by
// every border-graph test after every change.
//
// WHY: a test that only counts borders can pass while the network is broken
// in a place nobody looked at. These checks look everywhere:
//   1. every border ends at existing points, and loops have 2+ inner positions;
//   2. no line has a zero-length segment;
//   3. no two borders cross or overlap, except by meeting at a shared junction;
//   4. no junction is unused, and no two junctions are closer than the snap distance;
//   5. no two borders are exact doubles.
// Rule 3 is the important one: it is what "no province can leak" means.

using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

internal static class GraphChecks
{
    private const double Touch = 1e-9;

    private sealed record Segment(string BorderId, int Index, int Count, Position A, Position B);

    /// <summary>Fails the test if the graph breaks any rule of the file header.</summary>
    public static void AssertClean(BorderGraph graph, double snapDistance)
    {
        List<Segment> segments = new List<Segment>();
        foreach (Border border in graph.Borders)
        {
            Assert.True(graph.HasPoint(border.StartPointId), $"{border.Id}: missing start point");
            Assert.True(graph.HasPoint(border.EndPointId), $"{border.Id}: missing end point");
            if (border.IsLoop)
            {
                Assert.True(border.InnerLine.Count >= 2, $"{border.Id}: loop with fewer than 2 inner positions");
            }

            List<Position> line = graph.FullLine(border);
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Assert.True(SegmentMath.Distance(line[i], line[i + 1]) > 0, $"{border.Id}: zero-length segment {i}");
                segments.Add(new Segment(border.Id, i, line.Count - 1, line[i], line[i + 1]));
            }
        }

        for (int s = 0; s < segments.Count; s++)
        {
            for (int u = s + 1; u < segments.Count; u++)
            {
                AssertNoBadContact(graph, segments[s], segments[u]);
            }
        }

        List<MapPoint> points = new List<MapPoint>(graph.Points);
        for (int p = 0; p < points.Count; p++)
        {
            Assert.True(graph.DegreeOf(points[p].Id) > 0, $"{points[p].Id}: junction used by no border");
            for (int q = p + 1; q < points.Count; q++)
            {
                double distance = SegmentMath.Distance(points[p].Position, points[q].Position);
                Assert.True(distance > snapDistance, $"{points[p].Id} and {points[q].Id} are only {distance} apart");
            }
        }

        AssertNoDoubles(graph);
    }

    private static void AssertNoBadContact(BorderGraph graph, Segment s, Segment u)
    {
        // Neighbouring segments of one border share a vertex by design.
        if (s.BorderId == u.BorderId && System.Math.Abs(s.Index - u.Index) == 1)
        {
            return;
        }

        bool touching = SegmentMath.TryCrossing(s.A, s.B, u.A, u.B, out _)
            || SegmentMath.DistanceToSegment(s.A, u.A, u.B) < Touch
            || SegmentMath.DistanceToSegment(s.B, u.A, u.B) < Touch
            || SegmentMath.DistanceToSegment(u.A, s.A, s.B) < Touch
            || SegmentMath.DistanceToSegment(u.B, s.A, s.B) < Touch;
        if (!touching)
        {
            return;
        }

        // Allowed: the two segments meet only at a shared end that is a junction.
        List<Position> sharedJunctions = new List<Position>();
        foreach (Position end in JunctionEnds(s))
        {
            foreach (Position other in JunctionEnds(u))
            {
                if (end == other)
                {
                    sharedJunctions.Add(end);
                }
            }
        }

        string where = $"{s.BorderId}[{s.Index}] {s.A}-{s.B} and {u.BorderId}[{u.Index}] {u.A}-{u.B}";
        Assert.True(sharedJunctions.Count > 0, $"{where} cross without a junction");

        // Even with a shared junction, they must not run on top of each other.
        foreach (Position end in new[] { s.A, s.B })
        {
            if (!sharedJunctions.Contains(end))
            {
                Assert.False(SegmentMath.DistanceToSegment(end, u.A, u.B) < Touch, $"{where} overlap");
            }
        }

        foreach (Position end in new[] { u.A, u.B })
        {
            if (!sharedJunctions.Contains(end))
            {
                Assert.False(SegmentMath.DistanceToSegment(end, s.A, s.B) < Touch, $"{where} overlap");
            }
        }
    }

    // The ends of a segment that are junctions (first and last segment of a border).
    private static List<Position> JunctionEnds(Segment segment)
    {
        List<Position> ends = new List<Position>();
        if (segment.Index == 0)
        {
            ends.Add(segment.A);
        }

        if (segment.Index == segment.Count - 1)
        {
            ends.Add(segment.B);
        }

        return ends;
    }

    private static void AssertNoDoubles(BorderGraph graph)
    {
        Dictionary<string, string> seen = new Dictionary<string, string>();
        foreach (Border border in graph.Borders)
        {
            List<Position> line = graph.FullLine(border);
            List<Position> reversed = new List<Position>(line);
            reversed.Reverse();
            string forward = string.Join(";", line);
            string backward = string.Join(";", reversed);
            foreach (string key in new[] { forward, backward })
            {
                Assert.False(seen.ContainsKey(key), $"{border.Id} is a double of {(seen.ContainsKey(key) ? seen[key] : "")}: {key}");
            }

            seen[forward] = border.Id;
        }
    }
}
