// LabelPlacer.cs
//
// WHAT: finds where one name goes inside one region: a smooth path through
// the region (the line the letters sit on, through their middles) and the
// letters' size, as large as the region allows. Example: a long, banana-
// shaped region gets its name along a gentle curve from one end to the other.
//
// WHY: this is what makes Paradox-style maps readable at a glance: big
// regions have big names that show their shape (the project owner's
// Crusader Kings example, 6 December 2026).
//
// HOW (the grid and its distances come from RegionGrid):
//   1. The region's long direction: the main axis of its inside cells
//      (principal component analysis), each cell weighted by its distance to
//      the edge squared, so the thick heart of the region counts most and thin
//      peninsulas little. Computed with square roots only (no angles).
//   2. Slices across that direction, one cell wide. For each slice: how thick
//      the region is there (the largest distance in it) and where its middle is.
//   3. The best stretch: for several thickness limits, the longest run of
//      slices at least that thick. A name in that run may be as tall as the
//      limit allows and as long as the run; the run giving the largest
//      letters wins.
//   4. A parabola v = c0 + c1 u + c2 u^2 through the middles of the run
//      (weighted least squares, LabelMath.cs), bent at most a little, so the
//      letters follow the shape without becoming hard to read.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Labels;

/// <summary>
/// Where one name goes: the path its letters follow (left to right, through
/// the letters' middles) and the letters' size (the font size, in map units).
/// </summary>
/// <param name="Path">The path, at least 2 positions, in reading order.</param>
/// <param name="Size">The font size in map units.</param>
public sealed record LabelPlacement(IReadOnlyList<Position> Path, double Size);

/// <summary>Places one name inside one region (see the file header).</summary>
public static class LabelPlacer
{
    /// <summary>Font size per unit of thickness (distance from the middle to the edge). Capitals fill about 0.7 of the font size, so they use about half the room.</summary>
    public const double SizePerThickness = 1.5;

    /// <summary>The most a curved name may bend: the arc's height as a share of its length.</summary>
    public const double MaxBend = 0.12;

    // How many positions the returned path has.
    private const int PathPoints = 33;

    // Below this ratio of the two axes the region is round: the name is written level.
    private const double RoundRatio = 1.35;

    /// <summary>Places a name inside a region.</summary>
    /// <param name="grid">The region's grid (RegionGrid).</param>
    /// <param name="widthPerSize">The written name's width divided by its font size (for example 6.2 for "CATHOLIC" in a wide font), above 0.</param>
    /// <param name="shape">Curved, straight or level.</param>
    /// <returns>The placement, or null when the region has no inside cell (too thin for its grid).</returns>
    public static LabelPlacement? Place(RegionGrid grid, double widthPerSize, LabelShape shape)
    {
        ArgumentNullException.ThrowIfNull(grid);
        List<Cell> cells = InsideCells(grid);
        if (cells.Count == 0 || !(widthPerSize > 0))
        {
            return null;
        }

        // 1. The middle and the long direction (U); V is square to it.
        Axes axes = MainAxes(cells, shape);

        // 2. Slices along U.
        List<Slice> slices = Slices(cells, axes, grid.CellSize);

        // 3. The best run of slices and the size it allows.
        (int first, int last, double size) = BestRun(slices, grid.CellSize, widthPerSize);
        if (size <= 0)
        {
            return null;
        }

        // 4. The curve through the run, then the path the length of the name.
        double[] curve = FitCurve(slices, first, last, shape);
        double length = size * widthPerSize;
        double centreU = (slices[first].U + slices[last].U) / 2;
        LimitBend(curve, length);
        return new LabelPlacement(PathAlong(axes, curve, centreU, length), size);
    }

    // The inside cells, each with its position and distance to the edge.
    private static List<Cell> InsideCells(RegionGrid grid)
    {
        List<Cell> cells = new List<Cell>();
        for (int row = 0; row < grid.Rows; row++)
        {
            for (int column = 0; column < grid.Columns; column++)
            {
                if (grid.IsInside(column, row))
                {
                    cells.Add(new Cell(grid.CentreOf(column, row), Math.Max(grid.DistanceAt(column, row), grid.CellSize * 0.25)));
                }
            }
        }

        return cells;
    }

    // Step 1 of the file header.
    private static Axes MainAxes(List<Cell> cells, LabelShape shape)
    {
        double total = 0;
        double meanX = 0;
        double meanY = 0;
        foreach (Cell cell in cells)
        {
            double weight = cell.Distance * cell.Distance;
            total += weight;
            meanX += weight * cell.At.X;
            meanY += weight * cell.At.Y;
        }

        meanX /= total;
        meanY /= total;
        double sxx = 0;
        double syy = 0;
        double sxy = 0;
        foreach (Cell cell in cells)
        {
            double weight = cell.Distance * cell.Distance;
            double dx = cell.At.X - meanX;
            double dy = cell.At.Y - meanY;
            sxx += weight * dx * dx;
            syy += weight * dy * dy;
            sxy += weight * dx * dy;
        }

        Position middle = new Position(meanX, meanY);
        if (shape == LabelShape.Level)
        {
            return new Axes(middle, 1, 0);
        }

        (double ux, double uy, double ratio) = LabelMath.LongDirection(sxx, sxy, syy);
        if (ratio < RoundRatio)
        {
            return new Axes(middle, 1, 0);
        }

        return new Axes(middle, ux, uy);
    }

