// CentrePicker.cs
//
// WHAT: chooses the starting cells ("centres") of the new provinces for
// "Grow from centres": first the centres the user pinned, then free ones
// spread over the land.
//
// HOW ("best-candidate sampling", D. Mitchell, "Spectrally optimal
// sampling for distribution ray tracing", SIGGRAPH 1991): for each free
// centre, draw 12 random land cells and keep the one farthest from every
// centre already chosen. The result is random but evenly spread, without
// the clumps of plain random choice. Sizes then follow from where the
// centres are, not from fixed rules (spec 2.3).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Chooses the centres of the new provinces (see the file header).</summary>
public static class CentrePicker
{
    // Random land cells tried for each free centre.
    private const int Candidates = 12;

    /// <summary>Chooses the centres.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="pins">The pinned centres' positions (those outside the land are moved to the nearest land cell).</param>
    /// <param name="count">How many centres in all (pins included).</param>
    /// <param name="random">The random numbers to use.</param>
    /// <returns>The centre cells: the pins first, in their order, then the free ones. Never two on the same cell.</returns>
    public static List<int> Pick(SplitGrid grid, IReadOnlyList<Position> pins, int count, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(pins);
        ArgumentNullException.ThrowIfNull(random);
        List<int> centres = new List<int>();
        HashSet<int> used = new HashSet<int>();
        foreach (Position pin in pins)
        {
            int cell = NearestLandCell(grid, pin, used);
            if (cell >= 0)
            {
                centres.Add(cell);
                used.Add(cell);
            }
        }

        int wanted = Math.Min(count, grid.LandCells.Count);
        while (centres.Count < wanted)
        {
            int best = -1;
            double bestDistance = -1;
            for (int k = 0; k < Candidates; k++)
            {
                int cell = grid.LandCells[random.NextInt(grid.LandCells.Count)];
                if (used.Contains(cell))
                {
                    continue;
                }

                double distance = DistanceToNearest(grid, cell, centres);
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    best = cell;
                }
            }

            if (best >= 0)
            {
                centres.Add(best);
                used.Add(best);
            }
        }

        return centres;
    }

    /// <summary>The distance, in cells, between the middles of two cells.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="first">A cell.</param>
    /// <param name="second">Another cell.</param>
    /// <returns>The distance.</returns>
    public static double CellDistance(SplitGrid grid, int first, int second)
    {
        ArgumentNullException.ThrowIfNull(grid);
        double dx = (first % grid.Width) - (second % grid.Width);
        double dy = (first / grid.Width) - (second / grid.Width);
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    private static double DistanceToNearest(SplitGrid grid, int cell, List<int> centres)
    {
        double nearest = double.MaxValue;
        foreach (int centre in centres)
        {
            nearest = Math.Min(nearest, CellDistance(grid, cell, centre));
        }

        return nearest;
    }

    // The land cell nearest to a position that is not used yet, or -1 when there is none.
    private static int NearestLandCell(SplitGrid grid, Position where, HashSet<int> used)
    {
        int cell = grid.CellAt(where);
        if (cell >= 0 && grid.Land[cell] && !used.Contains(cell))
        {
            return cell;
        }

        int best = -1;
        double bestDistance = double.MaxValue;
        foreach (int land in grid.LandCells)
        {
            double distance = SegmentMath.Distance(grid.CentreOf(land), where);
            if (!used.Contains(land) && distance < bestDistance)
            {
                bestDistance = distance;
                best = land;
            }
        }

        return best;
    }
}
