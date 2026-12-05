// GrowthSplitter.cs
//
// WHAT: "Grow from centres", the default method (spec, section 3.1): every
// centre grows at once over the grid until the provinces meet.
//
// HOW, step by step:
//   1. Centres: the pins, then free centres spread out (CentrePicker.cs).
//      Each gets a random weight exp(0.6 x variation x bell-curve number):
//      a heavier centre grows faster, so its province is bigger. Pinned
//      centres are never lighter than 1, so a neighbour cannot swallow them.
//   2. Growth ("multi-source Dijkstra": E. W. Dijkstra, "A note on two
//      problems in connexion with graphs", 1959, started from every centre
//      at once): a cell joins the centre that reaches it at the lowest cost
//      divided by that centre's weight. Each cell is reached through a cell
//      of the same province, so every province is one piece. The cost of a
//      step (GrowthCosts.cs) grows with the noise field (irregular borders),
//      the stretch, and crossing a river.
//   3. Evenness (Lloyd relaxation: S. Lloyd, "Least squares quantization
//      in PCM", 1982): free centres move to the middle of their province and
//      everything grows again, up to 10 times. Pinned centres never move.
//   4. Enclaves: a centre that ended up as a hole inside one other province
//      takes that province's weight, and everything grows again (up to 6
//      times, spec 3.4). A province of only a few cells (a light centre
//      squeezed by heavy neighbours: with size variation 1, one split into
//      6 lost a province this way in the tests) gets at least the average
//      weight in the same rounds, so the number asked for is kept.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Divides the grid by growing from centres (see the file header).</summary>
public static class GrowthSplitter
{
    // The eight neighbours of a cell: column step, row step.
    private static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    private static readonly int[] StepY = { 0, 0, 1, -1, 1, -1, 1, -1 };

    /// <summary>Divides the land.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="settings">The settings (count, evenness, variation...).</param>
    /// <param name="count">How many provinces.</param>
    /// <param name="costs">The cost of each step (noise, stretch, rivers).</param>
    /// <param name="random">The random numbers to use.</param>
    /// <param name="fewestCells">The fewest cells a province should have (smaller ones get a heavier centre, step 4).</param>
    /// <returns>For each cell: the number of its new province (from 0), or -1 outside the land. Pins are provinces 0, 1, 2...</returns>
    public static int[] Split(SplitGrid grid, SplitSettings settings, int count, GrowthCosts costs, SeededRandom random, int fewestCells)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(costs);
        ArgumentNullException.ThrowIfNull(random);
        List<Position> pinPlaces = new List<Position>();
        foreach (PinnedCentre pin in settings.Pins)
        {
            pinPlaces.Add(pin.Where);
        }

        List<int> centres = CentrePicker.Pick(grid, pinPlaces, count, random);
        int pinned = Math.Min(pinPlaces.Count, centres.Count);
        double[] weights = new double[centres.Count];
        for (int i = 0; i < weights.Length; i++)
        {
            double weight = SplitMath.Exp(0.6 * settings.SizeVariation * SplitMath.Gauss(random));
            weights[i] = i < pinned ? Math.Max(1, weight) : weight;
        }

        int[] labels = Grow(grid, centres, weights, costs);
        int rounds = (int)Math.Round(settings.Evenness * 10);
        for (int round = 0; round < rounds; round++)
        {
            MoveToMiddles(grid, centres, pinned, labels);
            labels = Grow(grid, centres, weights, costs);
        }

