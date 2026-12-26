// CoastDrawings.cs
//
// WHAT: the strokes in the sea along the coasts: level lines or short
// strokes out to sea. They are drawn on BOTH sides of the coast; the land,
// painted afterwards, hides the ones on its side.
//
// OBSERVED: on Speed's China (1626) and Homann's Mississipi (about 1720) the
// sea along every coast is filled with level lines, close together, whose
// ends are ragged. Delano Smith ("Signs on Printed Topographical Maps",
// 2007) describes short strokes at right angles to the coast on almost
// every map after the 1570s.
//
// HOW THE LEVEL LINES ARE FOUND: points are placed along the coast, each
// with a disc round it. A level line is drawn wherever it crosses a disc;
// overlapping pieces are joined.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws the sea along the coasts (see the file header).</summary>
public static class CoastDrawings
{
    // Sizes compared with the usual width of a mountain.
    private const double Reach = 0.5;
    private const double RowStep = 0.09;
    private const double LineWidth = 0.011;

    // Never more points than this along all the coasts: a very long coast gets fewer strokes, not a frozen app.
    private const double MostPoints = 200000;

    /// <summary>The width of the coastline itself, compared with a mountain.</summary>
    public const double CoastWidth = 0.032;

    /// <summary>Points placed evenly along the coastlines.</summary>
    /// <param name="rings">The closed coastlines (LandOutline.cs).</param>
    /// <param name="step">The distance between points.</param>
    /// <returns>The points, with the direction of the coast at each (one unit long).</returns>
    public static List<(Position Place, Position Along)> PointsAlong(IReadOnlyList<List<Position>> rings, double step)
    {
        ArgumentNullException.ThrowIfNull(rings);
        double total = 0;
        foreach (List<Position> ring in rings)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                total += SegmentMath.Distance(ring[i], ring[(i + 1) % ring.Count]);
            }
        }

        step = Math.Max(step, total / MostPoints);
        List<(Position Place, Position Along)> points = new List<(Position Place, Position Along)>();
        foreach (List<Position> ring in rings)
        {
            double untilNext = 0;
            for (int i = 0; i < ring.Count; i++)
            {
                Position a = ring[i];
                Position b = ring[(i + 1) % ring.Count];
                double length = SegmentMath.Distance(a, b);
                if (length <= 0)
                {
                    continue;
                }

                Position along = new Position((b.X - a.X) / length, (b.Y - a.Y) / length);
                double at = untilNext;
                while (at < length)
                {
                    points.Add((new Position(a.X + (along.X * at), a.Y + (along.Y * at)), along));
                    at += step;
                }

                untilNext = at - length;
            }
        }

        return points;
    }

    /// <summary>Level lines along the coasts.</summary>
    /// <param name="rings">The closed coastlines.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The strokes, in map units.</returns>
    public static List<InkStroke> LevelLines(IReadOnlyList<List<Position>> rings, double mountainSize)
    {
        double reach = Reach * mountainSize;
        double rowStep = RowStep * mountainSize;
        Dictionary<long, List<(double From, double To)>> pieces = new Dictionary<long, List<(double From, double To)>>();
        foreach ((Position place, Position _) in PointsAlong(rings, reach * 0.4))
        {
            long lastRow = (long)Math.Floor((place.Y + reach) / rowStep);
            for (long row = (long)Math.Ceiling((place.Y - reach) / rowStep); row <= lastRow; row++)
            {
                double dy = (row * rowStep) - place.Y;
                double half = Math.Sqrt(Math.Max(0, (reach * reach) - (dy * dy)));
                if (!pieces.TryGetValue(row, out List<(double From, double To)>? onRow))
                {
                    onRow = new List<(double From, double To)>();
                    pieces.Add(row, onRow);
                }

                onRow.Add((place.X - half, place.X + half));
            }
        }

        List<long> rows = new List<long>(pieces.Keys);
        rows.Sort();
        List<InkStroke> strokes = new List<InkStroke>();
        foreach (long row in rows)
        {
            SeededRandom random = new SeededRandom(7, unchecked((ulong)row));
            List<(double From, double To)> onRow = pieces[row];
            onRow.Sort((first, second) => first.From.CompareTo(second.From));
            double from = onRow[0].From;
            double to = onRow[0].To;
            for (int i = 1; i <= onRow.Count; i++)
            {
                if (i < onRow.Count && onRow[i].From <= to)
                {
                    to = Math.Max(to, onRow[i].To);
                    continue;
                }

                AddLevelLine(strokes, from, to, row * rowStep, reach, random, LineWidth * mountainSize);
                if (i < onRow.Count)
                {
                    from = onRow[i].From;
                    to = onRow[i].To;
                }
            }
        }

        return strokes;
    }

    /// <summary>Short strokes at right angles to the coasts.</summary>
    /// <param name="rings">The closed coastlines.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The strokes, in map units.</returns>
    public static List<InkStroke> ShortStrokes(IReadOnlyList<List<Position>> rings, double mountainSize)
    {
        SeededRandom random = new SeededRandom(11, 3);
        List<InkStroke> strokes = new List<InkStroke>();
        foreach ((Position place, Position along) in PointsAlong(rings, 0.055 * mountainSize))
        {
            double length = random.NextBetween(0.16, 0.3) * mountainSize;
            List<Position> points = new List<Position>
            {
                new Position(place.X - (along.Y * length), place.Y + (along.X * length)),
                new Position(place.X + (along.Y * length), place.Y - (along.X * length)),
            };
            strokes.Add(new InkStroke(points, LineWidth * mountainSize, InkTone.None, false));
        }

        return strokes;
    }

    /// <summary>
    /// How far from the coast each line of the "ripples" runs, compared with
    /// a mountain: each gap is a little wider than the one before. The
    /// painter draws them by tracing the coast with a very wide pen, then a
    /// slightly narrower one in the paper's colour.
    /// </summary>
    /// <returns>The distances, the furthest first.</returns>
    public static IReadOnlyList<double> RippleDistances()
    {
        return new[] { 0.62, 0.44, 0.3, 0.19, 0.1 };
    }

    // One level line with ragged ends.
    private static void AddLevelLine(List<InkStroke> strokes, double from, double to, double y, double reach, SeededRandom random, double width)
    {
        double start = from + (reach * random.NextBetween(0, 0.4));
        double end = to - (reach * random.NextBetween(0, 0.4));
        if (end > start)
        {
            strokes.Add(new InkStroke(new List<Position> { new Position(start, y), new Position(end, y) }, width, InkTone.None, false));
        }
    }
}
