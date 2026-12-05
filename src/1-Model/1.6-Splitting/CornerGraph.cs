// CornerGraph.cs
//
// WHAT: the network of cell edges that separate two new provinces: its
// points are grid corners, its links are the separating edges. Used only
// by BorderTracer.cs, which walks along it.
//
// WHY A SEPARATE FILE: building the network (which edge separates whom,
// which corner is on the coast) is one job; walking it into lines is
// another. Each file stays short.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Splitting;

/// <summary>The separating cell edges, as a network of grid corners (see the file header).</summary>
internal sealed class CornerGraph
{
    private readonly SplitGrid grid;
    private readonly Dictionary<int, List<int>> links = new Dictionary<int, List<int>>();
    private readonly Dictionary<long, (int First, int Second)> sides = new Dictionary<long, (int First, int Second)>();
    private readonly HashSet<long> used = new HashSet<long>();

    private CornerGraph(SplitGrid grid)
    {
        this.grid = grid;
    }

    /// <summary>The corners that have at least one separating edge, in number order.</summary>
    public List<int> Corners { get; } = new List<int>();

    /// <summary>Builds the network from the divided grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="labels">For each cell: its province number, or -1.</param>
    /// <returns>The network.</returns>
    public static CornerGraph Build(SplitGrid grid, int[] labels)
    {
        CornerGraph graph = new CornerGraph(grid);
        int cornerWidth = grid.Width + 1;
        foreach (int cell in grid.LandCells)
        {
            // Cells no province reached (-1) make no border: they join whatever surrounds them on the map.
            if (labels[cell] < 0)
            {
                continue;
            }

            int column = cell % grid.Width;
            int row = cell / grid.Width;

            // The edge on the cell's right: from its top-right to its bottom-right corner.
            int right = cell + 1;
            if (grid.Land[right] && labels[right] >= 0 && labels[right] != labels[cell])
            {
                graph.Add((row * cornerWidth) + column + 1, ((row + 1) * cornerWidth) + column + 1, labels[cell], labels[right]);
            }

            // The edge below the cell: from its bottom-left to its bottom-right corner.
            int below = cell + grid.Width;
            if (grid.Land[below] && labels[below] >= 0 && labels[below] != labels[cell])
            {
                graph.Add(((row + 1) * cornerWidth) + column, ((row + 1) * cornerWidth) + column + 1, labels[cell], labels[below]);
            }
        }

        graph.Corners.Sort();
        return graph;
    }

    /// <summary>The corners linked to this one.</summary>
    /// <param name="corner">A corner of the network.</param>
    /// <returns>Its neighbours, in the order the edges were found.</returns>
    public List<int> Neighbours(int corner)
    {
        return links[corner];
    }

    /// <summary>True when a line must stop here: not exactly two links, or on the coast.</summary>
    /// <param name="corner">A corner of the network.</param>
    /// <returns>True for a meeting point.</returns>
    public bool IsStop(int corner)
    {
        return links[corner].Count != 2 || IsCoast(corner);
    }

    /// <summary>True when one of the four cells round a corner is not land (sea, a hole, or outside the province).</summary>
    /// <param name="corner">A corner number.</param>
    /// <returns>True on the coast.</returns>
    public bool IsCoast(int corner)
    {
        int cornerWidth = grid.Width + 1;
        int column = corner % cornerWidth;
        int row = corner / cornerWidth;
        for (int dy = -1; dy <= 0; dy++)
        {
            for (int dx = -1; dx <= 0; dx++)
            {
                int c = column + dx;
                int r = row + dy;
                if (c < 0 || r < 0 || c >= grid.Width || r >= grid.Height || !grid.Land[(r * grid.Width) + c])
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The two provinces on either side of an edge.</summary>
    /// <param name="from">One end of the edge.</param>
    /// <param name="to">The other end.</param>
    /// <returns>The two province numbers.</returns>
    public (int First, int Second) SidesOf(int from, int to)
    {
        return sides[KeyOf(from, to)];
    }

    /// <summary>True when the edge was already walked.</summary>
    /// <param name="from">One end of the edge.</param>
    /// <param name="to">The other end.</param>
    /// <returns>True when used.</returns>
    public bool IsUsed(int from, int to)
    {
        return used.Contains(KeyOf(from, to));
    }

    /// <summary>Marks an edge as walked.</summary>
    /// <param name="from">One end of the edge.</param>
    /// <param name="to">The other end.</param>
    public void MarkUsed(int from, int to)
    {
        used.Add(KeyOf(from, to));
    }

    // One number for an edge, the same whichever end is named first.
    private static long KeyOf(int from, int to)
    {
        int low = Math.Min(from, to);
        int high = Math.Max(from, to);
        return ((long)low << 32) | (uint)high;
    }

    private void Add(int from, int to, int first, int second)
    {
        foreach ((int a, int b) in new[] { (from, to), (to, from) })
        {
            if (!links.TryGetValue(a, out List<int>? list))
            {
                list = new List<int>();
                links[a] = list;
                Corners.Add(a);
            }

            list.Add(b);
        }

        sides[KeyOf(from, to)] = (first, second);
    }
}
