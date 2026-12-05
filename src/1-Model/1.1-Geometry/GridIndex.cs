// GridIndex.cs
//
// WHAT: a "spatial index": it remembers a box for each shape (by ID) and
// quickly answers "which shapes have a box touching this position or this
// box?", without testing every shape.
//
// WHY: design document, subset 1.1, "Spatial index: finds the shapes near a
// point". The renderer asks it which province is under the cursor many times
// per second, and which provinces lie in the visible part of the map.
//
// How: the plane is cut into equal square cells (a uniform grid, the
// simplest spatial index; see any computational-geometry text, for example
// Ericson, "Real-Time Collision Detection", 2005, chapter 7). Each shape is
// written into every cell its box touches. A question only looks at the
// cells it touches. A grid was chosen over a tree because provinces have
// similar sizes, so cells stay evenly filled, and the code stays short.
//
// The answer is a list of CANDIDATES: their boxes touch, but the shapes
// themselves may not. The caller does the exact test.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>A uniform grid of square cells holding shape IDs by their boxes (see the file header).</summary>
public sealed class GridIndex
{
    // For each cell (column, row) that holds anything: the IDs in it.
    private readonly Dictionary<(long Column, long Row), List<string>> cells = new Dictionary<(long Column, long Row), List<string>>();

    // Each shape's box, to find its cells again when it is removed.
    private readonly Dictionary<string, BoundingBox> boxes = new Dictionary<string, BoundingBox>();

    /// <summary>Creates an empty index.</summary>
    /// <param name="cellSize">The side of a cell, greater than 0. About the size of a typical shape works best.</param>
    /// <exception cref="ArgumentException">When the cell size is not greater than 0.</exception>
    public GridIndex(double cellSize)
    {
        if (!(cellSize > 0) || double.IsInfinity(cellSize))
        {
            throw new ArgumentException("The cell size must be greater than 0.", nameof(cellSize));
        }

        CellSize = cellSize;
    }

    /// <summary>The side of a cell.</summary>
    public double CellSize { get; }

    /// <summary>How many shapes are in the index.</summary>
    public int Count
    {
        get { return boxes.Count; }
    }

    /// <summary>Adds a shape, or replaces its box if the ID is already there.</summary>
    /// <param name="id">The shape's ID.</param>
    /// <param name="box">The shape's box.</param>
    public void Set(string id, BoundingBox box)
    {
        ArgumentNullException.ThrowIfNull(id);
        Remove(id);
        boxes.Add(id, box);
        foreach ((long, long) cell in CellsOf(box))
        {
            if (!cells.TryGetValue(cell, out List<string>? list))
            {
                list = new List<string>();
                cells.Add(cell, list);
            }

            list.Add(id);
        }
    }

    /// <summary>Removes a shape. Does nothing if the ID is not there.</summary>
    /// <param name="id">The shape's ID.</param>
    public void Remove(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!boxes.TryGetValue(id, out BoundingBox box))
        {
            return;
        }

        boxes.Remove(id);
        foreach ((long, long) cell in CellsOf(box))
        {
            List<string> list = cells[cell];
            list.Remove(id);
            if (list.Count == 0)
            {
                cells.Remove(cell);
            }
        }
    }

    /// <summary>The shapes whose box holds a position (candidates for an exact test).</summary>
    /// <param name="where">The position.</param>
    /// <returns>A new list of IDs, sorted, each once.</returns>
    public List<string> FindAt(Position where)
    {
        List<string> found = new List<string>();
        if (cells.TryGetValue(CellOf(where.X, where.Y), out List<string>? list))
        {
            foreach (string id in list)
            {
                if (boxes[id].Contains(where))
                {
                    found.Add(id);
                }
            }
        }

        found.Sort(string.CompareOrdinal);
        return found;
    }

    /// <summary>The shapes whose box touches a box (for example the visible part of the map).</summary>
    /// <param name="area">The box to look in.</param>
    /// <returns>A new list of IDs, sorted, each once.</returns>
    public List<string> FindTouching(BoundingBox area)
    {
        HashSet<string> found = new HashSet<string>();
        (long firstColumn, long firstRow) = CellOf(area.MinX, area.MinY);
        (long lastColumn, long lastRow) = CellOf(area.MaxX, area.MaxY);
        long cellsCovered = (lastColumn - firstColumn + 1) * (lastRow - firstRow + 1);
        if (cellsCovered > cells.Count)
        {
            // The area covers more cells than are filled (zoomed far out):
            // looking at every shape is quicker than visiting empty cells.
            foreach (KeyValuePair<string, BoundingBox> entry in boxes)
            {
                if (entry.Value.Touches(area))
                {
                    found.Add(entry.Key);
                }
            }
        }
        else
        {
            for (long column = firstColumn; column <= lastColumn; column++)
            {
                for (long row = firstRow; row <= lastRow; row++)
                {
                    AddTouching(area, (column, row), found);
                }
            }
        }

        List<string> result = new List<string>(found);
        result.Sort(string.CompareOrdinal);
        return result;
    }

    private void AddTouching(BoundingBox area, (long, long) cell, HashSet<string> found)
    {
        if (!cells.TryGetValue(cell, out List<string>? list))
        {
            return;
        }

        foreach (string id in list)
        {
            if (boxes[id].Touches(area))
            {
                found.Add(id);
            }
        }
    }

    private IEnumerable<(long, long)> CellsOf(BoundingBox box)
    {
        (long firstColumn, long firstRow) = CellOf(box.MinX, box.MinY);
        (long lastColumn, long lastRow) = CellOf(box.MaxX, box.MaxY);
        for (long column = firstColumn; column <= lastColumn; column++)
        {
            for (long row = firstRow; row <= lastRow; row++)
            {
                yield return (column, row);
            }
        }
    }

    // Math.Floor, not a cast: a cast rounds towards zero, which would put
    // -0.5 and +0.5 in the same cell.
    private (long Column, long Row) CellOf(double x, double y)
    {
        return ((long)Math.Floor(x / CellSize), (long)Math.Floor(y / CellSize));
    }
}
