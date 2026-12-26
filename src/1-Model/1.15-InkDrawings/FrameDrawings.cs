// FrameDrawings.cs
//
// WHAT: the frame round the map, in three styles.
//
// OBSERVED: Speed's and Homann's maps have thin lines with, between them, a
// band of dark and light parts (degrees of longitude and latitude).
// Dutch wall maps of the 1600s have wide bands of ornament with a flower in
// each corner.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws the map's frame (see the file header).</summary>
public static class FrameDrawings
{
    /// <summary>How much room a frame takes outside its inner box, compared with a mountain.</summary>
    /// <param name="choice">The style.</param>
    /// <returns>The room; 0 without a frame.</returns>
    public static double RoomOf(FrameChoice choice)
    {
        return choice switch
        {
            FrameChoice.None => 0,
            FrameChoice.Ornate => 0.95,
            _ => 0.32,
        };
    }

    /// <summary>The frame, drawn outside a box.</summary>
    /// <param name="choice">The style.</param>
    /// <param name="inner">The box inside the frame.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The strokes, in map units; none for <see cref="FrameChoice.None"/>.</returns>
    public static List<InkStroke> Of(FrameChoice choice, BoundingBox inner, double mountainSize)
    {
        List<InkStroke> strokes = new List<InkStroke>();
        double thin = mountainSize * 0.014;
        switch (choice)
        {
            case FrameChoice.Plain:
                AddBox(strokes, inner, thin);
                AddBox(strokes, inner.Grow(mountainSize * 0.1), mountainSize * 0.055);
                AddBox(strokes, inner.Grow(mountainSize * 0.2), thin);
                break;
            case FrameChoice.Degrees:
                AddDegrees(strokes, inner, mountainSize);
                AddBox(strokes, inner.Grow(mountainSize * 0.18), thin);
                AddBox(strokes, inner.Grow(mountainSize * 0.27), mountainSize * 0.055);
                break;
            case FrameChoice.Ornate:
                AddDegrees(strokes, inner, mountainSize);
                AddLeaves(strokes, inner.Grow(mountainSize * 0.47), mountainSize);
                AddBox(strokes, inner.Grow(mountainSize * 0.19), thin);
                AddBox(strokes, inner.Grow(mountainSize * 0.75), thin);
                AddBox(strokes, inner.Grow(mountainSize * 0.86), mountainSize * 0.075);
                break;
            default:
                break;
        }

        return strokes;
    }

    // A band of dark and light parts between two lines.
    private static void AddDegrees(List<InkStroke> strokes, BoundingBox inner, double mountainSize)
    {
        double band = mountainSize * 0.1;
        double width = inner.MaxX - inner.MinX;
        double height = inner.MaxY - inner.MinY;
        // Limited, for a drawing very far from the land makes a huge frame.
        int across = Math.Clamp((2 * (int)Math.Min(1e6, width / (mountainSize * 2.4))) + 1, 3, 401);
        int down = Math.Clamp((2 * (int)Math.Min(1e6, height / (mountainSize * 2.4))) + 1, 3, 401);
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

        AddBox(strokes, inner, mountainSize * 0.016);
        AddBox(strokes, inner.Grow(band), mountainSize * 0.016);
    }

    // A winding stem with leaves on the four sides, and a flower in each corner.
    private static void AddLeaves(List<InkStroke> strokes, BoundingBox middle, double mountainSize)
    {
        double corner = mountainSize * 0.3;
        AddStem(strokes, new Position(middle.MinX + corner, middle.MinY), 1, 0, middle.MaxX - middle.MinX - (2 * corner), mountainSize);
        AddStem(strokes, new Position(middle.MinX + corner, middle.MaxY), 1, 0, middle.MaxX - middle.MinX - (2 * corner), mountainSize);
        AddStem(strokes, new Position(middle.MinX, middle.MinY + corner), 0, 1, middle.MaxY - middle.MinY - (2 * corner), mountainSize);
        AddStem(strokes, new Position(middle.MaxX, middle.MinY + corner), 0, 1, middle.MaxY - middle.MinY - (2 * corner), mountainSize);
        foreach (double x in new[] { middle.MinX, middle.MaxX })
        {
            foreach (double y in new[] { middle.MinY, middle.MaxY })
            {
                AddFlower(strokes, x, y, mountainSize * 0.21, mountainSize);
            }
        }
    }

