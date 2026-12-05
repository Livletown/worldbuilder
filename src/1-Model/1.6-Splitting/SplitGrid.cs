// SplitGrid.cs
//
// WHAT: the grid of square cells laid over the province to split. A cell
// is "land" when its middle is inside the province (holes excluded), and a
// "river cell" when a river passes through it or right next to it.
// Cell number = row * Width + column; row 0 is at the top (smallest y).
//
// WHY A GRID: every splitting rule becomes simple counting on cells (spec,
// section 3.1): a new province is a set of land cells, and its borders are
// the cell edges between two provinces (BorderTracer.cs).
//
// SIZE: about 40,000 land cells whatever the province's size (spec 6.1
// says 20,000 to 50,000), and at least 80 per new province, so small new
// provinces still get a smooth outline. One empty row and column is kept
// all round, so a land cell's eight neighbours always exist.
//
// RIVERS: each cell a river passes through (or right next to: each river
// point marks a block of 2 x 2 cells) is a "river cell", and remembers the
// river segments near it. The growth asks StepCrossesRiver: does the
// straight step between two cell middles cross a river line? Testing the
// real line, not only the cells, means a province that starts ON a river
// still cannot spread to both banks for free, and a diagonal step cannot
// slip through between two river cells (a leak seen in the prototype).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Splitting;

/// <summary>The cells laid over a province (see the file header).</summary>
public sealed class SplitGrid
{
    /// <summary>The usual number of land cells.</summary>
    public const int UsualCells = 40000;

    /// <summary>The fewest land cells per new province.</summary>
    public const int CellsPerProvince = 80;

    private SplitGrid(Position origin, double cellSize, int width, int height)
    {
        Origin = origin;
        CellSize = cellSize;
        Width = width;
        Height = height;
        Land = new bool[width * height];
        River = new bool[width * height];
    }

    /// <summary>The top-left corner of cell 0, in map units.</summary>
    public Position Origin { get; }

    /// <summary>The side of one cell, in map units.</summary>
    public double CellSize { get; }

    /// <summary>The number of columns.</summary>
    public int Width { get; }

    /// <summary>The number of rows.</summary>
    public int Height { get; }

    /// <summary>For each cell: true when it is inside the province.</summary>
    public bool[] Land { get; }

    /// <summary>For each cell: true when a river passes through it or next to it (only land cells).</summary>
    public bool[] River { get; }

    // For each river cell: the river segments that pass through it or next to it.
    private readonly Dictionary<int, List<(Position A, Position B)>> riverSegments = new Dictionary<int, List<(Position A, Position B)>>();

    /// <summary>The land cells, in cell-number order.</summary>
    public List<int> LandCells { get; } = new List<int>();

    /// <summary>The area of one cell, in square map units.</summary>
    public double CellArea
    {
        get { return CellSize * CellSize; }
    }

    /// <summary>Lays a grid over a province.</summary>
    /// <param name="outlines">The province's outlines (outer edge, then holes); each last position connects back to the first.</param>
    /// <param name="rivers">River lines, in map units (those outside the province change nothing).</param>
    /// <param name="provinces">How many provinces will be made (for the fewest cells per province).</param>
    /// <returns>The grid.</returns>
    /// <exception cref="ArgumentException">When the province has no area.</exception>
    public static SplitGrid Build(IReadOnlyList<IReadOnlyList<Position>> outlines, IReadOnlyList<IReadOnlyList<Position>> rivers, int provinces)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        ArgumentNullException.ThrowIfNull(rivers);
        double area = AreaOf(outlines);
        if (!(area > 0))
        {
            throw new ArgumentException("This province has no area to split.", nameof(outlines));
        }

        int wanted = Math.Max(UsualCells, provinces * CellsPerProvince);
        double cellSize = Math.Sqrt(area / wanted);
        BoundingBox box = BoundingBox.Around(outlines[0]);
        Position origin = new Position(box.MinX - cellSize, box.MinY - cellSize);
        int width = (int)Math.Ceiling((box.MaxX - box.MinX) / cellSize) + 3;
        int height = (int)Math.Ceiling((box.MaxY - box.MinY) / cellSize) + 3;
        SplitGrid grid = new SplitGrid(origin, cellSize, width, height);
        grid.FillLand(outlines);
        for (int cell = 0; cell < grid.Land.Length; cell++)
        {
            if (grid.Land[cell])
            {
                grid.LandCells.Add(cell);
            }
        }

        foreach (IReadOnlyList<Position> river in rivers)
        {
            grid.MarkRiver(river);
        }

