// BorderTracer.cs
//
// WHAT: turns the divided grid into border lines. Every cell edge between
// two different new provinces is a piece of border; the pieces are chained
// into lines that run from one meeting point to the next (spec 4.1). A
// meeting point is a grid corner where three or more provinces meet, or a
// corner on the coast (the province's outline, holes included). A border
// that meets nothing (round a province inside another) is a closed loop.
//
// WHY: each traced line is later drawn on the map as one styled border
// (SplitPlanner.cs), exactly like a line drawn with the pen.
//
// Grid corners are numbered like cells, on a grid one wider and one
// taller: corner = row * (Width + 1) + column.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Splitting;

/// <summary>One traced border line (see the file header).</summary>
public sealed class TracedBorder
{
    /// <summary>Creates a traced border.</summary>
    /// <param name="corners">The grid corners along it, at least 2.</param>
    /// <param name="first">The province on one side.</param>
    /// <param name="second">The province on the other side.</param>
    /// <param name="startsAtCoast">True when the first corner is on the coast.</param>
    /// <param name="endsAtCoast">True when the last corner is on the coast.</param>
    public TracedBorder(List<int> corners, int first, int second, bool startsAtCoast, bool endsAtCoast)
    {
        Corners = corners;
        First = first;
        Second = second;
        StartsAtCoast = startsAtCoast;
        EndsAtCoast = endsAtCoast;
    }

    /// <summary>The grid corners along the line.</summary>
    public List<int> Corners { get; }

    /// <summary>The province on one side.</summary>
    public int First { get; }

    /// <summary>The province on the other side.</summary>
    public int Second { get; }

    /// <summary>True when the first corner is on the coast.</summary>
    public bool StartsAtCoast { get; }

    /// <summary>True when the last corner is on the coast.</summary>
    public bool EndsAtCoast { get; }

    /// <summary>True when the line comes back to its start (a loop round a province inside another).</summary>
    public bool IsClosed
    {
        get { return Corners.Count > 3 && Corners[0] == Corners[Corners.Count - 1]; }
    }
}

/// <summary>Traces the borders between new provinces (see the file header).</summary>
public static class BorderTracer
{
    /// <summary>Traces every border.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="labels">For each cell: its province number, or -1.</param>
    /// <returns>The border lines, in a fixed order (by their first corner).</returns>
    public static List<TracedBorder> Trace(SplitGrid grid, int[] labels)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(labels);
        CornerGraph graph = CornerGraph.Build(grid, labels);
        List<TracedBorder> lines = new List<TracedBorder>();

        // Lines from meeting points first; whatever is left are closed loops.
        foreach (bool loops in new[] { false, true })
        {
            foreach (int corner in graph.Corners)
            {
                if (!loops && !graph.IsStop(corner))
                {
                    continue;
                }

                foreach (int next in graph.Neighbours(corner))
                {
                    if (!graph.IsUsed(corner, next))
                    {
                        lines.Add(Walk(graph, corner, next));
                    }
                }
            }
        }

        return lines;
    }

    /// <summary>The position of a grid corner, in map units.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="corner">A corner number.</param>
    /// <returns>The position.</returns>
    public static Position PositionOf(SplitGrid grid, int corner)
    {
        ArgumentNullException.ThrowIfNull(grid);
        return grid.CornerAt(corner % (grid.Width + 1), corner / (grid.Width + 1));
    }

    // Follows a line from a corner until the next meeting point (or back to the start).
    private static TracedBorder Walk(CornerGraph graph, int start, int next)
    {
        List<int> corners = new List<int> { start, next };
        (int first, int second) = graph.SidesOf(start, next);
        graph.MarkUsed(start, next);
        while (!graph.IsStop(corners[corners.Count - 1]) && corners[corners.Count - 1] != start)
        {
            int current = corners[corners.Count - 1];
            int following = -1;
            foreach (int candidate in graph.Neighbours(current))
            {
                if (!graph.IsUsed(current, candidate))
                {
                    following = candidate;
                    break;
                }
            }

            if (following < 0)
            {
                break;
            }

            graph.MarkUsed(current, following);
            corners.Add(following);
        }

        return new TracedBorder(corners, first, second, graph.IsCoast(start), graph.IsCoast(corners[corners.Count - 1]));
    }
}