    // One side: (dx, dy) is its direction, one of them 0 and the other 1.
    private static void AddStem(List<InkStroke> strokes, Position start, double dx, double dy, double length, double mountainSize)
    {
        if (length <= 0)
        {
            return;
        }

        // A whole number of waves, so that each side ends as it begins.
        int waves = (int)Math.Clamp(Math.Round(length / (mountainSize * 1.1)), 1, 400);
        double wave = length / waves;
        double swing = mountainSize * 0.1;
        Position At(double along, double aside)
        {
            return new Position(start.X + (dx * along) - (dy * aside), start.Y + (dy * along) + (dx * aside));
        }

        List<Position> stem = new List<Position>();
        for (int i = 0; i <= waves * 12; i++)
        {
            stem.Add(At(wave * i / 12, swing * Math.Sin(2 * Math.PI * i / 12)));
        }

        strokes.Add(new InkStroke(stem, mountainSize * 0.016, InkTone.None, false));
        for (int half = 0; half < waves * 2; half++)
        {
            // Two leaves and a berry in the hollow of each half wave.
            double side = half % 2 == 0 ? -1 : 1;
            double middle = wave * (half + 0.5) / 2;
            for (int leaf = -1; leaf <= 1; leaf += 2)
            {
                double root = middle + (leaf * wave * 0.03);
                double tip = middle + (leaf * wave * 0.17);
                strokes.Add(new InkStroke(InkPen.Smooth(new List<Position>
                {
                    At(root, -side * swing * 0.6),
                    At((root * 0.45) + (tip * 0.55), side * swing * 0.35),
                    At(tip, side * swing * 1.55),
                    At((root * 0.75) + (tip * 0.25), side * swing * 0.9),
                }, true), mountainSize * 0.011, InkTone.Foliage, true));
            }

            strokes.Add(Circle(At(middle, side * swing * 1.2), mountainSize * 0.032, InkTone.Roof, mountainSize * 0.011));
        }
    }

    private static void AddFlower(List<InkStroke> strokes, double x, double y, double radius, double mountainSize)
    {
        for (int petal = 0; petal < 8; petal++)
        {
            double angle = 2 * Math.PI * petal / 8;
            double ux = Math.Cos(angle);
            double uy = Math.Sin(angle);
            double wide = radius * 0.3;
            strokes.Add(new InkStroke(InkPen.Smooth(new List<Position>
            {
                new Position(x, y),
                new Position(x + (ux * radius * 0.6) - (uy * wide), y + (uy * radius * 0.6) + (ux * wide)),
                new Position(x + (ux * radius), y + (uy * radius)),
                new Position(x + (ux * radius * 0.6) + (uy * wide), y + (uy * radius * 0.6) - (ux * wide)),
            }, true), mountainSize * 0.011, petal % 2 == 0 ? InkTone.Roof : InkTone.Gold, true));
        }

        strokes.Add(Circle(new Position(x, y), radius * 0.28, InkTone.Gold, mountainSize * 0.011));
    }

    private static InkStroke Circle(Position centre, double radius, InkTone fill, double width)
    {
        List<Position> points = new List<Position>();
        for (int i = 0; i < 16; i++)
        {
            double angle = 2 * Math.PI * i / 16;
            points.Add(new Position(centre.X + (radius * Math.Cos(angle)), centre.Y + (radius * Math.Sin(angle))));
        }

        return new InkStroke(points, width, fill, true);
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

    private static void AddBar(List<InkStroke> strokes, double left, double top, double right, double bottom)
    {
        strokes.Add(new InkStroke(new List<Position>
        {
            new Position(left, top), new Position(right, top), new Position(right, bottom), new Position(left, bottom),
        }, 0, InkTone.Ink, true));
    }
}
