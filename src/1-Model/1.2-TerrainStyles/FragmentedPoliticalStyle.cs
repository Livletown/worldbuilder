// FragmentedPoliticalStyle.cs
//
// WHAT: the "fragmented political" style, version 1: borders of small
// states that grew village by village, like those of the Holy Roman Empire.
// They wander widely, with rounded salients (bulges of one side into the
// other), necks and overhangs, and small irregular wiggles.
//
// WHY / REFERENCES: tuned against borders that still follow old
// small-state lines (Niedersachsen and Sachsen-Anhalt, Thuringen and
// Hessen, Belgium and the Netherlands; Natural Earth 1:10m). Measured on
// them: length 1.6 to 1.9 times the straight distance, fractal dimension
// 1.08 to 1.16, largest distance from the straight line 19 to 26 %: these
// borders wander much more than natural ones at the same roughness.
//
// Shape: 1) strong, rough fractal noise (persistence 0.6); 2) three to six
// rounded salients; 3) small wiggles; 4) a strong domain warp, which bends
// salients into the mushroom and hook shapes seen on the references.
// Enclaves (islands of one state inside another) are not part of a single
// border line; they can be drawn as separate small provinces.

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Fragmented political border, version 1 (see the file header).</summary>
public sealed class FragmentedPoliticalStyle : TerrainStyle
{
    /// <inheritdoc/>
    public override string Name
    {
        get { return "fragmented-political"; }
    }

    /// <inheritdoc/>
    public override int Version
    {
        get { return 1; }
    }

    /// <inheritdoc/>
    public override string DisplayName
    {
        get { return "Fragmented political border"; }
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
        int salientCount = 3 + random.NextInt(4);
        double[] centres = new double[salientCount];
        double[] halfWidths = new double[salientCount];
        double[] heights = new double[salientCount];
        for (int n = 0; n < salientCount; n++)
        {
            centres[n] = random.NextBetween(0.1, 0.9);
            halfWidths[n] = random.NextBetween(0.06, 0.12);
            heights[n] = random.NextBetween(0.02, 0.05) * (random.NextBool() ? 1 : -1);
        }

        double[] offsets = new double[frame.StepCount + 1];
        for (int k = 0; k < offsets.Length; k++)
        {
            double u = k / (double)frame.StepCount;
            double offset = 0.17 * SmoothNoise.FractalLine(StyleTools.Key(seed, 30), u * 3, 7, 0.62);
            offset += 0.15 * SmoothNoise.Line(StyleTools.Key(seed, 33), u * 1.3);
            offset += 0.018 * SmoothNoise.FractalLine(StyleTools.Key(seed, 31), u * 25, 4, 0.6);
            for (int n = 0; n < salientCount; n++)
            {
                offset += heights[n] * PlainMath.Hill((u - centres[n]) / halfWidths[n]);
            }

            offsets[k] = offset * strength * frame.Length;
        }

        ShapedLine line = StyleTools.OffsetLine(frame, offsets);
        StyleTools.Warp(line, frame, StyleTools.Key(seed, 32), 0.1, 0.06 * strength);
        return line;
    }
}
