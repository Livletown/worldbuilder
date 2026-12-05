// CutSplitter.cs
//
// WHAT: "Straight cuts", the second method (kept by the project owner,
// spec 3.6): the land is halved again and again, each time across its
// longest direction, until there are as many pieces as wanted. Pinned
// centres are ignored.
//
// HOW, for one piece of land that must become k provinces:
//   1. its longest direction: the main axis of its cells (the eigenvector
//      of their covariance matrix with the largest eigenvalue, as in
//      "principal component analysis"), turned by a small random angle;
//      the stretch setting leans it towards the stretch direction;
//   2. sort the cells by how far they lie along that direction (plus some
//      of the noise field, so the cut is wavy: "irregular borders");
//   3. the first k1 = k / 2 provinces get the first share of cells, about
//      k1 / k of them, varied by "size variation" (between 15 % and 85 %);
//   4. RIVERS (spec 3.6, "rivers act as borders here too"): if the river
//      cells divide the piece into separate parts and one part's share is
//      close to the wished share (RiverDivision.cs says how close), the cut follows the river
//      instead, and the numbers of provinces follow the share;
//   5. repeat on both halves (a "k-d tree" style division).
//
// CURVED CUTS (after 0.15.0, the owner's "straight cuts but less
// straight"): the same, except that in step 2 each cut is BENT: a cell's
// place along the direction gets an extra amount that depends on where
// the cell lies ACROSS it (t, from -1 at one edge of the piece to +1 at
// the other): A * (a * t * t + (1 - a) * t * t * t). With a = 1 the cut is
// an arc, with a = 0 an S; A and a are random for each cut. A smooth bend
// (unlike stronger noise) never cuts provinces into stray bits. The random
// turn is wider (about 29 degrees each way) and the cut a little wavier.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Divides the grid by straight cuts (see the file header).</summary>
public static class CutSplitter
{
    /// <summary>Divides the land.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="settings">The settings (irregular borders, size variation, stretch).</param>
    /// <param name="count">How many provinces.</param>
    /// <param name="noise">The noise field, one value per cell.</param>
    /// <param name="provinceWidth">A typical new province's width, in cells (for the waviness).</param>
    /// <param name="random">The random numbers to use.</param>
    /// <returns>For each cell: its province number (from 0), or -1 outside the land.</returns>
    public static int[] Split(SplitGrid grid, SplitSettings settings, int count, double[] noise, double provinceWidth, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(noise);
        ArgumentNullException.ThrowIfNull(random);
        int[] labels = new int[grid.Width * grid.Height];
        Array.Fill(labels, -1);
        CutJob job = new CutJob(grid, settings, noise, provinceWidth, random, labels);
        job.Cut(new List<int>(grid.LandCells), count);
        return labels;
    }

    // The state shared by every cut of one split.
    private sealed class CutJob
    {
        private readonly SplitGrid grid;
        private readonly SplitSettings settings;
        private readonly double[] noise;
        private readonly double waviness;
        private readonly SeededRandom random;
        private readonly int[] labels;
        private readonly double stretchX;
        private readonly double stretchY;
        private readonly bool curved;
        private readonly double provinceWidth;
        private int next;

        public CutJob(SplitGrid grid, SplitSettings settings, double[] noise, double provinceWidth, SeededRandom random, int[] labels)
        {
            this.grid = grid;
            this.settings = settings;
            this.noise = noise;
            this.random = random;
            this.labels = labels;
            // Waviness: cut lines move up to about a third of a province's width
            // each way. (The prototype's 1.5 widths, with fine noise, cut
            // provinces into stray bits; with only the large waves of the
            // noise, more than about 0.8 widths would too.)
            curved = settings.Method == SplitMethod.CurvedCuts;
            this.provinceWidth = provinceWidth;
            waviness = settings.Irregular * (curved ? 0.8 : 0.6) * provinceWidth;
            double angle = settings.StretchDirection * PlainMath.Pi / 180;
            // Cuts run ACROSS the direction they sort by; to make provinces
            // long in the stretch direction, sort along the perpendicular.
            stretchX = -PlainMath.Sine(angle);
            stretchY = PlainMath.Cosine(angle);
        }

        // Makes k provinces out of these cells.
        public void Cut(List<int> cells, int k)
        {
            if (k <= 1 || cells.Count < 4)
            {
                int label = next++;
                foreach (int cell in cells)
                {
                    labels[cell] = label;
                }

                return;
            }

            int firstCount = k / 2;
            double share = (double)firstCount / k * SplitMath.Exp(0.4 * settings.SizeVariation * SplitMath.Gauss(random));
            share = PlainMath.Clamp(share, 0.15, 0.85);
            List<int>? byRiver = RiverDivision.FirstPart(grid, cells, share);
            if (byRiver != null)
            {
                double riverShare = (double)byRiver.Count / cells.Count;
                firstCount = Math.Clamp((int)Math.Round(riverShare * k), 1, k - 1);
                HashSet<int> firstSet = new HashSet<int>(byRiver);
                List<int> rest = cells.FindAll(cell => !firstSet.Contains(cell));
                Cut(byRiver, firstCount);
                Cut(rest, k - firstCount);
                return;
            }

            List<int> sorted = SortAlongLongest(cells);
            int split = Math.Clamp((int)Math.Round(share * sorted.Count), 1, sorted.Count - 1);
            Cut(sorted.GetRange(0, split), firstCount);
            Cut(sorted.GetRange(split, sorted.Count - split), k - firstCount);
        }

