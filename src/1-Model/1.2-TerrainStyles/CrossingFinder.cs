// CrossingFinder.cs
//
// WHAT: finds where a line crosses itself, and which pieces of the line
// cross a given list of other lines.
//
// WHY: a border must never cross itself (the map would have no clear
// inside and outside). Every generated line is checked before it is used.
//
// How: testing every pair of segments takes n x n tests (4 million for
// 2,000 segments). Instead the segments are sorted into square cells of a
// grid (Ericson, "Real-Time Collision Detection", 2005, chapter 7), and
// only segments sharing a cell are tested. The exact test is
// SegmentMath.TryCrossing from 1.1.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Geometry;

namespace FantasyMap.Model.TerrainStyles;

/// <summary>Self-crossing search for generated lines (see the file header).</summary>
public static class CrossingFinder
{
    /// <summary>
    /// Finds the segments of a line that cross another, non-neighbouring
    /// segment of the same line. Segment i joins positions i and i + 1.
    /// </summary>
    /// <param name="line">The positions; if the first equals the last, the line is a loop.</param>
    /// <returns>The indexes of crossing segments, smallest first; empty when the line is clean.</returns>
    public static List<int> FindSelfCrossings(IReadOnlyList<Position> line)
    {
        ArgumentNullException.ThrowIfNull(line);
        int segmentCount = line.Count - 1;
        SortedSet<int> bad = new SortedSet<int>();
        if (segmentCount < 3)
        {
            return new List<int>();
        }

        bool loop = line[0] == line[line.Count - 1];
        Dictionary<(long Column, long Row), List<int>> cells = FillGrid(line, out double cellSize);
        HashSet<(int First, int Second)> tested = new HashSet<(int First, int Second)>();
        foreach (List<int> cell in cells.Values)
        {
            for (int a = 0; a < cell.Count; a++)
            {
                for (int b = a + 1; b < cell.Count; b++)
                {
                    int i = Math.Min(cell[a], cell[b]);
                    int j = Math.Max(cell[a], cell[b]);

                    // Neighbouring segments share a position: that is not a crossing.
                    // In a loop, the first and the last segment are neighbours too.
                    if (j - i < 2 || (loop && i == 0 && j == segmentCount - 1) || !tested.Add((i, j)))
                    {
                        continue;
                    }

                    if (SegmentMath.TryCrossing(line[i], line[i + 1], line[j], line[j + 1], out SegmentCrossing _))
                    {
                        bad.Add(i);
                        bad.Add(j);
                    }
                }
            }
        }

        return new List<int>(bad);
    }

    // Puts each segment into every grid cell its box touches. The cell side
    // is four times the average segment length: small enough to keep cells
    // nearly empty, large enough that a segment rarely spans many cells.
    private static Dictionary<(long Column, long Row), List<int>> FillGrid(IReadOnlyList<Position> line, out double cellSize)
    {
        double total = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            total += SegmentMath.Distance(line[i], line[i + 1]);
        }

        cellSize = Math.Max(4 * total / (line.Count - 1), 1e-9);
        Dictionary<(long Column, long Row), List<int>> cells = new Dictionary<(long Column, long Row), List<int>>();
        for (int i = 0; i + 1 < line.Count; i++)
        {
            long firstColumn = (long)Math.Floor(Math.Min(line[i].X, line[i + 1].X) / cellSize);
            long lastColumn = (long)Math.Floor(Math.Max(line[i].X, line[i + 1].X) / cellSize);
            long firstRow = (long)Math.Floor(Math.Min(line[i].Y, line[i + 1].Y) / cellSize);
            long lastRow = (long)Math.Floor(Math.Max(line[i].Y, line[i + 1].Y) / cellSize);
            for (long column = firstColumn; column <= lastColumn; column++)
            {
                for (long row = firstRow; row <= lastRow; row++)
                {
                    if (!cells.TryGetValue((column, row), out List<int>? cell))
                    {
                        cell = new List<int>();
                        cells.Add((column, row), cell);
                    }

                    cell.Add(i);
                }
            }
        }

        return cells;
    }
}
