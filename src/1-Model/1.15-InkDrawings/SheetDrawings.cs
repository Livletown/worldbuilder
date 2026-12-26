// SheetDrawings.cs
//
// WHAT: what belongs to the sheet of paper rather than to a place: the frame
// round the map, the wind lines of the compass roses, and the waves or dots
// of the open sea.
//
// OBSERVED: Speed's and Homann's maps have a frame of thin lines with, in
// the middle, a band of dark and light parts (degrees of longitude and
// latitude). Sea charts of the 1300s to 1600s ("portolan charts") have
// wind lines leaving each compass rose in 32 directions.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws the frame, the wind lines and the open sea (see the file header).</summary>
public static class SheetDrawings
{
    /// <summary>The box inside the frame: the land and the drawings, with a margin.</summary>
    /// <param name="rings">The coastlines.</param>
    /// <param name="drawings">The drawings.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The box, or null when there is nothing on the map.</returns>
    public static BoundingBox? InnerBox(IReadOnlyList<List<Position>> rings, IReadOnlyList<Drawing> drawings, double mountainSize)
    {
        ArgumentNullException.ThrowIfNull(rings);
        ArgumentNullException.ThrowIfNull(drawings);
        BoundingBox? box = null;
        foreach (List<Position> ring in rings)
        {
            box = Join(box, BoundingBox.Around(ring).Grow(mountainSize));
        }

        foreach (Drawing drawing in drawings)
        {
            box = Join(box, drawing.Box.Grow(mountainSize * 0.4));
        }

        return box;
    }

    /// <summary>The frame, drawn outside a box.</summary>
    /// <param name="inner">The box inside the frame.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The strokes, in map units.</returns>
    public static List<InkStroke> Frame(BoundingBox inner, double mountainSize)
    {
        List<InkStroke> strokes = new List<InkStroke>();
        double band = mountainSize * 0.1;
        BoundingBox bandBox = inner.Grow(band);
        AddTicks(strokes, inner, band, mountainSize);
        AddBox(strokes, inner, mountainSize * 0.016);
        AddBox(strokes, bandBox, mountainSize * 0.016);
        AddBox(strokes, inner.Grow(band * 1.8), mountainSize * 0.012);
        AddBox(strokes, inner.Grow(band * 2.7), mountainSize * 0.055);
        return strokes;
    }

    /// <summary>How much room the frame takes outside its inner box, compared with a mountain.</summary>
    public const double FrameRoom = 0.32;

    /// <summary>The wind lines of every compass rose, cut at the frame.</summary>
    /// <param name="inner">The box inside the frame.</param>
    /// <param name="drawings">The drawings (only the compass roses are used).</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The strokes, in map units.</returns>
    public static List<InkStroke> WindLines(BoundingBox inner, IReadOnlyList<Drawing> drawings, double mountainSize)
    {
        ArgumentNullException.ThrowIfNull(drawings);
        List<InkStroke> strokes = new List<InkStroke>();
        foreach (Drawing drawing in drawings)
        {
            if (drawing is not DrawnSymbol compass || compass.Kind != "compass" || !inner.Contains(compass.Place))
            {
                continue;
            }

            for (int wind = 0; wind < 32; wind++)
            {
                double angle = 2 * Math.PI * wind / 32;
                double dx = Math.Cos(angle);
                double dy = Math.Sin(angle);
                double reach = Math.Min(ReachTo(compass.Place.X, dx, inner.MinX, inner.MaxX), ReachTo(compass.Place.Y, dy, inner.MinY, inner.MaxY));
                double start = compass.Size * 0.37;
                if (reach > start)
                {
                    // The eight main winds are a little thicker.
                    double width = mountainSize * (wind % 4 == 0 ? 0.013 : 0.007);
                    strokes.Add(new InkStroke(new List<Position>
                    {
                        new Position(compass.Place.X + (dx * start), compass.Place.Y + (dy * start)),
                        new Position(compass.Place.X + (dx * reach), compass.Place.Y + (dy * reach)),
                    }, width, InkTone.None, false));
                }
            }
        }

        return strokes;
    }

