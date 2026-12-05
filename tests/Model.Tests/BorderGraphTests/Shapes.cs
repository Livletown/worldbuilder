// Shapes.cs
//
// WHAT: small helpers shared by the border-graph tests: write a line as a
// plain list of numbers, and find a junction by its position.
//
// WHY: tests read better as "Line(0, 5, 10, 5)" than as a list of
// "new Position(...)" calls.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

internal static class Shapes
{
    /// <summary>The snap distance used by most tests: 1 map unit.</summary>
    public const double Snap = 1;

    /// <summary>A line from numbers x0, y0, x1, y1, ... Example: Line(0, 5, 10, 5).</summary>
    public static Position[] Line(params double[] xy)
    {
        if (xy.Length % 2 != 0)
        {
            throw new ArgumentException("Numbers come in pairs (x, y).");
        }

        Position[] line = new Position[xy.Length / 2];
        for (int i = 0; i < line.Length; i++)
        {
            line[i] = new Position(xy[2 * i], xy[2 * i + 1]);
        }

        return line;
    }

    /// <summary>Adds the line with the standard snap distance, then checks the whole graph.</summary>
    public static AddLineResult Draw(BorderGraph graph, params double[] xy)
    {
        AddLineResult result = graph.AddLine(Line(xy), Snap);
        GraphChecks.AssertClean(graph, Snap);
        return result;
    }

    /// <summary>The ID of the junction at exactly this position (fails if there is none).</summary>
    public static string PointAt(BorderGraph graph, double x, double y)
    {
        foreach (MapPoint point in graph.Points)
        {
            if (point.Position == new Position(x, y))
            {
                return point.Id;
            }
        }

        throw new InvalidOperationException($"No junction at ({x}, {y}).");
    }

    /// <summary>The degree of the junction at exactly this position.</summary>
    public static int DegreeAt(BorderGraph graph, double x, double y)
    {
        return graph.DegreeOf(PointAt(graph, x, y));
    }

    /// <summary>All positions of all border lines.</summary>
    public static List<Position> AllPositions(BorderGraph graph)
    {
        List<Position> all = new List<Position>();
        foreach (Border border in graph.Borders)
        {
            all.AddRange(graph.FullLine(border));
        }

        return all;
    }
}
