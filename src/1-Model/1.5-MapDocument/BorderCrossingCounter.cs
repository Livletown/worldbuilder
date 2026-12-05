// BorderCrossingCounter.cs
//
// WHAT: counts how many times a line crosses the borders already on the
// map, not counting contacts at the line's own two ends.
//
// WHY: a styled line wanders away from the stroke (a fjord can reach far
// inland). If it wanders across a border the stroke did not cross, the map
// would get unexpected slivers of provinces. DrawLineCommand compares the
// count for the stroke and for the styled line, and calms the style down
// until the styled line crosses no more borders than the stroke did
// (finding of the step 5 independent review).

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Counts crossings of a line with the map's borders (see the file header).</summary>
public static class BorderCrossingCounter
{
    /// <summary>Counts the places where the line crosses existing borders.</summary>
    /// <param name="map">The map.</param>
    /// <param name="line">The line, at least 2 positions.</param>
    /// <param name="endTolerance">Crossings closer than this to the line's first or last position are not counted (they are its junctions).</param>
    /// <returns>The number of crossings. Example: a line through the middle of a square crosses it twice.</returns>
    public static int Count(ProvinceMap map, IReadOnlyList<Position> line, double endTolerance)
    {
        BoundingBox lineBox = BoundingBox.Around(line);
        Position first = line[0];
        Position last = line[line.Count - 1];
        int count = 0;
        foreach (Border border in map.Borders)
        {
            List<Position> other = map.FullLine(border);
            if (!BoundingBox.Around(other).Touches(lineBox))
            {
                continue;
            }

            for (int j = 0; j + 1 < other.Count; j++)
            {
                BoundingBox segmentBox = BoundingBox.OfSegment(other[j], other[j + 1]);
                if (!segmentBox.Touches(lineBox))
                {
                    continue;
                }

                for (int i = 0; i + 1 < line.Count; i++)
                {
                    if (!segmentBox.Touches(BoundingBox.OfSegment(line[i], line[i + 1])))
                    {
                        continue;
                    }

                    if (SegmentMath.TryCrossing(line[i], line[i + 1], other[j], other[j + 1], out SegmentCrossing crossing)
                        && SegmentMath.Distance(crossing.Where, first) > endTolerance
                        && SegmentMath.Distance(crossing.Where, last) > endTolerance)
                    {
                        count++;
                    }
                }
            }
        }

        return count;
    }
}
