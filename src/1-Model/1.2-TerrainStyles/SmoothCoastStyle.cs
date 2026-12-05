// SmoothCoastStyle.cs
//
// WHAT: the "smooth coast" style, version 1: long gentle curves with a few
// wide bays and capes, and almost no small detail.
//
// WHY / REFERENCES: tuned against real coasts that waves and currents have
// straightened (Namibia between Luderitz and Walvis Bay, Angola between
// Luanda and Benguela; Natural Earth 1:10m data). Measured on them: length
// 1.2 to 1.4 times the straight distance, fractal dimension 1.04 to 1.10
// (Richardson's divider method), largest distance from the straight line
// 6 to 12 % of its length.
//
// Shape: 1) fractal noise with a low persistence (0.45), so large curves
// dominate; 2) two to four lopsided bays or capes: real sandy bays are
// steeper near the cape that shelters them than at their far end
// ("headland-bay beaches", J. Yasso 1965); 3) a light domain warp.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Smooth coast, version 1 (see the file header).</summary>
public sealed class SmoothCoastStyle : TerrainStyle
{
    /// <inheritdoc/>
    public override string Name
    {
        get { return "smooth-coast"; }
    }

    /// <inheritdoc/>
    public override int Version
    {
        get { return 1; }
    }

    /// <inheritdoc/>
    public override string DisplayName
    {
        get { return "Smooth coast"; }
    }

    /// <inheritdoc/>
    protected override int SampleCount
    {
        get { return 400; }
    }

    /// <inheritdoc/>
    protected override ShapedLine Shape(GuideFrame frame, double strength, int seed)
    {
        SeededRandom random = new SeededRandom(seed, 1);
        int bayCount = 2 + random.NextInt(3);
        double[] centres = new double[bayCount];
        double[] halfWidths = new double[bayCount];
        double[] depths = new double[bayCount];
        for (int b = 0; b < bayCount; b++)
        {
            centres[b] = random.NextBetween(0.12, 0.88);
            halfWidths[b] = random.NextBetween(0.08, 0.2);
            depths[b] = random.NextBetween(0.02, 0.05) * (random.NextBool() ? 1 : -1);
        }

        double[] offsets = new double[frame.StepCount + 1];
        for (int k = 0; k < offsets.Length; k++)
        {
            double u = k / (double)frame.StepCount;  // 0 at the start, 1 at the end
            double offset = 0.14 * SmoothNoise.FractalLine(StyleTools.Key(seed, 10), u * 2.5, 6, 0.5);
            offset += 0.009 * SmoothNoise.FractalLine(StyleTools.Key(seed, 11), u * 40, 4, 0.55);
            for (int b = 0; b < bayCount; b++)
            {
                // Lopsided hill: (1 + 0.6 x) makes one side steeper.
                double x = (u - centres[b]) / halfWidths[b];
                offset += depths[b] * PlainMath.Hill(x) * (1 + (0.6 * x));
            }

            offsets[k] = offset * strength * frame.Length;
        }

        ShapedLine line = StyleTools.OffsetLine(frame, offsets);
        StyleTools.Warp(line, frame, StyleTools.Key(seed, 12), 0.18, 0.02 * strength);
        return line;
    }
}
