// LabelPlacerSlices.cs
//
// WHAT: another part of the LabelPlacer class ("partial class"): steps 2
// and 3 of LabelPlacer.cs. The region is cut into slices one cell wide
// across its long direction; each slice knows how thick the region is
// there and where its middle is; then the best run of slices is chosen
// (the one that allows the largest letters).
//
// WHY APART: LabelPlacer.cs keeps the whole method in order on one page;
// the slices are a self-contained piece, easier to read on their own.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Labels;

/// <summary>Slices of a region and the best run of them (see the file header).</summary>
public static partial class LabelPlacer
{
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
    private static (int First, int Last, double Size) BestRun(List<Slice> slices, double cellSize, double widthPerSize, double heightRatio)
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
                    double size = Math.Min(limit * SizePerThickness / heightRatio, runLength / widthPerSize);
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
