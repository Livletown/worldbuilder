// FjordChannel.cs
//
// WHAT: the fjord rule of the walk styles (step 6c). After each "along"
// piece of the big layer, if the coast is far enough out to sea, it may
// turn into the land and come back out: a fjord.
//
// WHY THIS SHAPE (project owner, 5 December 2026): a fjord is not an object stuck
// onto a smooth coast; it is "one very acute angle on one side only, when
// the new line is getting far enough from the original route". Later
// marks: fjords must bend ("they look like hedgehog spines"), and get no
// small noise. So a fjord is a channel whose centre line goes inland in 4
// pieces, each turning by up to Bend degrees, and which narrows to a point.
//
// Sides: the sea is on the LEFT of the line as drawn (Side < 0), the land
// on the RIGHT (Side > 0), as in every coast style of this app.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Builds fjords for a Square big layer (see the file header).</summary>
public sealed class FjordChannel
{
    private const int Pieces = 4;
    private readonly FjordSettings settings;
    private readonly SeededRandom random;
    private readonly double lineLength;

    /// <summary>Creates the fjord rule.</summary>
    /// <param name="settings">The fjord settings.</param>
    /// <param name="random">Random numbers of their own (a separate stream of the recipe's seed).</param>
    /// <param name="lineLength">Length of the line followed, km (no fjord may end past it).</param>
    public FjordChannel(FjordSettings settings, SeededRandom random, double lineLength)
    {
        this.lineLength = lineLength;
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        this.settings = settings;
        this.random = random;
    }

    /// <summary>
    /// Called after each along piece. Returns the fjord's corners (all marked
    /// InFjord), ending back at the coast one mouth-width further on, or null.
    /// </summary>
    /// <param name="s">Where the along piece ended, km along the line.</param>
    /// <param name="d">Its sideways position (negative = out to sea).</param>
    /// <param name="rules">The big layer's rules there (its MaxDistance sets the fjord length).</param>
    /// <returns>The corners, or null for no fjord here.</returns>
    public List<LocalStep>? TryAfterAlong(double s, double d, SquareRules rules)
    {
        double outToSea = -d;
        if (outToSea < settings.StartsFrom * rules.MaxDistance || random.NextDouble() >= settings.Chance)
        {
            return null;
        }

        double depth = outToSea + (rules.MaxDistance * settings.Length * random.NextBetween(0.5, 1.5));
        double width = settings.MouthWidth * random.NextBetween(0.6, 1.4);
        if (s + width > lineLength - rules.PieceLength)
        {
            // Too close to the end: the fjord would end past the line.
            return null;
        }

        // 1. The centre line: from the middle of the mouth, toward the land,
        //    turning a little at each joint. Heading 0 = straight inland;
        //    the direction is (sin h, cos h) in (along, side) terms.
        double[] centreAlong = new double[Pieces + 1];
        double[] centreSide = new double[Pieces + 1];
        double[] headings = new double[Pieces];
        centreAlong[0] = s + (width / 2);
        centreSide[0] = d;
        double heading = random.NextBetween(-0.3, 0.3) * settings.Bend;
        for (int k = 0; k < Pieces; k++)
        {
            headings[k] = heading;
            double pieceLength = depth / Pieces * random.NextBetween(0.7, 1.3);
            centreAlong[k + 1] = centreAlong[k] + (pieceLength * PlainMath.Sine(heading * LayerWalks.Degree));
            centreSide[k + 1] = centreSide[k] + (pieceLength * PlainMath.Cosine(heading * LayerWalks.Degree));
            heading = PlainMath.Clamp(heading + random.NextBetween(-settings.Bend, settings.Bend), -75, 75);
        }

        // 2. The two banks: at each joint, half the width to each side,
        //    narrowing toward the tip. (Halfway between a straight and a
        //    square-root narrowing: the fjord stays wide a little longer.)
        List<LocalStep> entryBank = new List<LocalStep>();
        List<LocalStep> exitBank = new List<LocalStep>();
        for (int k = 1; k < Pieces; k++)
        {
            double h = (headings[k - 1] + headings[k]) / 2 * LayerWalks.Degree;
            double left = 1 - ((double)k / Pieces);
            double half = width / 2 * (left + Math.Sqrt(left)) / 2;

            // (-cos h, sin h) points from the centre line to the mouth's entry side.
            double towardEntryAlong = -PlainMath.Cosine(h);
            double towardEntrySide = PlainMath.Sine(h);
            entryBank.Add(new LocalStep(centreAlong[k] + (towardEntryAlong * half), centreSide[k] + (towardEntrySide * half), true));
            exitBank.Insert(0, new LocalStep(centreAlong[k] - (towardEntryAlong * half), centreSide[k] - (towardEntrySide * half), true));
        }

        List<LocalStep> corners = new List<LocalStep>(entryBank);
        corners.Add(new LocalStep(centreAlong[Pieces], centreSide[Pieces], true));
        corners.AddRange(exitBank);
        corners.Add(new LocalStep(s + width, d, true));
        return corners;
    }
}
