// InletCutter.cs
//
// WHAT: cuts inlets (fjords, rias, bays) into the land side of a shaped line,
// for fitted styles (FittedStyle.cs). Each inlet is drawn by FjordBuilder,
// at right angles to the coast give or take a random turn, and is shortened
// (then dropped) if it would cross the line.
//
// WHY: the same steps as version 1 of the fjord coast (FjordCoastStyle.cs),
// with the counts and sizes taken from FittedSettings instead of fixed
// numbers, so that the fitting program can set them from real coasts.
// Inlets are added from the far end backwards, so earlier positions keep
// their places; each inlet draws its numbers from its own generator, so
// shortening one does not change the others.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Cuts inlets into a shaped line (see the file header).</summary>
public static class InletCutter
{
    /// <summary>Cuts the inlets of the settings into a line.</summary>
    /// <param name="line">The shaped line, one position per sample of "frame" (changed in place).</param>
    /// <param name="frame">The frame the line was sampled along (for fitted styles, the
    /// line with its big shapes and detail, see DetailLayer).</param>
    /// <param name="lengthUnit">The length that InletDepth is a part of: the guide's length.</param>
    /// <param name="settings">Inlet count, depth, spread and width.</param>
    /// <param name="strength">Roughness times 2.</param>
    /// <param name="seed">The recipe's seed.</param>
    public static void Cut(ShapedLine line, GuideFrame frame, double lengthUnit, FittedSettings settings, double strength, int seed)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(settings);
        SeededRandom random = new SeededRandom(seed, 2);
        int count = (int)Math.Round(strength * settings.InletsPerLine * random.NextBetween(0.75, 1.25));
        if (count <= 0 || settings.InletDepth <= 0)
        {
            return;
        }

        // One inlet per equal stretch of the middle 90 % of the line.
        double[] places = new double[count];
        for (int f = 0; f < count; f++)
        {
            places[f] = 0.05 + (0.9 * (f + random.NextBetween(0.15, 0.85)) / count);
        }

        for (int f = count - 1; f >= 0; f--)
        {
            CutOne(line, frame, lengthUnit, settings, strength, seed, 100 + (ulong)f, places[f]);
        }
    }

    private static void CutOne(ShapedLine line, GuideFrame frame, double lengthUnit, FittedSettings settings, double strength, int seed, ulong stream, double u)
    {
        SeededRandom random = new SeededRandom(seed, stream);
        double luck = random.NextDouble();

        // Mixed depth: a constant part and a part growing with the cube of
        // a random number (mostly small, rarely very large). 4 * luck^3
        // averages 1, so the average depth is InletDepth whatever the spread.
        double spread = PlainMath.Clamp(settings.InletDepthSpread, 0, 1);
        double depth = lengthUnit * strength * settings.InletDepth * ((1 - spread) + (spread * 4 * luck * luck * luck));
        double widthPart = settings.InletWidth * random.NextBetween(0.7, 1.4);
        double turn = random.NextBetween(-0.5, 0.5);
        int mouth = (int)Math.Round(u * frame.StepCount);
        double s = mouth * frame.StepLength;
        double anchor = line.Anchors[Math.Min(mouth, line.Count - 1)];  // on the guide, for CrossingRepair
        for (int attempt = 0; attempt < 4; attempt++)
        {
            int half = Math.Max(2, (int)Math.Ceiling(depth * widthPart / 2 / frame.StepLength));
            int first = mouth - half;
            int last = mouth + half;
            if (first < 1 || last > frame.StepCount - 1 || last >= line.Count - 1)
            {
                return;
            }

            Position inland = FjordCoastStyle.Rotate(frame.RightAt(s), turn);
            FjordBuilder builder = new FjordBuilder(new SeededRandom(seed, stream + 1000000));
            List<Position> outline = builder.Build(line.Points[first], line.Points[last], inland, depth, 0);
            List<Position> trial = new List<Position>(line.Points);
            trial.RemoveRange(first + 1, last - first - 1);
            trial.InsertRange(first + 1, outline);
            if (!CrossesNewPart(trial, first, first + outline.Count + 1))
            {
                line.Points.RemoveRange(first + 1, last - first - 1);
                line.Anchors.RemoveRange(first + 1, last - first - 1);
                line.Points.InsertRange(first + 1, outline);
                for (int k = 0; k < outline.Count; k++)
                {
                    line.Anchors.Insert(first + 1, anchor);
                }

                return;
            }

            depth *= 0.7;  // too long for the room it has: shorten and try again
        }
    }

    private static bool CrossesNewPart(List<Position> trial, int from, int to)
    {
        foreach (int segment in CrossingFinder.FindSelfCrossings(trial))
        {
            if (segment >= from && segment <= to)
            {
                return true;
            }
        }

        return false;
    }
}
