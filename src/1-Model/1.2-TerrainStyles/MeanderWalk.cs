// MeanderWalk.cs
//
// WHAT: the base line of a fitted river style: the meandering walk of
// version 1 of the river style (RiverStyle.cs), with its swing and bend
// count taken from FittedSettings, and its wander and wobble replaced by the
// settings' wander and detail layers, plus the big shapes added to coarse
// guides (FittedStyle.CoarseOffset). Ridges and salients are not used here.
//
// WHY: rivers are not a guide with noise on top: their shape is a chain of
// bends, the "sine-generated curve" (W. Langbein and L. Leopold, USGS
// Professional Paper 422-H, 1966, with Y. Kinoshita's skew, 1961). The
// heading swings as theta = A (sin phi + 0.15 cos 3 phi) while phi advances
// with the distance travelled; bend length and swing vary slowly.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Walks a meandering river along a guide (see the file header).</summary>
public static class MeanderWalk
{
    /// <summary>Walks the meanders and lays them on the guide.</summary>
    /// <param name="frame">The guide.</param>
    /// <param name="settings">Swing, bends, wander and detail.</param>
    /// <param name="strength">Roughness times 2.</param>
    /// <param name="seed">The recipe's seed.</param>
    /// <returns>The shaped line.</returns>
    public static ShapedLine Walk(GuideFrame frame, FittedSettings settings, double strength, int seed)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(settings);
        double length = frame.Length;
        SeededRandom random = new SeededRandom(seed, 1);
        double bendLength = length / (settings.MeanderBends * random.NextBetween(0.7, 1.3));
        double swing = settings.MeanderSwing * strength;
        double phase = random.NextBetween(0, 2 * PlainMath.Pi);
        double step = length / (settings.SampleCount * 1.5);
        ulong rhythmKey = StyleTools.Key(seed, 50);
        ulong swingKey = StyleTools.Key(seed, 51);
        List<double> xs = new List<double> { 0 };
        List<double> ys = new List<double> { 0 };
        double x = 0;
        double y = 0;
        double travelled = 0;
        int safety = settings.SampleCount * 20;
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

        return LayOnGuide(frame, settings, strength, seed, xs, ys);
    }

    // Stretches the walk so it ends at the guide's end, removes its
    // sideways drift, and adds the wander and detail layers.
    private static ShapedLine LayOnGuide(GuideFrame frame, FittedSettings settings, double strength, int seed, List<double> xs, List<double> ys)
    {
        double length = frame.Length;
        double endY = ys[ys.Count - 1];
        double endX = xs[xs.Count - 1];
        ulong wanderKey = StyleTools.Key(seed, 52);
        ulong detailKey = StyleTools.Key(seed, 53);
        ulong coarseKey = StyleTools.Key(seed, 54);
        int wanderLayers = FittedStyle.LayersFor(settings.WanderFrequency, settings.SampleCount);
        int detailLayers = FittedStyle.LayersFor(settings.DetailFrequency, settings.SampleCount);
        ShapedLine line = new ShapedLine();
        for (int k = 0; k < xs.Count; k++)
        {
            double s = xs[k] * length / endX;
            double u = s / length;
            double t = ys[k] - (endY * xs[k] / endX);
            t += length * strength * settings.WanderAmount * SmoothNoise.FractalLine(wanderKey, u * settings.WanderFrequency, wanderLayers, settings.WanderPersistence);
            t += length * strength * settings.DetailAmount * SmoothNoise.FractalLine(detailKey, u * settings.DetailFrequency, detailLayers, settings.DetailPersistence);
            t += length * strength * FittedStyle.CoarseOffset(frame, settings, coarseKey, u);
            line.Add(frame.Map(s, t * frame.Envelope(s)), s);
        }

        return line;
    }
}
