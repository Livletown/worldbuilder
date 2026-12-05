// RiverStyle.cs
//
// WHAT: the "river" style, version 1: a border that follows a meandering
// river. Regular, rounded bends of varying size, a slow overall wander,
// and fine wobble.
//
// WHY / REFERENCES: compared with real river borders (the Prut between
// Romania and Moldova, the Rio Grande at Big Bend, the Danube between
// Romania and Bulgaria; Natural Earth 1:10m). At that whole-country scale
// they are only 1.1 to 1.6 times longer than the straight distance, and
// the bends are smaller than the data's detail. On a province map a river
// border is much shorter, so the bends of the river itself show: the style
// therefore draws them, with roughness setting how strongly they loop.
//
// Shape: the "sine-generated curve" of meanders (W. Langbein and L. Leopold,
// "River meanders: theory of minimum variance", USGS Professional Paper
// 422-H, 1966), with the skew term of Y. Kinoshita (1961): the river's
// heading swings as theta = A (sin phi + 0.15 cos 3 phi) while phi advances
// with the distance travelled. The bend length (about 7 to 12 bends per
// border) and the swing A vary slowly along the river, as in nature.
// The curve is walked step by step, then laid along the guide.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>River border, version 1 (see the file header).</summary>
public sealed class RiverStyle : TerrainStyle
{
    /// <inheritdoc/>
    public override string Name
    {
        get { return "river"; }
    }

    /// <inheritdoc/>
    public override int Version
    {
        get { return 1; }
    }

    /// <inheritdoc/>
    public override string DisplayName
    {
        get { return "River"; }
    }

    /// <inheritdoc/>
    protected override int SampleCount
    {
        get { return 400; }
    }

    /// <inheritdoc/>
    protected override ShapedLine Shape(GuideFrame frame, double strength, int seed)
    {
        double length = frame.Length;
        SeededRandom random = new SeededRandom(seed, 1);
        double bendLength = length / random.NextBetween(4, 8);   // one full bend (left and right)
        double swing = 0.85 * strength;                            // largest heading swing, radians
        double phase = random.NextBetween(0, 2 * PlainMath.Pi);
        double step = length / 1500;
        ulong rhythmKey = StyleTools.Key(seed, 50);
        ulong swingKey = StyleTools.Key(seed, 51);

        // Walk the meandering curve: x along the guide, y sideways.
        List<double> xs = new List<double> { 0 };
        List<double> ys = new List<double> { 0 };
        double x = 0;
        double y = 0;
        double travelled = 0;
        int safety = 20000;
        while (x < length && safety-- > 0)
        {
            double u = travelled / length;
            double localSwing = swing * (0.8 + (0.6 * SmoothNoise.FractalLine(swingKey, u * 4, 2, 0.5)));
            double heading = localSwing * (PlainMath.Sine(phase) + (0.15 * PlainMath.Cosine(3 * phase)));
            x += PlainMath.Cosine(heading) * step;
            y += PlainMath.Sine(heading) * step;
            travelled += step;
            phase += 2 * PlainMath.Pi * step / bendLength * (1 + (0.6 * SmoothNoise.Line(rhythmKey, u * 6)));
            xs.Add(x);
            ys.Add(y);
        }

        // Lay the curve on the guide: remove the sideways drift so it ends
        // on the guide, add a slow wander and a fine wobble.
        double endY = ys[ys.Count - 1];
        double endX = xs[xs.Count - 1];
        ulong wanderKey = StyleTools.Key(seed, 52);
        ulong wobbleKey = StyleTools.Key(seed, 53);
        ShapedLine line = new ShapedLine();
        for (int k = 0; k < xs.Count; k++)
        {
            double s = xs[k] * length / endX;   // stretch so the walk ends exactly at the guide's end
            double u = s / length;
            double t = ys[k] - (endY * xs[k] / endX);
            t += length * strength * 0.1 * SmoothNoise.FractalLine(wanderKey, u * 2, 5, 0.55);
            t += length * strength * 0.002 * SmoothNoise.Line(wobbleKey, u * 90);
            line.Add(frame.Map(s, t * frame.Envelope(s)), s);
        }

        return line;
    }
}
