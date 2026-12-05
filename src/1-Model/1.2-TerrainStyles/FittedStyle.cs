// FittedStyle.cs
//
// WHAT: a terrain style whose look comes entirely from its settings
// (FittedSettings.cs), fitted to real borders in step 6b. The fitted styles
// themselves (fjord coast 2, rocky coast 1, mountain 2, fragmented
// political 2, river 2) are listed with their settings in FittedStyles.cs.
//
// HOW A LINE IS SHAPED (each part is off when its setting is 0):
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
using FantasyMap.Model.Geometry;

namespace FantasyMap.Model.TerrainStyles;

/// <summary>A terrain style made from fitted settings (see the file header).</summary>
public sealed class FittedStyle : TerrainStyle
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
        // A line that cannot be repaired would make TerrainStyle calm it
        // (smaller shapes) or, at last, return the bare guide: straight
        // pieces that look like "triangles". So first try up to three other
        // random patterns at full strength (always the same ones for the
        // same recipe, so the result stays reproducible).
        ShapedLine line = ShapeOnce(frame, strength, seed);
        for (int retry = 1; retry <= 3 && CrossingRepair.Repair(Copy(line), frame) == null; retry++)
        {
            line = ShapeOnce(frame, strength, unchecked(seed + (retry * 7919)));
        }

        return line;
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

        double[] amounts = { s.WanderAmount, s.DetailAmount, s.RidgeAmount, s.WarpAmount, s.InletsPerLine, s.InletDepth, s.MeanderSwing, s.SalientCount, s.SalientHeight, s.CoarseAmount, s.CoarseInletGain, s.Squareness };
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
        return settings.CoarseAmount / pieces * fade * SmoothNoise.FractalLine(key, u * frequency, layers, 0.5);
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

    // The settings with deeper inlets for a coarse guide (CoarseInletScale).
    private FittedSettings ForGuide(GuideFrame frame)
    {
        if (Settings.CoarseInletGain <= 0)
        {
            return Settings;
        }

        return Settings with { InletDepth = Settings.InletDepth * CoarseInletScale(frame.Bends, Settings.CoarseInletGain) };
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
