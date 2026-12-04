// MapChecker.cs
//
// WHAT: checks a map that was opened (or is about to be saved) for shape
// problems that the file reader cannot see:
//   1. two junction points at exactly the same place;
//   2. borders crossing or touching each other (or themselves) away from a
//      shared junction;
//   3. provinces whose rings do not go exactly round one closed area of the
//      map (for example a hole lying outside its province), and two
//      provinces covering the same area.
//
// WHY: the step 2a report found that a broken map makes adding lines slow
// and likely to be refused near the broken spot, and province upkeep
// (ProvinceUpdater.cs) relies on every province being one closed area. A
// map made by the app always passes; these checks catch hand-edited or
// damaged files, with a message naming the elements involved.
//
// Speed (about 10,000 borders): borders are sorted by the left edge of their
// box and only compared with the borders whose box overlaps theirs (a
// "sweep", F. Preparata and M. Shamos, "Computational Geometry: An
// Introduction", 1985, chapter 7); inside a pair, only the segments lying
// in the other border's box are compared.

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>Finds shape problems in an opened map (see the file header).</summary>
internal static class MapChecker
{
    // Closer than this counts as touching. Far below anything a person can
    // draw (map units are about screen pixels at normal zoom).
    private const double Touch = 1e-9;

    /// <summary>
    /// Checks the graph and the provinces, and matches each province to its area.
    /// </summary>
    /// <param name="graph">The map's points and borders.</param>
    /// <param name="provinces">The map's provinces (their rings name existing borders).</param>
    /// <param name="problems">Receives one sentence per problem.</param>
    /// <returns>The area of each province, or null when the borders themselves are broken.</returns>
    public static Dictionary<string, Face>? Check(BorderGraph graph, IReadOnlyList<Province> provinces, List<string> problems)
    {
        FindSamePlacePoints(graph, problems);
        FindCrossings(graph, problems);
        if (problems.Count > 0)
        {
            return null;  // the areas of a broken graph mean nothing
        }

        return MatchProvinces(graph, provinces, problems);
    }

    private static void FindSamePlacePoints(BorderGraph graph, List<string> problems)
    {
        List<MapPoint> points = new List<MapPoint>(graph.Points);
        points.Sort((first, second) => GeometricOrder.ComparePositions(first.Position, second.Position));
        for (int i = 0; i + 1 < points.Count; i++)
        {
            if (points[i].Position == points[i + 1].Position)
            {
                problems.Add("Points '" + points[i].Id + "' and '" + points[i + 1].Id + "' are at the same place.");
            }
        }
    }

    private static void FindCrossings(BorderGraph graph, List<string> problems)
    {
        List<Border> borders = new List<Border>(graph.Borders);
        borders.Sort((first, second) => graph.BoxOf(first.Id).MinX.CompareTo(graph.BoxOf(second.Id).MinX));
        List<List<Position>> lines = new List<List<Position>>();
        foreach (Border border in borders)
        {
            lines.Add(graph.FullLine(border));
        }

        for (int a = 0; a < borders.Count; a++)
        {
            if (CrossesItself(lines[a]))
            {
                problems.Add("Border '" + borders[a].Id + "' crosses or touches itself.");
            }

            BoundingBox boxA = graph.BoxOf(borders[a].Id).Grow(Touch);
            for (int b = a + 1; b < borders.Count && graph.BoxOf(borders[b].Id).MinX <= boxA.MaxX; b++)
            {
                BoundingBox boxB = graph.BoxOf(borders[b].Id).Grow(Touch);
                if (boxA.Touches(boxB) && LinesMeetBadly(lines[a], boxB, lines[b], boxA))
                {
                    problems.Add("Borders '" + borders[a].Id + "' and '" + borders[b].Id
                        + "' cross or touch away from a shared junction point.");
                }
            }
        }
    }

