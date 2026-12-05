// RiverDivision.cs
//
// WHAT: for "Straight cuts": checks whether the rivers already divide a
// piece of land into parts, one of which has about the wished share of the
// land. If so, the cut follows the river (CutSplitter.cs, step 4).
//
// WHY: the spec says rivers act as borders for both methods (3.6, 4.6).
// A straight cut cannot bend along a river, so instead a river that
// happens to divide the land well becomes the cut.
//
// "About the wished share": from 0.6 to 1.6 times it, and the rest from
// 0.6 to 1.6 times the wished rest (inferred; wide
// enough to prefer rivers, narrow enough that a tiny corner cut off by a
// river bend is never taken as a whole half).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Splitting;

/// <summary>Finds a division of land along rivers (see the file header).</summary>
public static class RiverDivision
{
    /// <summary>Finds the first part of a division along rivers.</summary>
    /// <param name="grid">The grid (its river cells).</param>
    /// <param name="cells">The piece of land to divide.</param>
    /// <param name="share">The wished share of the first part, from 0 to 1.</param>
    /// <returns>The cells of the first part, or null when the rivers give no good division.</returns>
    public static List<int>? FirstPart(SplitGrid grid, List<int> cells, double share)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(cells);
        List<List<int>> parts = PartsBetweenRivers(grid, cells);
        if (parts.Count < 2)
        {
            return null;
        }

        // The best candidate: a part alone, or everything but that part.
        List<int>? best = null;
        bool bestIsRest = false;
        double bestGap = double.MaxValue;
        foreach (List<int> part in parts)
        {
            double partShare = (double)part.Count / cells.Count;
            foreach (bool rest in new[] { false, true })
            {
                double candidate = rest ? 1 - partShare : partShare;
                // Both sides must be about right: the first part near the
                // wished share AND the rest near the rest (so "everything but
                // a tiny corner" is never taken for a big first part).
                double ratio = candidate / share;
                double restRatio = (1 - candidate) / (1 - share);
                bool close = ratio >= 0.6 && ratio <= 1.6 && restRatio >= 0.6 && restRatio <= 1.6;
                if (close && Math.Abs(candidate - share) < bestGap)
                {
                    bestGap = Math.Abs(candidate - share);
                    best = part;
                    bestIsRest = rest;
                }
            }
        }

        if (best == null)
        {
            return null;
        }

        if (!bestIsRest)
        {
            return best;
        }

        HashSet<int> inPart = new HashSet<int>(best);
        return cells.FindAll(cell => !inPart.Contains(cell));
    }

    // The connected parts of the non-river cells (side neighbours only).
    private static List<List<int>> PartsBetweenRivers(SplitGrid grid, List<int> cells)
    {
        HashSet<int> inPiece = new HashSet<int>(cells);
        HashSet<int> seen = new HashSet<int>();
        int[] sideSteps = { 1, -1, grid.Width, -grid.Width };
        List<List<int>> parts = new List<List<int>>();
        foreach (int start in cells)
        {
            if (grid.River[start] || seen.Contains(start))
            {
                continue;
            }

            List<int> part = new List<int> { start };
            seen.Add(start);
            for (int k = 0; k < part.Count; k++)
            {
                foreach (int step in sideSteps)
                {
                    int next = part[k] + step;
                    if (inPiece.Contains(next) && !grid.River[next] && seen.Add(next))
                    {
                        part.Add(next);
                    }
                }
            }

            parts.Add(part);
        }

        return parts;
    }
}
