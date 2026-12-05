// FittedStyle.cs
//
// WHAT: a terrain style whose look comes entirely from its settings
// (FittedSettings.cs), fitted to real borders in step 6b. The fitted styles
// themselves (fjord coast 2, rocky coast 1, mountain 2, fragmented
// political 2, river 2) are listed with their settings in FittedStyles.cs.
//
// HOW A LINE IS SHAPED (each part is off when its setting is 0):
//   0. the guide's corners rounded (GuideRounding, FittedStyleTools.cs);
//   1. the base: either sideways offsets from the guide (wander, detail,
//      ridges, salients), or, for rivers, a meandering walk (MeanderWalk.cs);
//   2. a domain warp: whole areas pushed sideways and along (lobes);
//   3. inlets cut into the land side (InletCutter.cs);
//   4. big shapes added to a guide coarser than the fitting's (CoarseOffset):
//      in the offsets of part 1 or the river walk.
// The river walk ignores ridges and salients, and cannot have inlets.
// The shared steps (ends kept, crossings repaired, positions simplified)
// are those of every style (TerrainStyle.cs).
//
// Layers of noise ("octaves"): each finer layer has twice the frequency of
// the one before and "persistence" times its strength, down to the size of
// three samples. The persistence sets how rough the line stays when you
// zoom in, which is what the fractal dimension of real coasts measures
// (B. Mandelbrot, "How long is the coast of Britain?", Science, 1967).
//
// Only plain arithmetic is used (CLAUDE.md rule 7), so every computer
// gives the same line for the same recipe.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>A terrain style made from fitted settings (see the file header).</summary>
public sealed partial class FittedStyle : TerrainStyle
{
    private readonly string name;
    private readonly int version;
    private readonly string displayName;

