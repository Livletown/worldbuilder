// ProvinceChecks.cs
//
// WHAT: checks the rules a province map must always follow, used by the
// province tests after every edit, plus small helpers to build test maps.
//
// WHY: like GraphChecks for step 2a, these look at the whole map, not only
// at the province a test is about. The rules:
//   1. the border network is clean (GraphChecks, step 2a);
//   2. the map passes its own opening checks (ProvinceMap.FindProblems):
//      every province covers exactly one closed area, no two the same;
//   3. every closed area has a province (true for maps drawn from empty):
//      counted with Euler's formula for plane drawings, so the count does
//      not depend on the code being tested: areas = E - V + C, where E is
//      the number of borders, V of points and C of connected groups;
//   4. every ring step has its own province on its left, outer rings have
//      a positive area and holes a negative one.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

internal static class ProvinceChecks
{
    /// <summary>Draws a line with the standard snap distance (1) and checks the whole map.</summary>
    public static ProvinceChanges Draw(ProvinceMap map, params double[] xy)
    {
        ProvinceChanges changes = map.AddLine(Shapes.Line(xy), Shapes.Snap);
        AssertConsistent(map, Shapes.Snap, true);
        return changes;
    }

    /// <summary>Fails the test if the map breaks a rule of the file header.</summary>
    /// <param name="map">The map.</param>
    /// <param name="snapDistance">The snap distance the map was drawn with.</param>
    /// <param name="everyAreaIsAProvince">True for maps drawn from empty (rule 3).</param>
    public static void AssertConsistent(ProvinceMap map, double snapDistance, bool everyAreaIsAProvince)
    {
        GraphChecks.AssertClean(new BorderGraph(map.Points, map.Borders), snapDistance);
        List<string> problems = ProvinceMap.FindProblems(map.Points, map.Borders, map.Provinces);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        if (everyAreaIsAProvince)
        {
            Assert.Equal(CountAreas(map), map.ProvinceCount);
        }

        foreach (Province province in map.Provinces)
        {
            for (int r = 0; r < province.Rings.Count; r++)
            {
                foreach (BorderStep step in province.Rings[r].Steps)
                {
                    Assert.Equal(province.Id, map.ProvinceOnLeftOf(step));
                }

                double area = PolygonMath.TwiceSignedArea(Outline(map, province.Rings[r]));
                Assert.True(r == 0 ? area > 0 : area < 0, $"{province.Id} ring {r}: wrong direction (area {area})");
            }
        }
    }

    /// <summary>Euler's formula (rule 3 of the file header).</summary>
    public static int CountAreas(ProvinceMap map)
    {
        Dictionary<string, List<string>> neighbours = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (MapPoint point in map.Points)
        {
            neighbours.Add(point.Id, new List<string>());
        }

        foreach (Border border in map.Borders)
        {
            neighbours[border.StartPointId].Add(border.EndPointId);
            neighbours[border.EndPointId].Add(border.StartPointId);
        }

        int groups = 0;
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (MapPoint point in map.Points)
        {
            if (!seen.Add(point.Id))
            {
                continue;
            }

            groups++;
            Stack<string> toVisit = new Stack<string>();
            toVisit.Push(point.Id);
            while (toVisit.Count > 0)
            {
                foreach (string next in neighbours[toVisit.Pop()])
                {
                    if (seen.Add(next))
                    {
                        toVisit.Push(next);
                    }
                }
            }
        }

        return map.Borders.Count - map.Points.Count + groups;
    }

    /// <summary>The positions of a ring, each junction once.</summary>
    public static List<Position> Outline(ProvinceMap map, ProvinceRing ring)
    {
        List<Position> positions = new List<Position>();
        foreach (BorderStep step in ring.Steps)
        {
            List<Position> line = map.FullLine(map.GetBorder(step.BorderId));
            if (step.Reversed)
            {
                line.Reverse();
            }

            line.RemoveAt(line.Count - 1);
            positions.AddRange(line);
        }

        return positions;
    }

    /// <summary>The area of a province (outer ring minus holes).</summary>
    public static double Area(ProvinceMap map, string provinceId)
    {
        double twice = 0;
        foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
        {
            twice += PolygonMath.TwiceSignedArea(Outline(map, ring));
        }

        return twice / 2;
    }

    /// <summary>The province under a position (fails if none).</summary>
    public static Province At(ProvinceMap map, double x, double y)
    {
        string? id = map.FindProvinceAt(new Position(x, y));
        Assert.True(id != null, $"No province at ({x}, {y}).");
        return map.GetProvince(id!);
    }

    /// <summary>A province map holding one square of the given size (corner at 0, 0).</summary>
    public static ProvinceMap Square(double size)
    {
        ProvinceMap map = new ProvinceMap();
        Draw(map, 0, 0, size, 0, size, size, 0, size, 0, 0);
        return map;
    }
}