    // Step 2 of the file header: one slice per cell width along U.
    private static List<Slice> Slices(List<Cell> cells, Axes axes, double cellSize)
    {
        double lowest = double.MaxValue;
        foreach (Cell cell in cells)
        {
            lowest = Math.Min(lowest, axes.UOf(cell.At));
        }

        Dictionary<int, Slice> byNumber = new Dictionary<int, Slice>();
        int highestNumber = 0;
        foreach (Cell cell in cells)
        {
            // Rounded, not cut: when U runs along the grid, cells sit exactly a
            // cell apart, and cutting could put two in one slice and none in the next.
            int number = (int)Math.Floor(((axes.UOf(cell.At) - lowest) / cellSize) + 0.5);
            highestNumber = Math.Max(highestNumber, number);
            if (!byNumber.TryGetValue(number, out Slice? slice))
            {
                slice = new Slice(lowest + (number * cellSize));
                byNumber.Add(number, slice);
            }

            slice.Add(axes.VOf(cell.At), cell.Distance);
        }

        // In order along U; a missing number (a gap in the region) becomes an empty slice.
        List<Slice> slices = new List<Slice>();
        for (int number = 0; number <= highestNumber; number++)
        {
            slices.Add(byNumber.TryGetValue(number, out Slice? slice) ? slice : new Slice(lowest + (number * cellSize)));
        }

        return slices;
    }

    // Step 3 of the file header. Returns the run's first and last slice and the font size.
    private static (int First, int Last, double Size) BestRun(List<Slice> slices, double cellSize, double widthPerSize)
    {
        double thickest = 0;
        foreach (Slice slice in slices)
        {
            thickest = Math.Max(thickest, slice.Thickness);
        }

        (int First, int Last, double Size) best = (0, 0, 0);
        for (int step = 10; step >= 1; step--)
        {
            double limit = thickest * step / 10.0;
            int start = -1;
            for (int i = 0; i <= slices.Count; i++)
            {
                bool thickEnough = i < slices.Count && slices[i].Thickness >= limit;
                if (thickEnough && start < 0)
                {
                    start = i;
                }
                else if (!thickEnough && start >= 0)
                {
                    double runLength = (i - start) * cellSize;
                    double size = Math.Min(limit * SizePerThickness, runLength / widthPerSize);
                    if (size > best.Size)
                    {
                        best = (start, i - 1, size);
                    }

                    start = -1;
                }
            }
        }

        return best;
    }

    // Step 4 of the file header: c0, c1, c2 of the parabola through the run's middles.
    private static double[] FitCurve(List<Slice> slices, int first, int last, LabelShape shape)
    {
        List<double> us = new List<double>();
        List<double> vs = new List<double>();
        List<double> weights = new List<double>();
        for (int i = first; i <= last; i++)
        {
            if (slices[i].Thickness > 0)
            {
                us.Add(slices[i].U);
                vs.Add(slices[i].Middle);
                weights.Add(slices[i].Thickness);
            }
        }

        int degree = shape == LabelShape.Curved ? 2 : 1;
        if (shape == LabelShape.Level)
        {
            degree = 0;
        }

        return LabelMath.FitPolynomial(us, vs, weights, degree);
    }

    // Keeps the curve's bow over the name's length under MaxBend (see the file header).
    private static void LimitBend(double[] curve, double length)
    {
        double half = length / 2;
        double bow = Math.Abs(curve[2]) * half * half;
        double allowed = MaxBend * length;
        if (bow > allowed && half > 0)
        {
            curve[2] = Math.Sign(curve[2]) * allowed / (half * half);
        }
    }

    // The path: positions along the curve, the name's length long, centred on
    // the run, turned so that it reads from left to right (or upwards).
    private static List<Position> PathAlong(Axes axes, double[] curve, double centreU, double length)
    {
        List<Position> path = new List<Position>();
        for (int i = 0; i < PathPoints; i++)
        {
            double u = centreU - (length / 2) + (length * i / (PathPoints - 1));
            double v = curve[0] + (curve[1] * u) + (curve[2] * u * u);
            path.Add(axes.PositionOf(u, v));
        }

        Position start = path[0];
        Position end = path[^1];
        bool backwards = end.X < start.X - 1e-9 * length || (Math.Abs(end.X - start.X) <= 1e-9 * length && end.Y > start.Y);
        if (backwards)
        {
            path.Reverse();
        }

        return path;
    }

    // One inside cell: its centre and its distance to the edge.
    private readonly record struct Cell(Position At, double Distance);

    // The middle of the region and its long direction (Ux, Uy), a unit vector.
    private readonly record struct Axes(Position Middle, double Ux, double Uy)
    {
        public double UOf(Position p)
        {
            return ((p.X - Middle.X) * Ux) + ((p.Y - Middle.Y) * Uy);
        }

        public double VOf(Position p)
        {
            return (-(p.X - Middle.X) * Uy) + ((p.Y - Middle.Y) * Ux);
        }

        public Position PositionOf(double u, double v)
        {
            return new Position(Middle.X + (u * Ux) - (v * Uy), Middle.Y + (u * Uy) + (v * Ux));
        }
    }

    // One slice across the region: its place along U, its thickness, and its
    // middle across (the average V of its cells, weighted by distance to the fourth).
    private sealed class Slice
    {
        private double weightedV;
        private double totalWeight;

        public Slice(double u)
        {
            U = u;
        }

        public double U { get; }

        public double Thickness { get; private set; }

        public double Middle
        {
            get { return totalWeight > 0 ? weightedV / totalWeight : 0; }
        }

        public void Add(double v, double distance)
        {
            // Distance to the fourth power: where a slice crosses two arms of
            // the region, the thicker arm decides the middle, not the gap between.
            double weight = distance * distance * distance * distance;
            weightedV += weight * v;
            totalWeight += weight;
            Thickness = Math.Max(Thickness, distance);
        }
    }
}
