// FittedStyleTools.cs
//
// WHAT: the second half of FittedStyle (a "partial" class: one class written
// in two files): the calculations its shaping steps use, public so tests can
// check them one by one: rounding the guide's corners, the big shapes added
// to coarse guides, squaring, and how many noise layers to use.
//
// WHY A SECOND FILE: FittedStyle.cs would be over 300 lines (CLAUDE.md rule 5).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <content>Shaping calculations of the fitted styles (see the file header).</content>
public sealed partial class FittedStyle
{
    /// <summary>
    /// The guide with its corners rounded (GuideRounding): each sample is
    /// replaced by the average of the samples within half the rounding
    /// distance on each side (fewer near the ends, which stay in place).
    /// </summary>
    /// <param name="frame">The guide's frame.</param>
    /// <param name="settings">GuideRounding is used.</param>
    /// <returns>The same frame when there is nothing to round, else a new one with the same sample count.</returns>
    public static GuideFrame RoundedFrame(GuideFrame frame, FittedSettings settings)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(settings);
        double pieceLength = frame.Length / frame.Bends;
        int half = (int)Math.Round(settings.GuideRounding * pieceLength / 2 / frame.StepLength);
        if (settings.GuideRounding <= 0 || frame.Bends < 2 || half < 1)
        {
            return frame;
        }

        List<Position> rounded = new List<Position>(frame.StepCount + 1);
        for (int k = 0; k <= frame.StepCount; k++)
        {
            int reach = Math.Min(half, Math.Min(k, frame.StepCount - k));
            double x = 0;
            double y = 0;
            for (int j = k - reach; j <= k + reach; j++)
            {
                Position p = frame.Map(j * frame.StepLength, 0);
                x += p.X;
                y += p.Y;
            }

            rounded.Add(new Position(x / ((2 * reach) + 1), y / ((2 * reach) + 1)));
        }

        // The ends exactly as drawn (a closed guide stays closed).
        rounded[0] = frame.Start;
        rounded[rounded.Count - 1] = frame.End;
        return new GuideFrame(rounded, frame.StepCount, frame.Bends);
    }

    /// <summary>How many pieces the guides of the real borders had in the fitting (12 ruler steps).</summary>
    public const int FittedGuideBends = 12;

    /// <summary>
    /// The sideways offset of the big shapes that a coarse guide leaves out,
    /// as a part of the guide length (multiply by strength and length).
    /// </summary>
    /// <param name="frame">The guide; its Bends say how coarse it is.</param>
    /// <param name="settings">CoarseAmount and CoarseFrequency are used.</param>
    /// <param name="key">The noise key.</param>
    /// <param name="u">The place along the guide, 0 to 1.</param>
    /// <returns>0 for a guide of 12 bends or more, or when CoarseAmount is 0.</returns>
    public static double CoarseOffset(GuideFrame frame, FittedSettings settings, ulong key, double u)
    {
        // WHY: a person who draws a straight line across a coast leaves out
        // its big bays and headlands; one who draws 12 bends leaves out only
        // the smaller ones. The real borders were measured against guides of
        // 12, 4 and 1 pieces, and the size of what was left out grew about
        // in proportion to the pieces' length (its distance from the guide
        // grew about 3 times from 12 to 4 pieces, about 5 times from 4 to 1).
        // So the added shapes are waves of the pieces' size, of height
        // CoarseAmount times a piece's length, fading out as the guide
        // nears 12 pieces. (The fitting's "12 piece" guides mostly count 9
        // to 12 bends, as nearly straight steps merge, so they too got a
        // little of these shapes in the fit.)
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(settings);
        int pieces = frame.Bends;
        if (pieces >= FittedGuideBends || settings.CoarseAmount <= 0)
        {
            return 0;
        }

        double fade = 1 - (pieces / (double)FittedGuideBends);
        double frequency = pieces * settings.CoarseFrequency;
        int layers = 1;
        while (frequency * (1 << layers) <= 2 * FittedGuideBends && layers < 6)
        {
            layers++;
        }

        // Persistence 0.5: each finer layer half as strong, so the big
        // shapes stay big and do not crumple the line.
        // The place along the line is itself wobbled a little, so the waves
        // are of uneven lengths (the project owner found them "too regular").
        double uneven = u + (0.35 / frequency * SmoothNoise.Line(key + 7, u * frequency * 0.7));
        return settings.CoarseAmount / pieces * fade * SmoothNoise.FractalLine(key, uneven * frequency, layers, 0.5);
    }

    /// <summary>The inlet depth multiplier for a guide of this many pieces (see CoarseInletGain).</summary>
    /// <param name="pieces">The guide's bends, 1 or more.</param>
    /// <param name="gain">The style's CoarseInletGain.</param>
    /// <returns>1 + gain * (12 / pieces - 1), never below 1. Example: gain 0.2, 1 piece: 3.2.</returns>
    public static double CoarseInletScale(int pieces, double gain)
    {
        double ratio = FittedGuideBends / (double)Math.Max(1, pieces);
        return Math.Max(1, 1 + (gain * (ratio - 1)));
    }

    /// <summary>
    /// How many noise layers reach from a first frequency down to the size
    /// of three samples. Example: frequency 3 and 1,000 samples give 7
    /// layers (3, 6, 12 ... 192 bumps per guide length).
    /// </summary>
    /// <param name="frequency">Bumps per guide length in the first layer.</param>
    /// <param name="sampleCount">Samples per guide length.</param>
    /// <returns>At least 1.</returns>
    public static int LayersFor(double frequency, int sampleCount)
    {
        int layers = 1;
        double finest = frequency;
        while (finest * 2 <= sampleCount / 3.0 && layers < 16)
        {
            finest *= 2;
            layers++;
        }

        return layers;
    }

    /// <summary>
    /// How many wander layers there are: from WanderFrequency down to the
    /// first detail layer (the detail is added separately, along the big
    /// shapes), or down to three samples when there is no detail.
    /// </summary>
    /// <param name="s">The settings.</param>
    /// <returns>At least 1.</returns>
    public static int WanderLayers(FittedSettings s)
    {
        ArgumentNullException.ThrowIfNull(s);
        double finest = s.DetailAmount > 0 ? Math.Min(s.DetailFrequency, s.SampleCount / 3.0) : s.SampleCount / 3.0;
        return LayersFor(s.WanderFrequency, (int)(finest * 3));
    }

    /// <summary>
    /// Makes smooth bumps more block-shaped: values near 0 are multiplied
    /// by 1 + squareness, large ones level off near height * (1 + squareness)
    /// / squareness. So the sides get steeper and the tops flatter.
    /// </summary>
    /// <param name="value">The offset (a part of the guide length).</param>
    /// <param name="height">The typical height of the big shapes, more than 0.</param>
    /// <param name="squareness">0 (unchanged) or more.</param>
    /// <returns>The squared offset. Example: value 0.05, height 0.1, squareness 3: 0.08.</returns>
    public static double Squared(double value, double height, double squareness)
    {
        if (squareness <= 0 || height <= 0)
        {
            return value;
        }

        return value * (1 + squareness) / (1 + (squareness * Math.Abs(value) / height));
    }
}
