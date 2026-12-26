// DetailLayer.cs
//
// WHAT: adds the small detail of a fitted style ALONG its big shapes: the
// line with its big shapes is resampled at equal steps, and each position
// is pushed sideways from that line (not from the guide) by fractal noise.
//
// WHY: the project owner (5 December 2026) asked to keep big shapes and small noise
// apart, with the small noise "in" the big one. Added along the guide, as
// before, the detail of a steep headland side was pushed along the side
// and nearly vanished; added along the big line, every side gets its own
// wiggles. The detail's size and wave length stay parts of the GUIDE's
// length, so a refit keeps their meaning.
//
// The result has exactly one position per sample of the returned frame,
// which InletCutter needs; each position keeps the guide anchor of the
// big-shape line where it lies (for CrossingRepair).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Lays small detail along a line of big shapes (see the file header).</summary>
public static class DetailLayer
{
    /// <summary>The largest number of samples, as a multiple of the style's SampleCount.</summary>
    public const int MaxSampleFactor = 4;

    /// <summary>Adds the detail.</summary>
    /// <param name="big">The line with its big shapes (not changed).</param>
    /// <param name="guide">The guide's frame (gives the length unit).</param>
    /// <param name="settings">DetailAmount, DetailFrequency, DetailPersistence and SampleCount.</param>
    /// <param name="strength">Roughness times 2.</param>
    /// <param name="seed">The recipe's seed.</param>
    /// <param name="lineFrame">The frame of the big line the result is sampled along.</param>
    /// <returns>A new line, one position per sample of lineFrame.</returns>
    public static ShapedLine Add(ShapedLine big, GuideFrame guide, FittedSettings settings, double strength, int seed, out GuideFrame lineFrame)
    {
        ArgumentNullException.ThrowIfNull(big);
        ArgumentNullException.ThrowIfNull(guide);
        ArgumentNullException.ThrowIfNull(settings);
        double[] along = CumulativeLengths(big.Points);
        double bigLength = along[along.Length - 1];

        // As many samples per unit of length as the guide had, within limits.
        int samples = (int)Math.Round(settings.SampleCount * bigLength / guide.Length);
        samples = Math.Max(settings.SampleCount, Math.Min(samples, MaxSampleFactor * settings.SampleCount));
        lineFrame = new GuideFrame(big.Points, samples);

        int layers = FittedStyle.LayersFor(settings.DetailFrequency, settings.SampleCount);

        // Less detail on coarse guides when the style asks for it (CoarseDetailCut).
        double pieces = Math.Min(guide.Bends, FittedStyle.FittedGuideBends);
        double keep = 1 - (PlainMath.Clamp(settings.CoarseDetailCut, 0, 1) * (1 - (pieces / FittedStyle.FittedGuideBends)));
        ulong key = StyleTools.Key(seed, 61);
        ShapedLine line = new ShapedLine();
        int segment = 0;
        for (int k = 0; k <= lineFrame.StepCount; k++)
        {
            double s = k * lineFrame.StepLength;
            double t = 0;
            if (settings.DetailAmount > 0)
            {
                double u = s / guide.Length;
                t = settings.DetailAmount * keep * strength * guide.Length
                    * SmoothNoise.FractalLine(key, u * settings.DetailFrequency, layers, settings.DetailPersistence)
                    * lineFrame.Envelope(s);
            }

            while (segment < along.Length - 2 && along[segment + 1] < s)
            {
                segment++;
            }

            line.Add(lineFrame.Map(s, t), AnchorAt(big, along, segment, s));
        }

        return line;
    }

    // Distance along the line at each of its positions (0 first).
    private static double[] CumulativeLengths(List<Position> points)
    {
        double[] along = new double[points.Count];
        for (int i = 1; i < points.Count; i++)
        {
            along[i] = along[i - 1] + SegmentMath.Distance(points[i - 1], points[i]);
        }

        return along;
    }

    // The guide anchor at distance s along the big line, between the anchors
    // of the two positions around it.
    private static double AnchorAt(ShapedLine big, double[] along, int segment, double s)
    {
        double span = along[segment + 1] - along[segment];
        double part = span > 0 ? PlainMath.Clamp((s - along[segment]) / span, 0, 1) : 0;
        return big.Anchors[segment] + (part * (big.Anchors[segment + 1] - big.Anchors[segment]));
    }
}
