// RegionGrid.cs
//
// WHAT: a grid of square cells laid over one region, telling for each cell
// whether its centre is inside the region and how far it is from the
// region's edge (in map units). Example: in a round region 100 units wide,
// the centre cell is about 50 units from the edge, a cell near the coast
// only a few.
//
// WHY: "how thick is the region here?" is the question that decides how
// large a name can be written at each place. A grid answers it for every
// place at once, whatever the shape (holes and islands included).
//
// HOW, in two classic steps:
//   1. Inside or outside: "scanline filling" (used by every drawing program):
//      for each row of cells, find where the row's centre line crosses the
//      edge; between the 1st and 2nd crossing it is inside, between the 2nd
//      and 3rd outside, and so on (the "even-odd" rule, which also makes holes).
//   2. Distance to the edge: a "chamfer distance transform" (Borgefors,
//      "Distance transformations in digital images", 1986): two sweeps over
//      the grid, adding 3 for a step to a side neighbour and 4 for a step to
//      a corner neighbour (3 and 4 are close to 1 and the square root of 2,
//      times 3). Whole numbers only, so every computer gives the same result.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Labels;

/// <summary>Inside cells and their distance to the edge, over one region (see the file header).</summary>
public sealed class RegionGrid
{
    // The step costs of the chamfer distance (see the file header).
    private const int SideStep = 3;
    private const int CornerStep = 4;

    // Distance of each cell in steps of SideStep (0 = outside), row by row.
    private readonly int[] steps;

    /// <summary>Lays a grid over a region and measures it.</summary>
    /// <param name="edgeLines">The region's edge lines: together they must close (every ring of the region, holes included).</param>
    /// <param name="cellsAcross">How many cells cover the longer side of the region's box (at least 2).</param>
    public RegionGrid(IReadOnlyList<IReadOnlyList<Position>> edgeLines, int cellsAcross)
    {
        ArgumentNullException.ThrowIfNull(edgeLines);
        List<Position> all = new List<Position>();
        foreach (IReadOnlyList<Position> line in edgeLines)
        {
            all.AddRange(line);
        }

        BoundingBox box = all.Count == 0 ? new BoundingBox(0, 0, 1, 1) : BoundingBox.Around(all);
        double longer = Math.Max(box.MaxX - box.MinX, box.MaxY - box.MinY);
        CellSize = longer > 0 ? longer / Math.Max(2, cellsAcross) : 1;

        // One empty cell all round, so the outermost cells are always outside.
        OriginX = box.MinX - CellSize;
        OriginY = box.MinY - CellSize;
        Columns = (int)Math.Ceiling((box.MaxX - box.MinX) / CellSize) + 2;
        Rows = (int)Math.Ceiling((box.MaxY - box.MinY) / CellSize) + 2;
        steps = new int[Columns * Rows];
        FillInside(edgeLines);
        MeasureDistances();
    }

    /// <summary>The side of one cell, in map units.</summary>
    public double CellSize { get; }

    /// <summary>The left edge of the grid, in map units.</summary>
    public double OriginX { get; }

    /// <summary>The top edge of the grid, in map units.</summary>
    public double OriginY { get; }

    /// <summary>How many columns of cells.</summary>
    public int Columns { get; }

    /// <summary>How many rows of cells.</summary>
    public int Rows { get; }

    /// <summary>True when the cell's centre is inside the region.</summary>
    /// <param name="column">The column, from 0.</param>
    /// <param name="row">The row, from 0.</param>
    /// <returns>True inside, false outside or off the grid.</returns>
    public bool IsInside(int column, int row)
    {
        return column >= 0 && row >= 0 && column < Columns && row < Rows && steps[(row * Columns) + column] > 0;
    }

    /// <summary>
    /// How far the cell's centre is from the region's edge, in map units
    /// (about: the chamfer distance is within 6% of the true one). 0 outside.
    /// </summary>
    /// <param name="column">The column, from 0.</param>
    /// <param name="row">The row, from 0.</param>
    /// <returns>The distance, or 0 when outside.</returns>
    public double DistanceAt(int column, int row)
    {
        if (!IsInside(column, row))
        {
            return 0;
        }

        // A cell next to the outside has 3 steps (1 cell) but its centre is
        // only half a cell from the edge between them: take that half off.
        return ((steps[(row * Columns) + column] / (double)SideStep) - 0.5) * CellSize;
    }