    /// <summary>Creates a fitted style.</summary>
    /// <param name="name">The name stored in files, for example "fjord-coast".</param>
    /// <param name="version">The recipe version; never reuse one with other settings.</param>
    /// <param name="displayName">The name shown to people.</param>
    /// <param name="settings">The fitted settings.</param>
    public FittedStyle(string name, int version, string displayName, FittedSettings settings)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(settings);
        Check(settings);
        this.name = name;
        this.version = version;
        this.displayName = displayName;
        Settings = settings;
    }

    /// <summary>The settings this style draws with.</summary>
    public FittedSettings Settings { get; }

    /// <inheritdoc/>
    public override string Name
    {
        get { return name; }
    }

    /// <inheritdoc/>
    public override int Version
    {
        get { return version; }
    }

    /// <inheritdoc/>
    public override string DisplayName
    {
        get { return displayName; }
    }

    /// <inheritdoc/>
    protected override int SampleCount
    {
        get { return Settings.SampleCount; }
    }

    /// <inheritdoc/>
    protected override ShapedLine Shape(GuideFrame frame, double strength, int seed)
    {
        // A line that cannot be repaired (or has parts almost touching) would make TerrainStyle calm it
        // (smaller shapes) or, at last, return the bare guide: straight
        // pieces that look like "triangles". So first try up to three other
        // random patterns at full strength (always the same ones for the
        // same recipe, so the result stays reproducible).
        // The shapes are built around the guide with its corners rounded
        // (GuideRounding); the repair test uses the guide as drawn, as
        // TerrainStyle does.
        GuideFrame shaping = RoundedFrame(frame, Settings);
        ShapedLine line = ShapeOnce(shaping, strength, seed);
        for (int retry = 1; retry <= 3 && !IsUsable(line, frame); retry++)
        {
            line = ShapeOnce(shaping, strength, unchecked(seed + (retry * 7919)));
        }

        return line;
    }

    // True when the line can be repaired and, once repaired, no two of its
    // parts come closer than a ten-thousandth of the guide length (narrow
    // fjord tips could otherwise be glued together when the line is added
    // to the map, and the drawing command would then calm the line).
    private static bool IsUsable(ShapedLine line, GuideFrame frame)
    {
        List<Position>? repaired = CrossingRepair.Repair(Copy(line), frame);
        return repaired != null && CrossingFinder.FindSelfCrossings(repaired, frame.Length * 0.0001).Count == 0;
    }

    // The big shapes as straight runs between corners: the positions that
    // Douglas-Peucker simplification keeps (LineSimplifier), with their anchors.
    private static ShapedLine StraightRunsOf(ShapedLine big, double tolerance)
    {
        List<Position> kept = LineSimplifier.Simplify(big.Points, tolerance);
        ShapedLine runs = new ShapedLine();
        int k = 0;
        foreach (Position p in kept)
        {
            // The kept positions are the original ones, in order: find each.
            while (k < big.Count - 1 && big.Points[k] != p)
            {
                k++;
            }

            runs.Add(p, big.Anchors[k]);
        }

        return runs;
    }

    // A copy, because CrossingRepair changes the line it is given.
    private static ShapedLine Copy(ShapedLine line)
    {
        ShapedLine copy = new ShapedLine();
        for (int k = 0; k < line.Count; k++)
        {
            copy.Add(line.Points[k], line.Anchors[k]);
        }

        return copy;
    }

    // One attempt at the line: big shapes, detail along them, inlets.
    private ShapedLine ShapeOnce(GuideFrame frame, double strength, int seed)
    {
        // Big shapes first, then small detail laid along them (so a headland's
        // sides get their own wiggles), then inlets cut into the result.
        FittedSettings s = ForGuide(frame);
        ShapedLine big = s.MeanderSwing > 0
            ? MeanderWalk.Walk(frame, s with { DetailAmount = 0 }, strength, seed)
            : StyleTools.OffsetLine(frame, BigOffsets(frame, s, strength, seed));
        if (s.WarpAmount > 0)
        {
            StyleTools.Warp(big, frame, StyleTools.Key(seed, 62), s.WarpWavelength, s.WarpAmount * strength);
        }

        if (s.StraightRuns > 0)
        {
            big = StraightRunsOf(big, s.StraightRuns * frame.Length);
        }

        ShapedLine line = DetailLayer.Add(big, frame, s, strength, seed, out GuideFrame lineFrame);
        InletCutter.Cut(line, lineFrame, frame.Length, s, strength, seed);
        return line;
    }

    // Refuses settings that cannot make a sensible line, with a clear message.
    private static void Check(FittedSettings s)
    {
        if (s.SampleCount < 2)
        {
            throw new ArgumentException("SampleCount must be 2 or more.", nameof(s));
        }

        double[] amounts = { s.WanderAmount, s.DetailAmount, s.RidgeAmount, s.WarpAmount, s.InletsPerLine, s.InletDepth, s.MeanderSwing, s.SalientCount, s.SalientHeight, s.CoarseAmount, s.CoarseInletGain, s.Squareness, s.GuideRounding, s.StraightRuns, s.CoarseDetailCut };
        foreach (double amount in amounts)
        {
            if (!(amount >= 0))
            {
                throw new ArgumentException("Amounts, counts and gains cannot be negative.", nameof(s));
            }
        }

        if (!(s.WanderPersistence < 1) || !(s.DetailPersistence < 1))
        {
            throw new ArgumentException("A persistence must be below 1, or finer layers would grow.", nameof(s));
        }

        if (s.MeanderSwing > 0 && s.InletsPerLine > 0 && s.InletDepth > 0)
        {
            // InletCutter finds an inlet's mouth by sample number, which only
            // works when the line has one position per guide sample.
            throw new ArgumentException("A river (meander) style cannot have inlets.", nameof(s));
        }
    }

    // The settings with deeper inlets for a coarse guide (CoarseInletScale).
    private FittedSettings ForGuide(GuideFrame frame)
    {
        if (Settings.CoarseInletGain <= 0)
        {
            return Settings;
        }

        return Settings with { InletDepth = Settings.InletDepth * CoarseInletScale(frame.Bends, Settings.CoarseInletGain) };
    }

    // Part 1 of the file header: the sideways offset of each guide sample
    // for the big shapes (wander, salients and coarse shapes, squared; ridges).
    private static double[] BigOffsets(GuideFrame frame, FittedSettings s, double strength, int seed)
    {
        int wanderLayers = WanderLayers(s);
        Salients salients = new Salients(s, seed);
        ulong wanderKey = StyleTools.Key(seed, 60);
        ulong ridgeKey = StyleTools.Key(seed, 63);
        ulong coarseKey = StyleTools.Key(seed, 64);

        // The typical height of the big shapes, for Squared: the wander's
        // and the coarse shapes' sizes (the latter as in CoarseOffset).
        int pieces = Math.Min(frame.Bends, FittedGuideBends);
        double coarseHeight = s.CoarseAmount / pieces * (1 - (pieces / (double)FittedGuideBends));
        double height = s.WanderAmount + s.SalientHeight + coarseHeight;
        double[] offsets = new double[frame.StepCount + 1];
        for (int k = 0; k < offsets.Length; k++)
        {
            double u = k / (double)frame.StepCount;
            double offset = s.WanderAmount * SmoothNoise.FractalLine(wanderKey, u * s.WanderFrequency, wanderLayers, s.WanderPersistence);
            offset += salients.HeightAt(u);
            offset += CoarseOffset(frame, s, coarseKey, u);
            offset = Squared(offset, height, s.Squareness);
            if (s.RidgeAmount > 0)
            {
                // Ridged noise: |noise| - 0.5 has sharp V creases (Musgrave,
                // "Texturing and Modeling", ridged multifractal), as in v1.
                double ridge = Math.Abs(SmoothNoise.Line(ridgeKey, u * 10)) - 0.5;
                ridge += 0.5 * (Math.Abs(SmoothNoise.Line(ridgeKey + 1, u * 22)) - 0.5);
                offset += s.RidgeAmount * ridge;
            }

            offsets[k] = offset * strength * frame.Length;
        }

        return offsets;
    }

    // Salients: a few broad hills of random place, width and side.
    private sealed class Salients
    {
        private readonly double[] centres;
        private readonly double[] halfWidths;
        private readonly double[] heights;

        public Salients(FittedSettings settings, int seed)
        {
            SeededRandom random = new SeededRandom(seed, 3);
            int count = settings.SalientHeight > 0 ? (int)Math.Round(settings.SalientCount * random.NextBetween(0.6, 1.4)) : 0;
            centres = new double[count];
            halfWidths = new double[count];
            heights = new double[count];
            for (int n = 0; n < count; n++)
            {
                centres[n] = random.NextBetween(0.1, 0.9);
                halfWidths[n] = random.NextBetween(0.04, 0.12);
                heights[n] = settings.SalientHeight * random.NextBetween(0.5, 1.5) * (random.NextBool() ? 1 : -1);
            }
        }

        public double HeightAt(double u)
        {
            double sum = 0;
            for (int n = 0; n < centres.Length; n++)
            {
                sum += heights[n] * PlainMath.Hill((u - centres[n]) / halfWidths[n]);
            }

            return sum;
        }
    }
}
