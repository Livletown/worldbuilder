// CrossingChecker.cs
//
// WHAT: checks whether a border crosses or touches another border (or
// itself) anywhere other than at a junction point they share.
//
// WHY: snapping moves the ends of border pieces by up to the snap distance,
// so a piece can bend slightly. In a crowded spot that bent piece can cross a
// border that the original line did not cross. LineAdder uses this check
// after adding a line, and puts any border that fails it through the
// line-adding steps again, which cuts it at the new crossing. This "check and
// repeat" approach is how snap-rounding algorithms reach a clean result
// (J. Hershberger, "Stable snap rounding", Computational Geometry 46, 2013,
// discusses why one pass is not always enough).

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Finds borders that cross others without a shared junction.</summary>
internal static class CrossingChecker
{
    /// <summary>True when the border meets any border (itself included) away from a shared junction.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="borderId">The border to check.</param>
    /// <param name="touchDistance">Closer than this counts as touching.</param>
    /// <returns>True if the border needs to be cut again.</returns>
    public static bool HasBadContact(BorderGraph graph, string borderId, double touchDistance)
    {
        Border border = graph.GetBorder(borderId);
        List<Position> line = graph.FullLine(border);
        BoundingBox box = graph.BoxOf(borderId).Grow(touchDistance);
        foreach (Border other in graph.BordersInAnyOrder)
        {
            if (!graph.BoxOf(other.Id).Touches(box))
            {
                continue;
            }

            List<Position> otherLine = graph.FullLine(other);
            for (int i = 0; i + 1 < line.Count; i++)
            {
                for (int j = 0; j + 1 < otherLine.Count; j++)
                {
                    bool sameBorder = other.Id == borderId;
                    if (sameBorder && (j == i || j == i - 1 || j == i + 1))
                    {
                        continue;  // a segment and its neighbours share a vertex by design
                    }

                    if (IsBadPair(line, i, otherLine, j, touchDistance))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// True when segment i of the first line and segment j of the second
    /// meet anywhere other than at a junction both lines end at (also used
    /// by MapChecker on opened maps).
    /// </summary>
    /// <param name="first">The first line (start and end positions are its junctions).</param>
    /// <param name="i">Segment index in the first line: positions i and i + 1.</param>
    /// <param name="second">The second line.</param>
    /// <param name="j">Segment index in the second line.</param>
    /// <param name="touchDistance">Closer than this counts as touching.</param>
    /// <returns>True for a forbidden contact.</returns>
    internal static bool IsBadPair(List<Position> first, int i, List<Position> second, int j, double touchDistance)
    {
        Position a = first[i];
        Position b = first[i + 1];
        Position c = second[j];
        Position d = second[j + 1];
        if (!BoundingBox.OfSegment(a, b).Grow(touchDistance).Touches(BoundingBox.OfSegment(c, d)))
        {
            return false;  // quick rectangle test: too far apart to touch
        }

        bool touching = SegmentMath.TryCrossing(a, b, c, d, out _)
            || SegmentMath.DistanceToSegment(a, c, d) < touchDistance
            || SegmentMath.DistanceToSegment(b, c, d) < touchDistance
            || SegmentMath.DistanceToSegment(c, a, b) < touchDistance
            || SegmentMath.DistanceToSegment(d, a, b) < touchDistance;
        if (!touching)
        {
            return false;
        }

        // The only allowed contact: a shared junction (the first or last
        // position of both lines), with no overlap beyond it.
        List<Position> firstEnds = JunctionEnds(first, i);
        List<Position> secondEnds = JunctionEnds(second, j);
        Position? shared = null;
        foreach (Position end in firstEnds)
        {
            if (secondEnds.Contains(end))
            {
                shared = end;
            }
        }

        if (shared == null)
        {
            return true;
        }

        // Overlap test: an end that is not the shared junction must not lie on the other segment.
        bool overlap = (a != shared && SegmentMath.DistanceToSegment(a, c, d) < touchDistance)
            || (b != shared && SegmentMath.DistanceToSegment(b, c, d) < touchDistance)
            || (c != shared && SegmentMath.DistanceToSegment(c, a, b) < touchDistance)
            || (d != shared && SegmentMath.DistanceToSegment(d, a, b) < touchDistance);
        return overlap;
    }

    // The ends of segment i that are junctions: the line's first and last positions.
    private static List<Position> JunctionEnds(List<Position> line, int i)
    {
        List<Position> ends = new List<Position>();
        if (i == 0)
        {
            ends.Add(line[0]);
        }

        if (i + 2 == line.Count)
        {
            ends.Add(line[line.Count - 1]);
        }

        return ends;
    }
}