    /// <summary>The centre of a cell, in map units.</summary>
    /// <param name="column">The column, from 0.</param>
    /// <param name="row">The row, from 0.</param>
    /// <returns>The position.</returns>
    public Position CentreOf(int column, int row)
    {
        return new Position(OriginX + ((column + 0.5) * CellSize), OriginY + ((row + 0.5) * CellSize));
    }

    // Step 1 (see the file header): marks inside cells with a large number.
    private void FillInside(IReadOnlyList<IReadOnlyList<Position>> edgeLines)
    {
        List<double>[] crossings = new List<double>[Rows];
        for (int row = 0; row < Rows; row++)
        {
            crossings[row] = new List<double>();
        }

        foreach (IReadOnlyList<Position> line in edgeLines)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                AddCrossings(line[i], line[i + 1], crossings);
            }
        }

        for (int row = 0; row < Rows; row++)
        {
            List<double> xs = crossings[row];
            xs.Sort();
            for (int k = 0; k + 1 < xs.Count; k += 2)
            {
                // Cells whose centre x lies between the two crossings.
                int first = (int)Math.Ceiling(((xs[k] - OriginX) / CellSize) - 0.5);
                int last = (int)Math.Ceiling(((xs[k + 1] - OriginX) / CellSize) - 0.5) - 1;
                for (int column = Math.Max(0, first); column <= Math.Min(Columns - 1, last); column++)
                {
                    steps[(row * Columns) + column] = int.MaxValue / 2;
                }
            }
        }
    }

    // Adds where one segment crosses the centre line of each row. A row
    // counts when its centre y is in [lower y, upper y): the half-open rule
    // counts a shared end of two segments exactly once.
    private void AddCrossings(Position a, Position b, List<double>[] crossings)
    {
        if (a.Y == b.Y)
        {
            return;
        }

        double low = Math.Min(a.Y, b.Y);
        double high = Math.Max(a.Y, b.Y);
        int firstRow = Math.Max(0, (int)Math.Ceiling(((low - OriginY) / CellSize) - 0.5));
        int lastRow = Math.Min(Rows - 1, (int)Math.Ceiling(((high - OriginY) / CellSize) - 0.5) - 1);
        for (int row = firstRow; row <= lastRow; row++)
        {
            double y = OriginY + ((row + 0.5) * CellSize);
            double x = a.X + ((y - a.Y) * (b.X - a.X) / (b.Y - a.Y));
            crossings[row].Add(x);
        }
    }

    // Step 2 (see the file header): two sweeps, forward then backward.
    private void MeasureDistances()
    {
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                Relax(column, row, column - 1, row, SideStep);
                Relax(column, row, column - 1, row - 1, CornerStep);
                Relax(column, row, column, row - 1, SideStep);
                Relax(column, row, column + 1, row - 1, CornerStep);
            }
        }

        for (int row = Rows - 1; row >= 0; row--)
        {
            for (int column = Columns - 1; column >= 0; column--)
            {
                Relax(column, row, column + 1, row, SideStep);
                Relax(column, row, column + 1, row + 1, CornerStep);
                Relax(column, row, column, row + 1, SideStep);
                Relax(column, row, column - 1, row + 1, CornerStep);
            }
        }
    }

    // An inside cell is never farther than a neighbour plus the step to it.
    // Cells off the grid count as outside (distance 0).
    private void Relax(int column, int row, int otherColumn, int otherRow, int step)
    {
        int here = (row * Columns) + column;
        if (steps[here] == 0)
        {
            return;
        }

        int other = 0;
        if (otherColumn >= 0 && otherRow >= 0 && otherColumn < Columns && otherRow < Rows)
        {
            other = steps[(otherRow * Columns) + otherColumn];
        }

        if (other + step < steps[here])
        {
            steps[here] = other + step;
        }
    }
}