        return FixEnclavesAndTiny(grid, centres, weights, costs, labels, fewestCells);
    }

    // Step 4 of the file header: up to 6 more growths, each giving heavier
    // centres to the enclaves and the tiny provinces of the one before.
    private static int[] FixEnclavesAndTiny(SplitGrid grid, List<int> centres, double[] weights, GrowthCosts costs, int[] labels, int fewestCells)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            List<(int Hole, int Around)> enclaves = Enclaves.Find(grid, labels, centres.Count);
            List<int> tiny = TinyProvinces(grid, labels, centres.Count, fewestCells);
            if (enclaves.Count == 0 && tiny.Count == 0)
            {
                break;
            }

            foreach ((int hole, int around) in enclaves)
            {
                weights[hole] = Math.Max(weights[hole], weights[around]);
            }

            double average = Average(weights);
            foreach (int small in tiny)
            {
                weights[small] = Math.Max(weights[small] * 1.5, average);
            }

            labels = Grow(grid, centres, weights, costs);
        }

        return labels;
    }

    // The provinces with fewer cells than the fewest allowed.
    private static List<int> TinyProvinces(SplitGrid grid, int[] labels, int count, int fewestCells)
    {
        int[] cells = new int[count];
        foreach (int cell in grid.LandCells)
        {
            if (labels[cell] >= 0)
            {
                cells[labels[cell]]++;
            }
        }

        List<int> tiny = new List<int>();
        for (int label = 0; label < count; label++)
        {
            if (cells[label] < fewestCells)
            {
                tiny.Add(label);
            }
        }

        return tiny;
    }

    private static double Average(double[] values)
    {
        double sum = 0;
        foreach (double value in values)
        {
            sum += value;
        }

        return sum / values.Length;
    }

    /// <summary>Grows every centre at once (step 2 of the file header).</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="centres">The centre cells.</param>
    /// <param name="weights">One weight per centre, above 0.</param>
    /// <param name="costs">The step costs.</param>
    /// <returns>For each cell: its province number, or -1.</returns>
    public static int[] Grow(SplitGrid grid, IReadOnlyList<int> centres, IReadOnlyList<double> weights, GrowthCosts costs)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(centres);
        ArgumentNullException.ThrowIfNull(weights);
        ArgumentNullException.ThrowIfNull(costs);
        int cells = grid.Width * grid.Height;
        double[] key = new double[cells];   // best cost / weight found so far
        double[] spent = new double[cells]; // the cost itself (before dividing by the weight)
        int[] labels = new int[cells];
        bool[] done = new bool[cells];
        Array.Fill(key, double.PositiveInfinity);
        Array.Fill(labels, -1);

        // The queue gives back the cell with the smallest key first.
        PriorityQueue<int, double> queue = new PriorityQueue<int, double>();
        for (int i = 0; i < centres.Count; i++)
        {
            key[centres[i]] = 0;
            labels[centres[i]] = i;
            queue.Enqueue(centres[i], 0);
        }

        while (queue.TryDequeue(out int cell, out double cellKey))
        {
            // A cell can be in the queue several times; only its best entry counts.
            if (done[cell] || cellKey > key[cell])
            {
                continue;
            }

            done[cell] = true;
            int label = labels[cell];
            for (int d = 0; d < StepX.Length; d++)
            {
                int next = cell + StepX[d] + (StepY[d] * grid.Width);
                if (!grid.Land[next] || done[next])
                {
                    continue;
                }

                double cost = spent[cell] + costs.StepCost(cell, next, StepX[d], StepY[d]);
                double nextKey = cost / weights[label];
                if (nextKey < key[next])
                {
                    key[next] = nextKey;
                    spent[next] = cost;
                    labels[next] = label;
                    queue.Enqueue(next, nextKey);
                }
            }
        }

        return labels;
    }

    // Moves each free centre to the land cell of its own province nearest
    // to the province's middle (its average cell position).
    private static void MoveToMiddles(SplitGrid grid, List<int> centres, int pinned, int[] labels)
    {
        double[] sumX = new double[centres.Count];
        double[] sumY = new double[centres.Count];
        int[] cellCount = new int[centres.Count];
        foreach (int cell in grid.LandCells)
        {
            int label = labels[cell];
            if (label >= 0)
            {
                sumX[label] += cell % grid.Width;
                sumY[label] += cell / grid.Width;
                cellCount[label]++;
            }
        }

        double[] bestDistance = new double[centres.Count];
        Array.Fill(bestDistance, double.MaxValue);
        foreach (int cell in grid.LandCells)
        {
            int label = labels[cell];
            if (label < pinned || cellCount[label] == 0)
            {
                continue;
            }

            double dx = (cell % grid.Width) - (sumX[label] / cellCount[label]);
            double dy = (cell / grid.Width) - (sumY[label] / cellCount[label]);
            double distance = (dx * dx) + (dy * dy);
            if (distance < bestDistance[label])
            {
                bestDistance[label] = distance;
                centres[label] = cell;
            }
        }
    }
}