    // Compares only the segments of each line that lie in the other line's box.
    private static bool LinesMeetBadly(List<Position> first, BoundingBox boxOfSecond, List<Position> second, BoundingBox boxOfFirst)
    {
        List<int> nearFirst = SegmentsIn(first, boxOfSecond);
        List<int> nearSecond = SegmentsIn(second, boxOfFirst);
        foreach (int i in nearFirst)
        {
            foreach (int j in nearSecond)
            {
                if (CrossingChecker.IsBadPair(first, i, second, j, Touch))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static List<int> SegmentsIn(List<Position> line, BoundingBox box)
    {
        List<int> indexes = new List<int>();
        for (int i = 0; i + 1 < line.Count; i++)
        {
            if (BoundingBox.OfSegment(line[i], line[i + 1]).Touches(box))
            {
                indexes.Add(i);
            }
        }

        return indexes;
    }

    // The same sweep inside one line: segments sorted along the line's
    // longer side (X or Y, so a mostly vertical border is not compared
    // segment by segment with all its others), each compared with those that
    // start before it ends. A segment and its two neighbours share a
    // position by design, so they are not compared.
    private static bool CrossesItself(List<Position> line)
    {
        BoundingBox box = BoundingBox.Around(line);
        bool alongY = box.MaxY - box.MinY > box.MaxX - box.MinX;
        List<int> order = new List<int>();
        for (int i = 0; i + 1 < line.Count; i++)
        {
            order.Add(i);
        }

        order.Sort((first, second) => Low(line, first, alongY).CompareTo(Low(line, second, alongY)));
        for (int a = 0; a < order.Count; a++)
        {
            int i = order[a];
            double high = High(line, i, alongY) + Touch;
            for (int b = a + 1; b < order.Count && Low(line, order[b], alongY) <= high; b++)
            {
                int j = order[b];
                if (Math.Abs(i - j) > 1 && CrossingChecker.IsBadPair(line, i, line, j, Touch))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The smaller and larger coordinate of segment i, along X or along Y.
    private static double Low(List<Position> line, int i, bool alongY)
    {
        return alongY ? Math.Min(line[i].Y, line[i + 1].Y) : Math.Min(line[i].X, line[i + 1].X);
    }

    private static double High(List<Position> line, int i, bool alongY)
    {
        return alongY ? Math.Max(line[i].Y, line[i + 1].Y) : Math.Max(line[i].X, line[i + 1].X);
    }

    // Each province must have exactly the borders of one area, and no two
    // provinces the same area. Comparing sets of border IDs is enough: two
    // different areas never have the same set of borders.
    private static Dictionary<string, Face> MatchProvinces(BorderGraph graph, IReadOnlyList<Province> provinces, List<string> problems)
    {
        Dictionary<string, List<Face>> facesOfBorder = new Dictionary<string, List<Face>>(StringComparer.Ordinal);
        Dictionary<Face, HashSet<string>> bordersOfFace = new Dictionary<Face, HashSet<string>>();
        foreach (Face face in FaceFinder.Find(graph).AllFaces())
        {
            HashSet<string> ids = BorderIds(face);
            bordersOfFace.Add(face, ids);
            foreach (string id in ids)
            {
                if (!facesOfBorder.ContainsKey(id))
                {
                    facesOfBorder.Add(id, new List<Face>());
                }

                facesOfBorder[id].Add(face);
            }
        }

        Dictionary<string, Face> matches = new Dictionary<string, Face>(StringComparer.Ordinal);
        Dictionary<Face, string> provinceOfFace = new Dictionary<Face, string>();
        foreach (Province province in provinces)
        {
            Face? match = FindFace(province, facesOfBorder, bordersOfFace);
            if (match == null)
            {
                problems.Add("Province '" + province.Id + "': its rings do not go exactly round one closed area of the map "
                    + "(for example a hole lying outside it, or a ring following a loose line).");
            }
            else if (provinceOfFace.TryGetValue(match, out string? other))
            {
                problems.Add("Provinces '" + other + "' and '" + province.Id + "' cover the same area.");
            }
            else
            {
                provinceOfFace.Add(match, province.Id);
                matches.Add(province.Id, match);
            }
        }

        return matches;
    }

    private static Face? FindFace(Province province, Dictionary<string, List<Face>> facesOfBorder, Dictionary<Face, HashSet<string>> bordersOfFace)
    {
        HashSet<string> wanted = new HashSet<string>(StringComparer.Ordinal);
        foreach (ProvinceRing ring in province.Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                wanted.Add(step.BorderId);
            }
        }

        if (wanted.Count == 0)
        {
            return null;
        }

        // The area must contain the province's first border, so only the
        // (at most two) areas along that border need comparing.
        string firstId = FirstBorderId(province);
        if (!facesOfBorder.TryGetValue(firstId, out List<Face>? candidates))
        {
            return null;  // a border that bounds no area at all (a loose line)
        }

        foreach (Face candidate in candidates)
        {
            if (bordersOfFace[candidate].SetEquals(wanted))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string FirstBorderId(Province province)
    {
        foreach (ProvinceRing ring in province.Rings)
        {
            if (ring.Steps.Count > 0)
            {
                return ring.Steps[0].BorderId;
            }
        }

        throw new InvalidOperationException("The province has no steps.");
    }

    private static HashSet<string> BorderIds(Face face)
    {
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (FaceCycle cycle in face.AllCycles)
        {
            foreach (BorderStep step in cycle.Steps)
            {
                ids.Add(step.BorderId);
            }
        }

        return ids;
    }
}