        // The cells sorted along the (turned, leaned) longest direction, with some noise.
        private List<int> SortAlongLongest(List<int> cells)
        {
            (double axisX, double axisY) = LongestDirection(cells);

            // A small random turn: up to about 17 degrees each way (0.3
            // radians); curved cuts about 29 degrees (0.5 radians).
            double turn = (random.NextDouble() - 0.5) * (curved ? 1.0 : 0.6);
            double cos = PlainMath.Cosine(turn);
            double sin = PlainMath.Sine(turn);
            double x = (axisX * cos) - (axisY * sin);
            double y = (axisX * sin) + (axisY * cos);

            // Lean towards the stretch direction (both pointing the same way first).
            double sign = ((x * stretchX) + (y * stretchY)) < 0 ? -1 : 1;
            x = (x * (1 - settings.Stretch)) + (stretchX * sign * settings.Stretch);
            y = (y * (1 - settings.Stretch)) + (stretchY * sign * settings.Stretch);

            // Straight cuts: no bend at all (amount 0).
            Bend bend = curved ? MakeBend(cells, x, y) : new Bend(0, 0, 0, 1);
            List<(double Key, int Cell)> keyed = new List<(double Key, int Cell)>();
            foreach (int cell in cells)
            {
                double along = ((cell % grid.Width) * x) + ((cell / grid.Width) * y);
                keyed.Add((along + (waviness * (noise[cell] - 0.5)) + BendOf(bend, cell, x, y), cell));
            }

            // Ties are broken by cell number, so the order never depends on the sorting method.
            keyed.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Cell.CompareTo(b.Cell));
            List<int> result = new List<int>(keyed.Count);
            foreach ((double _, int cell) in keyed)
            {
                result.Add(cell);
            }

            return result;
        }

        // The numbers of one curved cut (see the file header): its size
        // "Amount" (A), its mix "Arc" (a) of arc and S, and the middle and
        // half-width of the piece measured across the cut direction.
        private readonly record struct Bend(double Amount, double Arc, double Middle, double HalfWidth);

        // Curved cuts (see the file header): draws the numbers of one bend,
        // given the direction (x, y) the cells are sorted along.
        private Bend MakeBend(List<int> cells, double x, double y)
        {
            // Across the direction: the perpendicular (-y, x). The piece's
            // extent across and along it, to scale t and the bend.
            double lowAcross = double.MaxValue;
            double highAcross = double.MinValue;
            double lowAlong = double.MaxValue;
            double highAlong = double.MinValue;
            foreach (int cell in cells)
            {
                double across = (-(cell % grid.Width) * y) + ((cell / grid.Width) * x);
                double along = ((cell % grid.Width) * x) + ((cell / grid.Width) * y);
                lowAcross = Math.Min(lowAcross, across);
                highAcross = Math.Max(highAcross, across);
                lowAlong = Math.Min(lowAlong, along);
                highAlong = Math.Max(highAlong, along);
            }

            double middle = (lowAcross + highAcross) / 2;
            double halfWidth = Math.Max((highAcross - lowAcross) / 2, 1);
            // The bend: at most 60 % of the piece's half-length (so the cut
            // stays well inside the piece) and at most one province width;
            // at least 40 % of that, so every cut visibly bends. The sizes
            // stay as wished whatever the bend: the cells are still shared
            // out by count along the sorted order.
            double most = Math.Min(0.6 * (highAlong - lowAlong) / 2, provinceWidth);
            double sign = random.NextDouble() < 0.5 ? -1 : 1;
            double amount = sign * (0.4 + (0.6 * random.NextDouble())) * most * settings.Irregular;
            double arc = random.NextDouble();
            return new Bend(amount, arc, middle, halfWidth);
        }

        // The extra amount added to one cell's place along the cut direction
        // (x, y): A * (a * t^2 + (1 - a) * t^3), t = where the cell lies
        // across the piece, from -1 (one side) to 1 (the other).
        private double BendOf(Bend bend, int cell, double x, double y)
        {
            double across = (-(cell % grid.Width) * y) + ((cell / grid.Width) * x);
            double t = (across - bend.Middle) / bend.HalfWidth;
            return bend.Amount * ((bend.Arc * t * t) + ((1 - bend.Arc) * t * t * t));
        }

        // The main axis of the cells (a unit vector), from their covariance matrix
        // [[xx, xy], [xy, yy]]: largest eigenvalue L = (xx + yy) / 2 + sqrt(((xx - yy) / 2)^2 + xy^2).
        private (double X, double Y) LongestDirection(List<int> cells)
        {
            double meanX = 0;
            double meanY = 0;
            foreach (int cell in cells)
            {
                meanX += cell % grid.Width;
                meanY += cell / grid.Width;
            }

            meanX /= cells.Count;
            meanY /= cells.Count;
            double xx = 0;
            double xy = 0;
            double yy = 0;
            foreach (int cell in cells)
            {
                double dx = (cell % grid.Width) - meanX;
                double dy = (cell / grid.Width) - meanY;
                xx += dx * dx;
                xy += dx * dy;
                yy += dy * dy;
            }

            double half = (xx - yy) / 2;
            double largest = ((xx + yy) / 2) + Math.Sqrt((half * half) + (xy * xy));
            // The eigenvector is (xy, L - xx), or (L - yy, xy): use the longer one, for accuracy.
            double ax = xy;
            double ay = largest - xx;
            double bx = largest - yy;
            double by = xy;
            double lengthA = Math.Sqrt((ax * ax) + (ay * ay));
            double lengthB = Math.Sqrt((bx * bx) + (by * by));
            if (lengthA < 1e-12 && lengthB < 1e-12)
            {
                return (1, 0); // a round piece: any direction will do
            }

            return lengthA >= lengthB ? (ax / lengthA, ay / lengthA) : (bx / lengthB, by / lengthB);
        }
    }
}
