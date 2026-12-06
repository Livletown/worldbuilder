// BorderFinder.cs
//
// WHAT: finds the border nearest to a position, within a distance, and the
// borders with no province on either side ("lone" borders).
//
// WHY: the eraser (step 6b) must know which border lies under the cursor.
// SnapFinder.cs answers a different question (junction points win over
// borders, for the pen); the eraser always wants a border, even next to a
// junction. Lone borders are drawn in their own colour so the user can see
// lines that do not (yet) close a province.
//
// Speed: like SnapFinder, every border is first tested with its box (cheap)
// and only nearby segments are measured.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Searches for borders (see the file header).</summary>
internal static class BorderFinder
{
    /// <summary>The border nearest to a position, if one lies within the distance.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="where">The position, for example under the cursor.</param>
    /// <param name="distance">How far to look, greater than 0.</param>
    /// <returns>The border's ID, or null when none is that near.</returns>
    public static string? FindNearest(BorderGraph graph, Position where, double distance)
    {
        BoundingBox searchBox = new BoundingBox(where.X, where.Y, where.X, where.Y).Grow(distance);
        string? best = null;
        double bestDistance = double.MaxValue;
        foreach (Border border in graph.BordersInAnyOrder)
        {
            if (!graph.BoxOf(border.Id).Touches(searchBox))
            {
                continue;
            }

            List<Position> line = graph.FullLine(border);
            for (int i = 0; i + 1 < line.Count; i++)
            {
                if (!BoundingBox.OfSegment(line[i], line[i + 1]).Touches(searchBox))
                {
                    continue;
                }

                double d = SegmentMath.DistanceToSegment(where, line[i], line[i + 1]);

                // Equally near (two borders meeting at a junction): the
                // smaller ID wins, so the answer never depends on the order
                // in which the borders happen to be stored.
                bool better = d < bestDistance || (d == bestDistance && best != null && string.CompareOrdinal(border.Id, best) < 0);
                if (d <= distance && better)
                {
                    best = border.Id;
                    bestDistance = d;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Every border that comes within the distance of a position (the eraser's
    /// brush, after 0.18.0: a circle erases all the borders it touches).
    /// </summary>
    /// <param name="graph">The graph.</param>
    /// <param name="where">The circle's centre.</param>
    /// <param name="distance">The circle's radius, greater than 0.</param>
    /// <returns>The borders' IDs, sorted (so the result never depends on storage order).</returns>
    public static List<string> FindAllNear(BorderGraph graph, Position where, double distance)
    {
        BoundingBox searchBox = new BoundingBox(where.X, where.Y, where.X, where.Y).Grow(distance);
        List<string> found = new List<string>();
        foreach (Border border in graph.BordersInAnyOrder)
        {
            if (!graph.BoxOf(border.Id).Touches(searchBox))
            {
                continue;
            }

            List<Position> line = graph.FullLine(border);
            for (int i = 0; i + 1 < line.Count; i++)
            {
                if (BoundingBox.OfSegment(line[i], line[i + 1]).Touches(searchBox)
                    && SegmentMath.DistanceToSegment(where, line[i], line[i + 1]) <= distance)
                {
                    found.Add(border.Id);
                    break;  // one near segment is enough for this border
                }
            }
        }

        found.Sort(string.CompareOrdinal);
        return found;
    }

    /// <summary>The borders that have no province on either side, sorted by ID.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="store">The provinces.</param>
    /// <returns>A new sorted list of border IDs.</returns>
    public static List<string> FindLone(BorderGraph graph, ProvinceStore store)
    {
        List<string> lone = new List<string>();
        foreach (Border border in graph.BordersInAnyOrder)
        {
            bool leftEmpty = store.OwnerOf(new BorderStep(border.Id, false)) == null;
            bool rightEmpty = store.OwnerOf(new BorderStep(border.Id, true)) == null;
            if (leftEmpty && rightEmpty)
            {
                lone.Add(border.Id);
            }
        }

        lone.Sort(string.CompareOrdinal);
        return lone;
    }
}
