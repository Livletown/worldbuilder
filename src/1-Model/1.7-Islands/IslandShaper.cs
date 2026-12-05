// IslandShaper.cs
//
// WHAT: makes the outline of one island: a closed ring of positions
// round a centre, before any terrain style adds its fine detail.
//
// HOW (a "star-shaped" blob):
//  1. Walk round the centre in equal angle steps (Points of them).
//  2. At each angle a, the distance to the coast is
//        r(a) = 1 + sum over k = 2..7 of  w(k) * cos(k * a + phase(k))
//     where each wave k has a random phase and a random strength w(k)
//     that gets smaller as k grows (bigger waves = big bays and capes,
//     smaller waves = smaller bumps). This is a short Fourier series, the
//     usual way to make smooth random closed curves (see for example
//     "Fourier descriptors" in shape analysis).
//  3. r(a) is kept above MinimumShare, so the ring never passes through
//     the centre. Each direction then meets the coast once: the ring can
//     never cross itself.
//  4. The ring is stretched along the chosen direction (Elongation) and
//     scaled to the wished size; a stretch keeps a star-shaped ring
//     star-shaped, so it still cannot cross itself.
//  5. The ring goes CLOCKWISE on screen: terrain styles put the land on
//     the RIGHT of a line as drawn (WalkSettings.cs in 1.2), and walking
//     clockwise keeps the inside of the island on the right.
//
// WHY plain arithmetic (PlainMath.Cosine, never Math.Cos): the same
// settings must give the same island on every computer (CLAUDE.md rule 7).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Islands;

/// <summary>Makes island outlines (see the file header).</summary>
public static class IslandShaper
{
    /// <summary>How many positions an outline has (the last one repeats the first).</summary>
    public const int Points = 96;

    // The coast never comes closer to the centre than this share of the mean distance.
    private const double MinimumShare = 0.3;

    // The waves used: 2 (an oval-ish dent) up to 7 (small bumps). Wave 1
    // would only move the island sideways, so it is left out.
    private const int FirstWave = 2;
    private const int LastWave = 7;

    /// <summary>Makes one closed outline, clockwise on screen.</summary>
    /// <param name="centre">The island's centre, in map units.</param>
    /// <param name="radius">The mean distance from the centre to the coast before the stretch, above 0.</param>
    /// <param name="settings">Irregularity, elongation and direction are used.</param>
    /// <param name="random">The random draw for this island.</param>
    /// <returns>
    /// <see cref="Points"/> + 1 positions; the last equals the first.
    /// Example: with irregularity 0 and elongation 0, a circle of the given radius.
    /// </returns>
    public static List<Position> Make(Position centre, double radius, IslandSettings settings, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        if (!(radius > 0))
        {
            throw new ArgumentException("The radius must be above 0.", nameof(radius));
        }

        double[] strengths = new double[LastWave + 1];
        double[] phases = new double[LastWave + 1];
        for (int wave = FirstWave; wave <= LastWave; wave++)
        {
            // Strength falls like 1 / wave: the first waves shape the island,
            // the later ones only roughen it. 0.35 at full irregularity gives
            // deep bays without too many thin necks (tried by eye).
            strengths[wave] = settings.Irregularity * 0.35 * random.NextBetween(0.4, 1.0) / (wave - 1);
            phases[wave] = random.NextBetween(0, 2 * PlainMath.Pi);
        }

        // The stretch: along the direction, longer by "along"; across it,
        // shorter by the same factor, so the area stays about the same.
        // Elongation 1 gives along = 2 and across = 0.5: four times longer than wide.
        double along = 1 + settings.Elongation;
        double across = 1 / along;
        double turn = settings.Direction * PlainMath.Pi / 180;
        double turnCos = PlainMath.Cosine(turn);
        double turnSin = PlainMath.Sine(turn);

        List<Position> outline = new List<Position>(Points + 1);
        for (int i = 0; i < Points; i++)
        {
            // Angles grow clockwise on screen, because y points down.
            double angle = 2 * PlainMath.Pi * i / Points;
            double share = 1;
            for (int wave = FirstWave; wave <= LastWave; wave++)
            {
                share += strengths[wave] * PlainMath.Cosine(wave * angle + phases[wave]);
            }

            share = Math.Max(share, MinimumShare);

            // The point on the unstretched blob, then stretched along the
            // x axis, then turned to the chosen direction.
            double x = radius * share * PlainMath.Cosine(angle) * along;
            double y = radius * share * PlainMath.Sine(angle) * across;
            outline.Add(new Position(
                centre.X + x * turnCos - y * turnSin,
                centre.Y + x * turnSin + y * turnCos));
        }

        outline.Add(outline[0]);
        return outline;
    }

    /// <summary>The largest distance from the centre to the outline: the radius of a circle that holds the whole island.</summary>
    /// <param name="centre">The centre used to make the outline.</param>
    /// <param name="outline">The outline.</param>
    /// <returns>A distance in map units. Example: a circle of radius 10 gives 10.</returns>
    public static double ReachOf(Position centre, IReadOnlyList<Position> outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        double reach = 0;
        foreach (Position point in outline)
        {
            reach = Math.Max(reach, SegmentMath.Distance(centre, point));
        }

        return reach;
    }
}
