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
//   3. inlets cut into the land side (InletCutter.cs).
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
        ShapedLine line = Settings.MeanderSwing > 0
            ? MeanderWalk.Walk(frame, Settings, strength, seed)
            : StyleTools.OffsetLine(frame, Offsets(frame, strength, seed));
        if (Settings.WarpAmount > 0)
        {
            StyleTools.Warp(line, frame, StyleTools.Key(seed, 62), Settings.WarpWavelength, Settings.WarpAmount * strength);
        }

        InletCutter.Cut(line, frame, Settings, strength, seed);
        return line;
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

    // Part 1 of the file header: the sideways offset of each guide sample.
    private double[] Offsets(GuideFrame frame, double strength, int seed)
    {
        FittedSettings s = Settings;
        int wanderLayers = LayersFor(s.WanderFrequency, s.SampleCount);
        int detailLayers = LayersFor(s.DetailFrequency, s.SampleCount);
        Salients salients = new Salients(s, seed);
        ulong wanderKey = StyleTools.Key(seed, 60);
        ulong detailKey = StyleTools.Key(seed, 61);
        ulong ridgeKey = StyleTools.Key(seed, 63);
        double[] offsets = new double[frame.StepCount + 1];
        for (int k = 0; k < offsets.Length; k++)
        {
            double u = k / (double)frame.StepCount;
            double offset = s.WanderAmount * SmoothNoise.FractalLine(wanderKey, u * s.WanderFrequency, wanderLayers, s.WanderPersistence);
            offset += s.DetailAmount * SmoothNoise.FractalLine(detailKey, u * s.DetailFrequency, detailLayers, s.DetailPersistence);
            if (s.RidgeAmount > 0)
            {
                // Ridged noise: |noise| - 0.5 has sharp V creases (Musgrave,
                // "Texturing and Modeling", ridged multifractal), as in v1.
                double ridge = Math.Abs(SmoothNoise.Line(ridgeKey, u * 10)) - 0.5;
                ridge += 0.5 * (Math.Abs(SmoothNoise.Line(ridgeKey + 1, u * 22)) - 0.5);
                offset += s.RidgeAmount * ridge;
            }

            offset += salients.HeightAt(u);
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
