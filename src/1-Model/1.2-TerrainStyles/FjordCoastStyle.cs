// FjordCoastStyle.cs
//
// WHAT: the "fjord coast" style, version 1: a very rough coast cut by long,
// narrow, winding inlets (fjords) that branch inland, like western Norway.
//
// WHY / REFERENCES: tuned against Norway's west coast (Stavanger to Bergen,
// Nordfjord to Molde) and Scotland's west coast (Natural Earth 1:10m, main
// coast only). Measured on them: length 4 to 9 times the straight distance,
// fractal dimension 1.32 to 1.42 (Norway's famous value is about 1.5 on
// more detailed maps: J. Feder, "Fractals", 1988), and fjords reaching
// inland up to half the coast's length. Fjords are glacier-carved valleys:
// much deeper than wide, roughly at right angles to the coast, bending
// along their length, with side arms (FjordBuilder draws one fjord).
//
// Land is on the RIGHT of the guide as drawn; to cut fjords into the
// other side, draw the line the other way.
//
// Shape: 1) a rough base coast (fractal noise, persistence 0.68, plus a
// domain warp); 2) fjords placed one per stretch of coast, deepest few
// rare (depth grows with the square of a random number), added from the
// far end backwards so earlier positions keep their places; 3) a fjord
// that would cross the line is shortened and tried again, then dropped.
// Skerries (small islands off the coast) are not drawn: an island is a
// separate province, which a single border line cannot create.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Fjord coast, version 1 (see the file header).</summary>
public sealed class FjordCoastStyle : TerrainStyle
{
    /// <inheritdoc/>
    public override string Name
    {
        get { return "fjord-coast"; }
    }

    /// <inheritdoc/>
    public override int Version
    {
        get { return 1; }
    }

    /// <inheritdoc/>
    public override string DisplayName
    {
        get { return "Fjord coast"; }
    }

    /// <inheritdoc/>
    protected override int SampleCount
    {
        get { return 500; }
    }

    /// <inheritdoc/>
    protected override ShapedLine Shape(GuideFrame frame, double strength, int seed)
    {
        double[] offsets = new double[frame.StepCount + 1];
        for (int k = 0; k < offsets.Length; k++)
        {
            double u = k / (double)frame.StepCount;
            double offset = 0.06 * SmoothNoise.FractalLine(StyleTools.Key(seed, 40), u * 3, 7, 0.7);
            offset += 0.002 * SmoothNoise.FractalLine(StyleTools.Key(seed, 41), u * 50, 3, 0.6);
            offsets[k] = offset * strength * frame.Length;
        }

        ShapedLine line = StyleTools.OffsetLine(frame, offsets);
        StyleTools.Warp(line, frame, StyleTools.Key(seed, 42), 0.08, 0.035 * strength);

        // Choose the fjords: one per equal stretch of the middle 80 % of the coast.
        SeededRandom random = new SeededRandom(seed, 2);
        int count = (int)Math.Round(strength * (14 + random.NextInt(8)));
        double[] places = new double[count];
        for (int f = 0; f < count; f++)
        {
            places[f] = 0.1 + (0.8 * (f + random.NextBetween(0.15, 0.85)) / count);
        }

        // Each fjord draws its numbers from its own generator, so shortening
        // one fjord does not change the others.
        for (int f = count - 1; f >= 0; f--)
        {
            AddFjord(line, frame, strength, seed, 100 + (ulong)f, places[f]);
        }

        return line;
    }

    // Cuts one fjord into the line at place u (0 to 1 along the guide).
    // The base positions of the line are still at their original indexes
    // here, because fjords are added from the far end backwards.
    private static void AddFjord(ShapedLine line, GuideFrame frame, double strength, int seed, ulong stream, double u)
    {
        SeededRandom random = new SeededRandom(seed, stream);
        double luck = random.NextDouble();
        double depth = frame.Length * strength * (0.06 + (0.4 * luck * luck * luck) + (0.1 * luck));
        double widthPart = random.NextBetween(0.035, 0.07);
        double turn = random.NextBetween(-0.5, 0.5);
        int mouth = (int)Math.Round(u * frame.StepCount);
        double s = mouth * frame.StepLength;

        for (int attempt = 0; attempt < 4; attempt++)
        {
            // Mouth: from position (mouth - half) to (mouth + half), at least one step each side.
            int half = Math.Max(2, (int)Math.Ceiling(depth * widthPart / 2 / frame.StepLength));
            int first = mouth - half;
            int last = mouth + half;
            if (first < 1 || last > frame.StepCount - 1)
            {
                return;
            }

            Position inland = Rotate(frame.RightAt(s), turn);
            // Same numbers at every attempt: only the depth changes.
            FjordBuilder builder = new FjordBuilder(new SeededRandom(seed, stream + 1000000));
            List<Position> outline = builder.Build(line.Points[first], line.Points[last], inland, depth, 0);

            // Try it: replace the positions between the mouth's corners.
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
                    line.Anchors.Insert(first + 1, s);
                }

                return;
            }

            depth *= 0.7;  // too long for the room it has: shorten and try again
        }
    }

    // True when a segment between indexes "from" and "to" crosses another.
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

    /// <summary>Turns a direction by an angle; positive turns right on screen (y points down).</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="angle">Angle in radians.</param>
    /// <returns>The turned direction, same length.</returns>
    public static Position Rotate(Position direction, double angle)
    {
        double cos = PlainMath.Cosine(angle);
        double sin = PlainMath.Sine(angle);
        return new Position((direction.X * cos) - (direction.Y * sin), (direction.X * sin) + (direction.Y * cos));
    }
}
