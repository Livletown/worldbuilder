// LandGrid.cs (subset 3.4 Export)
//
// WHAT: answers quickly "is this place land?", from a grid of small squares
// laid over a part of the map.
//
// WHY: looking for free places in the sea asks this question up to hundreds of
// thousands of times. Asking each time against a coast of 50,000 points would
// freeze the window; the grid follows the coasts once.
//
// HOW: row by row, the places where the coasts cross the middle of the row are
// sorted; between the first and the second is land, between the second and the
// third is not, and so on (the "scan line" method of any textbook on computer
// graphics). An island in a lake comes out right by itself.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Export;

/// <summary>Knows where land is, on a grid (see the file header).</summary>
internal sealed class LandGrid
{
    private readonly BoundingBox area;
    private readonly double cell;
    private readonly int columns;
    private readonly int rows;
    private readonly bool[] land;

    /// <summary>Follows the coasts once.</summary>
    /// <param name="coasts">The closed coastlines (LandOutline).</param>
    /// <param name="area">The part of the map asked about.</param>
    /// <param name="cell">The side of a square, in map units: the answers are right to within this distance.</param>
    public LandGrid(IReadOnlyList<List<Position>> coasts, BoundingBox area, double cell)
    {
        this.area = area;
        this.cell = cell;
        columns = (int)Math.Ceiling((area.MaxX - area.MinX) / cell) + 1;
        rows = (int)Math.Ceiling((area.MaxY - area.MinY) / cell) + 1;
        land = new bool[columns * rows];
        List<double>[] crossings = CrossingsOf(coasts);
        for (int row = 0; row < rows; row++)
        {
            crossings[row].Sort();
            for (int i = 0; i + 1 < crossings[row].Count; i += 2)
            {
                Fill(row, crossings[row][i], crossings[row][i + 1]);
            }
        }
    }

    /// <summary>True when a place is land.</summary>
    /// <param name="place">The place; outside the area the answer is no.</param>
    /// <returns>True for land.</returns>
    public bool IsLand(Position place)
    {
        int column = (int)Math.Floor((place.X - area.MinX) / cell);
        int row = (int)Math.Floor((place.Y - area.MinY) / cell);
        return column >= 0 && column < columns && row >= 0 && row < rows && land[(row * columns) + column];
    }

    // For each row, where the coasts cross the level of its middle.
    private List<double>[] CrossingsOf(IReadOnlyList<List<Position>> coasts)
    {
        List<double>[] crossings = new List<double>[rows];
        for (int row = 0; row < rows; row++)
        {
            crossings[row] = new List<double>();
        }

        foreach (List<Position> coast in coasts)
        {
            for (int i = 0; i < coast.Count; i++)
            {
                Position a = coast[i];
                Position b = coast[(i + 1) % coast.Count];
                double top = (Math.Min(a.Y, b.Y) - area.MinY) / cell;
                double bottom = (Math.Max(a.Y, b.Y) - area.MinY) / cell;

                // The rows whose middle (row + 0.5) lies between the two ends; the lower end is not counted,
                // or a corner exactly on a middle would be crossed twice.
                int first = (int)Math.Clamp(Math.Ceiling(top - 0.5), 0, rows);
                for (int row = first; row < rows && row + 0.5 < bottom; row++)
                {
                    double level = area.MinY + ((row + 0.5) * cell);
                    crossings[row].Add(a.X + ((level - a.Y) * (b.X - a.X) / (b.Y - a.Y)));
                }
            }
        }

        return crossings;
    }

    // Marks the squares of a row whose middle lies between two crossings.
    private void Fill(int row, double from, double to)
    {
        int first = (int)Math.Clamp(Math.Ceiling(((from - area.MinX) / cell) - 0.5), 0, columns);
        for (int column = first; column < columns && area.MinX + ((column + 0.5) * cell) < to; column++)
        {
            land[(row * columns) + column] = true;
        }
    }
}