    /// <summary>Waves spread over the open sea, away from the coasts.</summary>
    /// <param name="inner">The box inside the frame.</param>
    /// <param name="rings">The coastlines.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The waves, as symbols (the land, painted afterwards, hides those behind it).</returns>
    public static IReadOnlyList<DrawnSymbol> Waves(BoundingBox inner, IReadOnlyList<List<Position>> rings, double mountainSize)
    {
        SymbolKind waves = SymbolKind.Find("waves")!;
        HashSet<(long, long)> nearCoast = new HashSet<(long, long)>();
        double cell = mountainSize * 0.6;
        foreach ((Position place, Position _) in CoastDrawings.PointsAlong(rings, cell * 0.8))
        {
            for (long column = -1; column <= 1; column++)
            {
                for (long row = -1; row <= 1; row++)
                {
                    nearCoast.Add(((long)Math.Floor(place.X / cell) + column, (long)Math.Floor(place.Y / cell) + row));
                }
            }
        }

        BoundingBox room = inner.Grow(-mountainSize * 0.45);
        SymbolScatter scatter = new SymbolScatter(new[] { waves }, mountainSize, 0.45, new Drawing[0], 23);
        scatter.Fill(room, place => room.Contains(place)
            && !nearCoast.Contains(((long)Math.Floor(place.X / cell), (long)Math.Floor(place.Y / cell))));
        return scatter.Placed;
    }

    /// <summary>Fine dots all over the sea.</summary>
    /// <param name="inner">The box inside the frame.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The dots, as very short strokes in map units.</returns>
    public static List<InkStroke> Dots(BoundingBox inner, double mountainSize)
    {
        // On a huge sheet the dots are spread out, so that there are never more than about 20,000.
        double area = (inner.MaxX - inner.MinX) * (inner.MaxY - inner.MinY);
        double step = Math.Max(mountainSize * 0.24, Math.Sqrt(area / 20000));
        List<InkStroke> strokes = new List<InkStroke>();
        SeededRandom random = new SeededRandom(5, 9);
        for (double y = inner.MinY + (step / 2); y < inner.MaxY; y += step)
        {
            for (double x = inner.MinX + (step / 2); x < inner.MaxX; x += step)
            {
                double dotX = x + random.NextBetween(-0.35 * step, 0.35 * step);
                double dotY = y + random.NextBetween(-0.35 * step, 0.35 * step);
                strokes.Add(new InkStroke(new List<Position> { new Position(dotX, dotY), new Position(dotX + (mountainSize * 0.01), dotY) },
                    mountainSize * 0.018, InkTone.None, false));
            }
        }

        return strokes;
    }

    // How far one can go from a place in one direction before leaving a range.
    private static double ReachTo(double from, double step, double low, double high)
    {
        if (Math.Abs(step) < 1e-9)
        {
            return double.MaxValue;
        }

        return ((step > 0 ? high : low) - from) / step;
    }

    private static void AddBox(List<InkStroke> strokes, BoundingBox box, double width)
    {
        strokes.Add(new InkStroke(new List<Position>
        {
            new Position(box.MinX, box.MinY),
            new Position(box.MaxX, box.MinY),
            new Position(box.MaxX, box.MaxY),
            new Position(box.MinX, box.MaxY),
        }, width, InkTone.None, true));
    }

    // The dark parts of the band, on the four sides.
    private static void AddTicks(List<InkStroke> strokes, BoundingBox inner, double band, double mountainSize)
    {
        double width = inner.MaxX - inner.MinX;
        double height = inner.MaxY - inner.MinY;
        int across = Math.Max(3, (2 * (int)(width / (mountainSize * 2.4))) + 1);
        int down = Math.Max(3, (2 * (int)(height / (mountainSize * 2.4))) + 1);
        for (int i = 0; i < across; i += 2)
        {
            double left = inner.MinX + (width * i / across);
            double right = inner.MinX + (width * (i + 1) / across);
            AddBar(strokes, left, inner.MinY - band, right, inner.MinY);
            AddBar(strokes, left, inner.MaxY, right, inner.MaxY + band);
        }

        for (int i = 0; i < down; i += 2)
        {
            double top = inner.MinY + (height * i / down);
            double bottom = inner.MinY + (height * (i + 1) / down);
            AddBar(strokes, inner.MinX - band, top, inner.MinX, bottom);
            AddBar(strokes, inner.MaxX, top, inner.MaxX + band, bottom);
        }
    }

    private static void AddBar(List<InkStroke> strokes, double left, double top, double right, double bottom)
    {
        strokes.Add(new InkStroke(new List<Position>
        {
            new Position(left, top), new Position(right, top), new Position(right, bottom), new Position(left, bottom),
        }, 0, InkTone.Ink, true));
    }

    private static BoundingBox Join(BoundingBox? first, BoundingBox second)
    {
        if (first == null)
        {
            return second;
        }

        BoundingBox box = first.Value;
        return new BoundingBox(Math.Min(box.MinX, second.MinX), Math.Min(box.MinY, second.MinY),
            Math.Max(box.MaxX, second.MaxX), Math.Max(box.MaxY, second.MaxY));
    }
}
