// Enclaves.cs
//
// WHAT: finds the new provinces that are holes inside exactly one other
// new province: they touch that one province and nothing else (no other
// province, no coast).
//
// WHY: a light centre deep inside a heavy one's land can end up walled in
// (prototype lesson). Such an enclave looks like a mistake on a map. The
// growth gives its centre the weight of the province around it and grows
// again (GrowthSplitter.cs, spec 3.4).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Splitting;

/// <summary>Finds enclaves among the new provinces (see the file header).</summary>
public static class Enclaves
{
    /// <summary>Finds the enclaves.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="labels">For each cell: its province number, or -1.</param>
    /// <param name="count">How many province numbers there are.</param>
    /// <returns>Each enclave with the province around it, in province-number order.</returns>
    public static List<(int Hole, int Around)> Find(SplitGrid grid, int[] labels, int count)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(labels);

        // For each province: the one other province it touches (-1: none yet),
        // or "touches more than one, or the coast" (Open).
        const int None = -1;
        const int Open = -2;
        int[] touches = new int[count];
        Array.Fill(touches, None);
        int[] sideSteps = { 1, -1, grid.Width, -grid.Width };
        foreach (int cell in grid.LandCells)
        {
            int label = labels[cell];
            if (label < 0 || touches[label] == Open)
            {
                continue;
            }

            foreach (int step in sideSteps)
            {
                int next = cell + step;
                int other = grid.Land[next] ? labels[next] : Open;
                if (other == label)
                {
                    continue;
                }

                if (other < 0 || (touches[label] != None && touches[label] != other))
                {
                    touches[label] = Open;
                    break;
                }

                touches[label] = other;
            }
        }

        List<(int Hole, int Around)> result = new List<(int Hole, int Around)>();
        for (int label = 0; label < count; label++)
        {
            if (touches[label] >= 0)
            {
                result.Add((label, touches[label]));
            }
        }

        return result;
    }
}