        return grid;
    }

    /// <summary>The middle of a cell, in map units.</summary>
    /// <param name="cell">A cell number.</param>
    /// <returns>The position.</returns>
    public Position CentreOf(int cell)
    {
        int column = cell % Width;
        int row = cell / Width;
        return new Position(Origin.X + ((column + 0.5) * CellSize), Origin.Y + ((row + 0.5) * CellSize));
    }

    /// <summary>A grid corner (where cell edges meet), in map units.</summary>
    /// <param name="column">From 0 to Width.</param>
    /// <param name="row">From 0 to Height.</param>
    /// <returns>The position.</returns>
    public Position CornerAt(int column, int row)
    {
        return new Position(Origin.X + (column * CellSize), Origin.Y + (row * CellSize));
    }

    /// <summary>The cell holding a position.</summary>
    /// <param name="where">A position in map units.</param>
    /// <returns>The cell number, or -1 when the position is outside the grid.</returns>
    public int CellAt(Position where)
    {
        double column = Math.Floor((where.X - Origin.X) / CellSize);
        double row = Math.Floor((where.Y - Origin.Y) / CellSize);
        if (!(column >= 0 && column < Width && row >= 0 && row < Height))
        {
            return -1;
        }

        return ((int)row * Width) + (int)column;
    }

    /// <summary>True when the straight step between the middles of two neighbouring cells crosses a river line.</summary>
    /// <param name="from">A cell.</param>
    /// <param name="to">A neighbouring cell (side or corner).</param>
    /// <returns>True when a river lies across the step.</returns>
    public bool StepCrossesRiver(int from, int to)
    {
        if (!River[from] && !River[to])
        {
            return false;
        }

        Position a = CentreOf(from);
        Position b = CentreOf(to);
        foreach (int cell in new[] { from, to })
        {
            if (!riverSegments.TryGetValue(cell, out List<(Position A, Position B)>? list))
            {
                continue;
            }

            foreach ((Position start, Position end) in list)
            {
                if (SegmentMath.TryCrossing(a, b, start, end, out SegmentCrossing _))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The area of a province: its outer edge minus its holes.</summary>
    /// <param name="outlines">Outer edge first, then holes.</param>
    /// <returns>The area, in square map units.</returns>
    public static double AreaOf(IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        double area = 0;
        for (int i = 0; i < outlines.Count; i++)
        {
            double ring = Math.Abs(PolygonMath.TwiceSignedArea(outlines[i])) / 2;
            area += i == 0 ? ring : -ring;
        }

        return area;
    }

    // Marks the land cells row by row ("scanline" filling): along the line
    // through the middles of one row, find where the outlines cross it;
    // between the 1st and 2nd crossing is inside, between the 2nd and 3rd
    // outside, and so on ("even-odd" rule, which also leaves holes out).
    // This visits each outline segment once per row instead of once per cell.
    private void FillLand(IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        List<double> crossings = new List<double>();
        for (int row = 0; row < Height; row++)
        {
            double y = Origin.Y + ((row + 0.5) * CellSize);
            crossings.Clear();
            foreach (IReadOnlyList<Position> ring in outlines)
            {
                // The last position connects back to the first (outlines may or may not repeat it).
                for (int i = 0; i < ring.Count; i++)
                {
                    Position a = ring[i];
                    Position b = ring[(i + 1) % ring.Count];
                    // Half-open test (a.Y <= y < b.Y or the other way), so a
                    // corner exactly on the line is counted once.
                    if ((a.Y <= y) != (b.Y <= y))
                    {
                        crossings.Add(a.X + ((y - a.Y) / (b.Y - a.Y) * (b.X - a.X)));
                    }
                }
            }

            crossings.Sort();
            for (int k = 0; k + 1 < crossings.Count; k += 2)
            {
                FillRowBetween(row, crossings[k], crossings[k + 1]);
            }
        }
    }

    // Marks the cells of one row whose middle lies between two crossings.
    private void FillRowBetween(int row, double fromX, double toX)
    {
        int first = (int)Math.Ceiling(((fromX - Origin.X) / CellSize) - 0.5);
        int last = (int)Math.Floor(((toX - Origin.X) / CellSize) - 0.5);
        first = Math.Max(first, 1);
        last = Math.Min(last, Width - 2);
        for (int column = first; column <= last; column++)
        {
            int cell = (row * Width) + column;
            if (!Land[cell] && row >= 1 && row <= Height - 2)
            {
                Land[cell] = true;
            }
        }
    }

    // Marks the river cells along one river: points every half cell, each
    // marking a 2 x 2 block of land cells. Segments that miss the grid are skipped.
    private void MarkRiver(IReadOnlyList<Position> river)
    {
        for (int i = 0; i + 1 < river.Count; i++)
        {
            Position a = river[i];
            Position b = river[i + 1];
            if (!BoundingBox.OfSegment(a, b).Touches(GridBox()))
            {
                continue;
            }

            int steps = (int)Math.Ceiling(SegmentMath.Distance(a, b) / (CellSize / 2)) + 1;

            for (int k = 0; k <= steps; k++)
            {
                MarkRiverBlock(SegmentMath.PointAt(a, b, (double)k / steps), a, b);
            }
        }
    }

    private BoundingBox GridBox()
    {
        return new BoundingBox(Origin.X, Origin.Y, Origin.X + (Width * CellSize), Origin.Y + (Height * CellSize));
    }

    private void MarkRiverBlock(Position where, Position segmentStart, Position segmentEnd)
    {
        int start = CellAt(where);
        if (start < 0)
        {
            return;
        }

        int column = start % Width;
        int row = start / Width;
        for (int dy = 0; dy <= 1; dy++)
        {
            for (int dx = 0; dx <= 1; dx++)
            {
                int c = column + dx;
                int r = row + dy;
                int cell = (r * Width) + c;
                if (c < Width && r < Height && Land[cell])
                {
                    River[cell] = true;
                    if (!riverSegments.TryGetValue(cell, out List<(Position A, Position B)>? list))
                    {
                        list = new List<(Position A, Position B)>();
                        riverSegments[cell] = list;
                    }

                    if (list.Count == 0 || list[list.Count - 1] != (segmentStart, segmentEnd))
                    {
                        list.Add((segmentStart, segmentEnd));
                    }
                }
            }
        }
    }
}
