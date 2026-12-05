// LayerWalks.cs
//
// WHAT: the three ways a walk style lays out one layer, as corners
// relative to the line it follows (LocalStep: along, side):
//  - Square: an "along" piece, then an "across" piece turning about 90
//    degrees, then along again... (the project owner: "noisy should be closer to
//    randomised square waves than to all the other waves");
//  - Smooth: pieces that only turn by wide angles, never acute;
//  - FewTurns: a few turns a fixed distance apart (the "rule" style).
//
// WHY A LEASH: each walk may stray at most MaxDistance km from the line it
// follows; the further out it is, the likelier its next move brings it back.
// The leash shrinks to 0 near both ends, so the border still ends exactly on
// its junctions with other borders.
//
// Plain arithmetic only (PlainMath for sine and cosine), so Windows and
// macOS draw identical borders (CLAUDE.md rule 7).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>The rules of a Square walk at one place along the line (rivers change them along the way).</summary>
/// <param name="PieceLength">Typical length of a piece, km.</param>
/// <param name="MaxDistance">Leash length, km.</param>
/// <param name="CornerVariety">Corners are 90 degrees plus or minus up to this.</param>
/// <param name="AcuteShare">Share of acute corners, 0 to 1.</param>
/// <param name="AcuteFrom">An acute corner turns 90 + this many degrees at least...</param>
/// <param name="AcuteTo">... and at most this many.</param>
public readonly record struct SquareRules(double PieceLength, double MaxDistance, double CornerVariety,
    double AcuteShare, double AcuteFrom = 35, double AcuteTo = 65);

/// <summary>The three layer walks (see the file header).</summary>
public static class LayerWalks
{
    /// <summary>Degrees to radians.</summary>
    public const double Degree = PlainMath.Pi / 180;

    /// <summary>
    /// A Square walk. Example: with pieces of 50 km on a 700 km line, about
    /// 14 "along" pieces, each followed by an "across" piece.
    /// </summary>
    /// <param name="length">Length of the line followed, km.</param>
    /// <param name="rulesAt">The rules at a distance along the line.</param>
    /// <param name="random">The random numbers (the recipe's seed).</param>
    /// <param name="afterAlong">Optional: may add corners after each along piece (fjords); null for none.</param>
    /// <returns>Corners from (0, 0) to (length, 0).</returns>
    public static List<LocalStep> Square(double length, Func<double, SquareRules> rulesAt, SeededRandom random,
        Func<double, double, SquareRules, List<LocalStep>?>? afterAlong)
    {
        ArgumentNullException.ThrowIfNull(rulesAt);
        ArgumentNullException.ThrowIfNull(random);
        List<LocalStep> steps = new List<LocalStep> { new LocalStep(0, 0) };
        double s = 0;
        double d = 0;
        for (int guard = 0; guard < 100000; guard++)
        {
            SquareRules rules = rulesAt(s);

            // 1. Along: roughly following the line, tilted a little.
            double pieceLength = rules.PieceLength * random.NextBetween(0.4, 1.6);
            if (s + pieceLength > length - (0.5 * rules.PieceLength))
            {
                break;
            }

            double tilt = random.NextBetween(-rules.CornerVariety, rules.CornerVariety) * 0.3 * Degree;
            s += pieceLength * PlainMath.Cosine(tilt);
            d += pieceLength * PlainMath.Sine(tilt);
            steps.Add(new LocalStep(s, d));

            List<LocalStep>? extra = afterAlong == null ? null : afterAlong(s, d, rules);
            if (extra != null && extra.Count > 0)
            {
                steps.AddRange(extra);
                s = extra[extra.Count - 1].Along;
                d = extra[extra.Count - 1].Side;
            }

            // 2. Across: turn about 90 degrees toward one side; the leash
            //    makes the side back toward the line likelier the further out we are.
            double leash = Math.Max(rules.MaxDistance * EndFade(s, length, rules.PieceLength), 0.01);
            double goBack = PlainMath.Clamp(0.5 + (0.5 * d / leash), 0.05, 0.95);
            double sign = random.NextDouble() < goBack ? -1 : 1;
            double target = PlainMath.Clamp(sign * leash * random.NextBetween(0.15, 1.0), -leash, leash);
            double change = target - d;
            if (Math.Abs(change) < 0.05 * rules.MaxDistance)
            {
                continue;
            }

            double angle = 90 + random.NextBetween(-rules.CornerVariety, rules.CornerVariety);
            if (random.NextDouble() < rules.AcuteShare)
            {
                angle = 90 + random.NextBetween(rules.AcuteFrom, rules.AcuteTo);
            }

            // Over 90 degrees the across piece goes a little backward: an
            // acute corner. It may never undo more than 70 % of the along
            // piece, so the walk always moves on.
            double backward = Math.Abs(change) * PlainMath.Cosine(angle * Degree) / PlainMath.Sine(angle * Degree);
            s += Math.Max(backward, -0.7 * pieceLength);
            d += change;
            steps.Add(new LocalStep(s, d));
        }

        if (Math.Abs(d) > 1e-9)
        {
            steps.Add(new LocalStep(s, 0));
        }

        steps.Add(new LocalStep(length, 0));
        return steps;
    }

