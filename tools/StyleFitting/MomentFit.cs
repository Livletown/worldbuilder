// MomentFit.cs
//
// WHAT: the distance between real borders and generated ones, measured by
// their moments (LineStatistics.cs): the number the fitting makes small.
//
// HOW (method of simulated moments): for each real window, the style draws
// its own border from the SAME guide, with a few fixed seeds; the average
// of each moment over all generated borders is compared with its average
// over the real ones. Each difference is divided by how much the real
// values vary from window to window (so a moment that is naturally very
// variable counts less), squared, and summed. Fixed seeds ("common random
// numbers") make the distance a smooth function of the settings, which the
// search (NelderMead.cs) needs.
//
// A moment that is not measurable on a real window (data too coarse) is
// left out for that window, on both sides.
//
// GUIDES OF SEVERAL COARSENESSES: each window is used three times, with
// guides of 12, 4 and 1 pieces (every 1st, 3rd or 12th of its 12 ruler
// positions, which all lie on the real line). People draw guides of every
// coarseness, and the fitted styles add more large shapes to a coarse guide
// (FittedStyle.CoarseOffset and CoarseInletScale); the moments of each coarseness are a separate
// group, so the fit must match all three.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Tools.StyleFitting;

/// <summary>Compares generated borders with real ones (see the file header).</summary>
public sealed class MomentFit
{
    /// <summary>The coarsenesses used: pieces per guide (each divides 12).</summary>
    public static readonly int[] GuidePieces = { 12, 4, 1 };

    private readonly List<RealWindow> windows;
    private readonly int seeds;
    private readonly double[][] real;

    /// <summary>Prepares the comparison: measures every real window once.</summary>
    /// <param name="windows">The real windows of one style.</param>
    /// <param name="seeds">How many generated borders per window (2 is enough to fit).</param>
    public MomentFit(List<RealWindow> windows, int seeds)
    {
        this.windows = new List<RealWindow>();
        foreach (int pieces in GuidePieces)
        {
            foreach (RealWindow window in windows)
            {
                this.windows.Add(window with { Guide = CoarserGuide(window.Guide, pieces) });
            }
        }

        this.seeds = seeds;
        real = new double[this.windows.Count][];
        for (int w = 0; w < this.windows.Count; w++)
        {
            real[w] = InGroup(w, LineStatistics.Measure(this.windows[w].Real, this.windows[w].Guide, this.windows[w].Spacing));
        }

        Targets = new double[MomentCount];
        Spreads = new double[MomentCount];
        for (int k = 0; k < MomentCount; k++)
        {
            List<double> values = new List<double>();
            foreach (double[] m in real)
            {
                if (!double.IsNaN(m[k]))
                {
                    values.Add(m[k]);
                }
            }

            Targets[k] = values.Count == 0 ? double.NaN : Mean(values);
            double spread = values.Count < 2 ? 1 : StandardDeviation(values);
            Spreads[k] = Math.Max(spread, (0.02 * Math.Abs(Targets[k])) + 0.001);
        }
    }

    /// <summary>The average of each moment over the real windows (NaN: never measurable).</summary>
    public double[] Targets { get; }

    /// <summary>The number of moments: LineStatistics.Count for each coarseness.</summary>
    public static int MomentCount
    {
        get { return LineStatistics.Count * GuidePieces.Length; }
    }

    /// <summary>The name of a moment, with its coarseness.</summary>
    /// <param name="index">0 to MomentCount - 1.</param>
    /// <returns>For example "length at 1/8 (4 pieces)".</returns>
    public static string NameOf(int index)
    {
        return LineStatistics.Names[index % LineStatistics.Count] + " (" + GuidePieces[index / LineStatistics.Count] + ")";
    }

    /// <summary>A coarser guide: every (12 / pieces)-th position of a 13-position guide.</summary>
    /// <param name="guide">A window's guide (13 positions on the real line).</param>
    /// <param name="pieces">12, 6, 4, 3, 2 or 1.</param>
    /// <returns>A new list of pieces + 1 positions.</returns>
    public static List<Position> CoarserGuide(List<Position> guide, int pieces)
    {
        if (pieces < 1 || (guide.Count - 1) % pieces != 0)
        {
            throw new ArgumentException("A guide of " + guide.Count + " positions cannot be cut into " + pieces + " equal pieces.");
        }

        int step = (guide.Count - 1) / pieces;
        List<Position> coarser = new List<Position>();
        for (int i = 0; i < guide.Count; i += step)
        {
            coarser.Add(guide[i]);
        }

        return coarser;
    }

    // Places one case's moments in its coarseness group; NaN elsewhere.
    private double[] InGroup(int caseIndex, double[] moments)
    {
        int group = caseIndex / (windows.Count / GuidePieces.Length);
        double[] all = new double[MomentCount];
        Array.Fill(all, double.NaN);
        Array.Copy(moments, 0, all, group * LineStatistics.Count, moments.Length);
        return all;
    }

    /// <summary>How much each moment varies between real windows (its standard deviation).</summary>
    public double[] Spreads { get; }

    /// <summary>The averages of each moment over borders generated by a style, from the real windows' guides.</summary>
    /// <param name="style">The style.</param>
    /// <returns>One average per moment (NaN where no real window measures it).</returns>
    public double[] Simulate(TerrainStyle style)
    {
        double[][] sums = new double[windows.Count][];
        int[][] counts = new int[windows.Count][];
        Parallel.For(0, windows.Count, w =>
        {
            sums[w] = new double[MomentCount];
            counts[w] = new int[MomentCount];
            for (int seed = 1; seed <= seeds; seed++)
            {
                List<Position> line = style.Generate(windows[w].Guide, 0.5, (w * 1000) + seed);
                double[] m = InGroup(w, LineStatistics.Measure(line, windows[w].Guide, windows[w].Spacing));
                for (int k = 0; k < m.Length; k++)
                {
                    if (!double.IsNaN(real[w][k]) && !double.IsNaN(m[k]))
                    {
                        sums[w][k] += m[k];
                        counts[w][k]++;
                    }
                }
            }
        });

        double[] means = new double[MomentCount];
        for (int k = 0; k < means.Length; k++)
        {
            double sum = 0;
            int count = 0;
            for (int w = 0; w < windows.Count; w++)
            {
                sum += sums[w][k];
                count += counts[w][k];
            }

            means[k] = count == 0 ? double.NaN : sum / count;
        }

        return means;
    }

    /// <summary>The distance between simulated averages and the real ones (see the file header).</summary>
    /// <param name="simulated">The output of Simulate.</param>
    /// <returns>The sum of squared, scaled differences.</returns>
    public double Distance(double[] simulated)
    {
        double sum = 0;
        for (int k = 0; k < simulated.Length; k++)
        {
            if (!double.IsNaN(Targets[k]) && !double.IsNaN(simulated[k]))
            {
                double z = (simulated[k] - Targets[k]) / Spreads[k];
                sum += z * z;
            }
        }

        return sum;
    }

    private static double Mean(List<double> values)
    {
        double sum = 0;
        foreach (double v in values)
        {
            sum += v;
        }

        return sum / values.Count;
    }

    private static double StandardDeviation(List<double> values)
    {
        double mean = Mean(values);
        double sum = 0;
        foreach (double v in values)
        {
            sum += (v - mean) * (v - mean);
        }

        return Math.Sqrt(sum / (values.Count - 1));
    }
}
