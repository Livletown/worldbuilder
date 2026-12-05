// StrayBits.cs
//
// WHAT: makes sure every new province is ONE piece of land. A province in
// several pieces keeps its biggest piece; every other piece (a "stray
// bit") joins the neighbouring province it touches along the most cell
// sides (spec 3.5). Cells that no province reached (-1, for example a bit
// of land cut off by the grid) are stray bits too.
//
// WHY: growth makes one piece per province by construction, but straight
// cuts do not (a cut can leave a small piece beyond a bay), and a province
// in two pieces cannot be drawn as one province on the map.
//
// HOW: find the connected pieces (cells joined by a side, a "flood fill"),
// then move the stray ones. Moving one can join two pieces of another
// province, so this is repeated (at most 6 times, as in the prototype).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Splitting;

/// <summary>Joins stray bits of provinces to a neighbour (see the file header).</summary>
public static class StrayBits
{
    /// <summary>Joins the stray bits, changing the labels in place.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="labels">For each cell: its province number, or -1.</param>
    public static void Join(SplitGrid grid, int[] labels)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(labels);
        for (int pass = 0; pass < 6; pass++)
        {
            List<List<int>> pieces = FindPieces(grid, labels);

            // The biggest piece of each province (by its label) stays.
            Dictionary<int, int> biggest = new Dictionary<int, int>();
            for (int i = 0; i < pieces.Count; i++)
            {
                int label = labels[pieces[i][0]];
                if (label >= 0 && (!biggest.TryGetValue(label, out int kept) || pieces[i].Count > pieces[kept].Count))
                {
                    biggest[label] = i;
                }
            }

            bool changed = false;
            for (int i = 0; i < pieces.Count; i++)
            {
                int label = labels[pieces[i][0]];
                if (label >= 0 && biggest[label] == i)
                {
                    continue;
                }

                int to = MostTouched(grid, labels, pieces[i]);
                if (to >= 0)
                {
                    foreach (int cell in pieces[i])
                    {
                        labels[cell] = to;
                    }

                    changed = true;
                }
            }

            if (!changed)
            {
                return;
            }
        }
    }

    /// <summary>
    /// Joins every province smaller than a number of cells to the neighbour
    /// it touches most (a province of one or two cells cannot carry a
    /// border style, and its lines would be lost among its neighbours'
    /// bends). The split then makes fewer provinces than asked, which the
    /// preview shows.
    /// </summary>
    /// <param name="grid">The grid.</param>
    /// <param name="labels">For each cell: its province number, or -1; changed in place.</param>
    /// <param name="fewestCells">The fewest cells a province must have.</param>
    public static void JoinTiny(SplitGrid grid, int[] labels, int fewestCells)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(labels);
        foreach (List<int> piece in FindPieces(grid, labels))
        {
            if (piece.Count >= fewestCells || labels[piece[0]] < 0)
            {
                continue;
            }

            int to = MostTouched(grid, labels, piece);
            if (to >= 0)
            {
                foreach (int cell in piece)
                {
                    labels[cell] = to;
                }
            }
        }
    }

    // The connected pieces of land with one label each (side neighbours only).
    private static List<List<int>> FindPieces(SplitGrid grid, int[] labels)
    {
        int[] sideSteps = { 1, -1, grid.Width, -grid.Width };
        bool[] seen = new bool[labels.Length];
        List<List<int>> pieces = new List<List<int>>();
        foreach (int start in grid.LandCells)
        {
            if (seen[start])
            {
                continue;
            }

            List<int> piece = new List<int> { start };
            seen[start] = true;
            for (int k = 0; k < piece.Count; k++)
            {
                foreach (int step in sideSteps)
                {
                    int next = piece[k] + step;
                    if (grid.Land[next] && !seen[next] && labels[next] == labels[start])
                    {
                        seen[next] = true;
                        piece.Add(next);
                    }
                }
            }

            pieces.Add(piece);
        }

        return pieces;
    }

    // The province touched along the most cell sides by a piece, or -1 when none (the lowest number wins a tie).
    private static int MostTouched(SplitGrid grid, int[] labels, List<int> piece)
    {
        int own = labels[piece[0]];
        Dictionary<int, int> sides = new Dictionary<int, int>();
        int[] sideSteps = { 1, -1, grid.Width, -grid.Width };
        foreach (int cell in piece)
        {
            foreach (int step in sideSteps)
            {
                int next = cell + step;
                int other = labels[next];
                if (grid.Land[next] && other >= 0 && other != own)
                {
                    sides[other] = sides.GetValueOrDefault(other) + 1;
                }
            }
        }

        int best = -1;
        int bestSides = 0;
        foreach (KeyValuePair<int, int> entry in sides)
        {
            if (entry.Value > bestSides || (entry.Value == bestSides && entry.Key < best))
            {
                best = entry.Key;
                bestSides = entry.Value;
            }
        }

        return best;
    }
}