    /// <summary>A Smooth walk: pieces that turn by at most WidestTurn degrees each time.</summary>
    /// <param name="length">Length of the line followed, km.</param>
    /// <param name="layer">The layer's settings (PieceLength, MaxDistance, CornerVariety, WidestTurn).</param>
    /// <param name="maxDistance">The leash (MaxDistance already scaled by the roughness).</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>Corners from (0, 0) to (length, 0).</returns>
    public static List<LocalStep> Smooth(double length, LayerSettings layer, double maxDistance, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(random);
        List<LocalStep> steps = new List<LocalStep> { new LocalStep(0, 0) };
        double s = 0;
        double d = 0;
        double heading = 0;
        for (int guard = 0; guard < 100000; guard++)
        {
            double pieceLength = layer.PieceLength * random.NextBetween(0.5, 1.5);
            if (s + pieceLength > length - (0.5 * layer.PieceLength))
            {
                break;
            }

            double leash = Math.Max(maxDistance * EndFade(s, length, layer.PieceLength), 0.01);
            double pull = -ArcTangentDegrees(d / (2 * leash));
            double wanted = (pull * 0.8) + random.NextBetween(-layer.CornerVariety, layer.CornerVariety);
            wanted = PlainMath.Clamp(wanted, heading - layer.WidestTurn, heading + layer.WidestTurn);
            heading = PlainMath.Clamp(wanted, -60, 60);
            s += pieceLength * PlainMath.Cosine(heading * Degree);
            d += pieceLength * PlainMath.Sine(heading * Degree);
            steps.Add(new LocalStep(s, d));
        }

        steps.Add(new LocalStep(length, 0));
        return steps;
    }

    /// <summary>A FewTurns walk: one turn every PieceLength km (none if the line is shorter).</summary>
    /// <param name="length">Length of the line followed, km.</param>
    /// <param name="layer">The layer's settings (PieceLength = km between turns).</param>
    /// <param name="maxDistance">How far a turn may be from the line (already scaled by the roughness).</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>Corners from (0, 0) to (length, 0).</returns>
    public static List<LocalStep> FewTurns(double length, LayerSettings layer, double maxDistance, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(random);
        int turns = (int)Math.Floor(length / layer.PieceLength);
        double spacing = length / (turns + 1);
        List<LocalStep> steps = new List<LocalStep> { new LocalStep(0, 0) };
        for (int k = 1; k <= turns; k++)
        {
            double along = (spacing * k) + (random.NextBetween(-0.2, 0.2) * spacing);
            steps.Add(new LocalStep(along, random.NextBetween(-1, 1) * maxDistance));
        }

        steps.Add(new LocalStep(length, 0));
        return steps;
    }

    // 0 at both ends of the line, 1 once 1.5 pieces away from them.
    private static double EndFade(double s, double length, double pieceLength)
    {
        return PlainMath.Clamp(Math.Min(s, length - s) / (1.5 * pieceLength), 0, 1);
    }

    // Arc tangent in degrees, from a plain formula accurate to about 0.3
    // degree (Abramowitz and Stegun style rational approximation): enough to
    // steer a smooth walk, and identical on every computer.
    private static double ArcTangentDegrees(double x)
    {
        double radians;
        if (Math.Abs(x) <= 1)
        {
            radians = x / (1 + (0.28 * x * x));
        }
        else
        {
            radians = (x > 0 ? PlainMath.Pi / 2 : -PlainMath.Pi / 2) - (x / ((x * x) + 0.28));
        }

        return radians / Degree;
    }
}
