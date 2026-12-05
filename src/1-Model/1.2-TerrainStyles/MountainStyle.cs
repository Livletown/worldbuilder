// MountainStyle.cs
//
// WHAT: the "mountain" style, version 1: a border along a crest. Angular
// zigzags at several sizes, small sharp notches where the border dips into
// a valley head, and a few broad lobes around massifs.
//
// WHY / REFERENCES: tuned against real watershed borders (France and Spain
// along the Pyrenees, Chile and Argentina along the Andes between 33 and 38
// degrees south, Italy and Switzerland; Natural Earth 1:10m). Measured on
// them: length 1.3 to 2.1 times the straight distance, fractal dimension
// 1.07 to 1.17, largest distance from the straight line 7 to 23 %.
//
// Shape: 1) fractal noise with persistence 0.55 (rougher than a coast);
// 2) "ridged" noise, |noise| - 0.5, whose sharp creases make the V-shaped
// corners of crest lines (Musgrave, "Texturing and Modeling", ridged
// multifractal); 3) narrow triangular notches; 4) a coarse sample spacing
// (1/220 of the length) joined by straight segments, which keeps corners
// sharp instead of rounded; 5) a domain warp for the lobes.

using System;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Mountain border, version 1 (see the file header).</summary>
public sealed class MountainStyle : TerrainStyle
{
    /// <inheritdoc/>
    public override string Name
    {
        get { return "mountain"; }
    }

    /// <inheritdoc/>
    public override int Version
    {
        get { return 1; }
    }

    /// <inheritdoc/>
    public override string DisplayName
    {
        get { return "Mountain border"; }
    }

    /// <inheritdoc/>
    protected override int SampleCount
    {
        get { return 220; }
    }

    /// <inheritdoc/>
    protected override ShapedLine Shape(GuideFrame frame, double strength, int seed)
    {
        SeededRandom random = new SeededRandom(seed, 1);
        int notchCount = 6 + random.NextInt(5);
        double[] centres = new double[notchCount];
        double[] halfWidths = new double[notchCount];
        double[] depths = new double[notchCount];
        for (int n = 0; n < notchCount; n++)
        {
            centres[n] = random.NextBetween(0.08, 0.92);
            halfWidths[n] = random.NextBetween(0.01, 0.02);
            depths[n] = random.NextBetween(0.008, 0.02) * (random.NextBool() ? 1 : -1);
        }

        ulong wanderKey = StyleTools.Key(seed, 20);
        ulong ridgeKey = StyleTools.Key(seed, 21);
        double[] offsets = new double[frame.StepCount + 1];
        for (int k = 0; k < offsets.Length; k++)
        {
            double u = k / (double)frame.StepCount;
            double offset = 0.135 * SmoothNoise.FractalLine(wanderKey, u * 2.5, 6, 0.58);
            double ridge = Math.Abs(SmoothNoise.Line(ridgeKey, u * 10)) - 0.5;
            ridge += 0.5 * (Math.Abs(SmoothNoise.Line(ridgeKey + 1, u * 22)) - 0.5);
            offset += 0.05 * ridge;
            for (int n = 0; n < notchCount; n++)
            {
                // Triangle: 1 at the centre, 0 at one half-width away.
                double x = Math.Abs(u - centres[n]) / halfWidths[n];
                if (x < 1)
                {
                    offset += depths[n] * (1 - x);
                }
            }

            offsets[k] = offset * strength * frame.Length;
        }

        ShapedLine line = StyleTools.OffsetLine(frame, offsets);
        StyleTools.Warp(line, frame, StyleTools.Key(seed, 22), 0.1, 0.055 * strength);
        return line;
    }
}
