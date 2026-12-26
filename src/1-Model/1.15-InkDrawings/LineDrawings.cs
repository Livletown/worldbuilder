// LineDrawings.cs
//
// WHAT: the strokes of a drawn line (DrawnLine, 1.14): road, path, river,
// sea route, great wall, cliff, and the free line of the pen.
//
// UNITS: map units. Every width follows the line's Size (the usual width of a
// mountain when it was drawn), so lines and symbols keep their proportions.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws lines (see the file header).</summary>
public static class LineDrawings
{
    // Never more marks than this along one line (a tiny size on a very long line).
    private const double MostMarks = 5000;

    // The width of a pen line, compared with a mountain: a little more than an outline.
    private const double PenWidth = 0.03;

    /// <summary>The strokes of a line.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The strokes in map units; empty for a kind this app does not know.</returns>
    public static List<InkStroke> For(DrawnLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        List<InkStroke> strokes = new List<InkStroke>();
        if (line.Points.Count < 2)
        {
            return strokes;
        }

        double unit = line.Size;
        List<Position> smooth = InkPen.Smooth(line.Points, false);
        switch (line.Kind)
        {
            case "road":
                // Two thin lines side by side.
                AddLine(strokes, Beside(smooth, unit * 0.035), unit * 0.014);
                AddLine(strokes, Beside(smooth, -unit * 0.035), unit * 0.014);
                break;
            case "path":
                AddDashes(strokes, smooth, unit * 0.07, unit * 0.06, unit * 0.02);
                break;
            case "route":
                AddDashes(strokes, smooth, unit * 0.22, unit * 0.12, unit * 0.022);
                break;
            case "river":
                AddRiver(strokes, smooth, unit);
                break;
            case "wall":
                AddWall(strokes, smooth, unit);
                break;
            case "cliff":
                AddCliff(strokes, smooth, unit);
                break;
            case "pen":
                strokes.Add(PenStroke(line, unit * PenWidth));
                break;
            default:
                break;
        }

        return strokes;
    }

    // An open line, or a closed shape filled with its colour. A shape in ink
    // is filled with paper: solid ink would only be a blot.
    private static InkStroke PenStroke(DrawnLine line, double width)
    {
        InkTone tone = ToneOf(line.Colour);
        List<Position> curve = InkPen.Smooth(line.Points, line.Filled);
        if (!line.Filled)
        {
            return new InkStroke(curve, width, InkTone.None, false, tone);
        }

        InkTone fill = tone == InkTone.Ink ? InkTone.Paper : tone;
        return new InkStroke(curve, width, fill, true, tone);
    }

    /// <summary>What a pen colour is painted with.</summary>
    /// <param name="colour">The colour's ID (PenColour), or null; one this app does not know gives ink.</param>
    /// <returns>The tone.</returns>
    public static InkTone ToneOf(string? colour)
    {
        return colour switch
        {
            "red" => InkTone.Roof,
            "green" => InkTone.Foliage,
            "blue" => InkTone.Water,
            "gold" => InkTone.Gold,
            "brown" => InkTone.Stone,
            _ => InkTone.Ink,
        };
    }

    // A river: thin at its source (the first point), wider towards its mouth.
    private static void AddRiver(List<InkStroke> strokes, List<Position> line, double unit)
    {
        const int Parts = 8;
        for (int part = 0; part < Parts; part++)
        {
            int first = part * (line.Count - 1) / Parts;
            int last = (part + 1) * (line.Count - 1) / Parts;
            if (last > first)
            {
                AddLine(strokes, line.GetRange(first, last - first + 1), unit * (0.018 + (0.034 * part / Parts)));
            }
        }
    }

    // A great wall: a band of stone with teeth on its left side, as on Speed's China.
    private static void AddWall(List<InkStroke> strokes, List<Position> line, double unit)
    {
        List<Position> left = Beside(line, -unit * 0.05);
        List<Position> right = Beside(line, unit * 0.05);
        List<Position> band = new List<Position>(left);
        right.Reverse();
        band.AddRange(right);
        strokes.Add(new InkStroke(band, unit * 0.014, InkTone.Stone, true));
        foreach ((Position place, Position along) in PointsAt(line, unit * 0.13))
        {
            List<Position> tooth = new List<Position>
            {
                Off(place, along, -unit * 0.03, unit * 0.05),
                Off(place, along, -unit * 0.03, unit * 0.1),
                Off(place, along, unit * 0.03, unit * 0.1),
                Off(place, along, unit * 0.03, unit * 0.05),
            };
            strokes.Add(new InkStroke(tooth, unit * 0.011, InkTone.Stone, true));
        }

        foreach ((Position place, Position along) in PointsAt(line, unit * 1.3))
        {
            // A watch tower now and then.
            List<Position> tower = new List<Position>
            {
                Off(place, along, -unit * 0.08, -unit * 0.08),
                Off(place, along, -unit * 0.08, unit * 0.13),
                Off(place, along, unit * 0.08, unit * 0.13),
                Off(place, along, unit * 0.08, -unit * 0.08),
            };
            strokes.Add(new InkStroke(tower, unit * 0.016, InkTone.Roof, true));
        }
    }

    // A cliff: its edge, and strokes falling on its right side.
    private static void AddCliff(List<InkStroke> strokes, List<Position> line, double unit)
    {
        InkPen pen = new InkPen(line.Count, 5);
        foreach ((Position place, Position along) in PointsAt(line, unit * 0.05))
        {
            double length = unit * pen.Between(0.1, 0.24);
            AddLine(strokes, new List<Position> { place, Off(place, along, 0, -length) }, unit * 0.011);
        }

        AddLine(strokes, line, unit * 0.022);
    }

    private static void AddLine(List<InkStroke> strokes, List<Position> points, double width)
    {
        strokes.Add(new InkStroke(points, width, InkTone.None, false));
    }

    private static void AddDashes(List<InkStroke> strokes, List<Position> line, double dash, double gap, double width)
    {
        foreach ((Position place, Position along) in PointsAt(line, dash + gap))
        {
            AddLine(strokes, new List<Position> { place, new Position(place.X + (along.X * dash), place.Y + (along.Y * dash)) }, width);
        }
    }

    // A line running beside another one, at a distance (positive: on its right, seen along it on a map whose y goes down).
    private static List<Position> Beside(List<Position> line, double distance)
    {
        List<Position> beside = new List<Position>(line.Count);
        for (int i = 0; i < line.Count; i++)
        {
            Position before = line[Math.Max(0, i - 1)];
            Position after = line[Math.Min(line.Count - 1, i + 1)];
            double length = Math.Max(SegmentMath.Distance(before, after), 1e-12);
            Position along = new Position((after.X - before.X) / length, (after.Y - before.Y) / length);
            beside.Add(Off(line[i], along, 0, -distance));
        }

        return beside;
    }

    // A point moved along the line's direction, and to its left ("up" for a line going right).
    private static Position Off(Position place, Position along, double forward, double left)
    {
        return new Position(place.X + (along.X * forward) + (along.Y * left), place.Y + (along.Y * forward) - (along.X * left));
    }

    // Points every "step" along an open line, with the line's direction there.
    private static List<(Position Place, Position Along)> PointsAt(List<Position> line, double step)
    {
        double total = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            total += SegmentMath.Distance(line[i], line[i + 1]);
        }

        step = Math.Max(step, total / MostMarks);
        List<(Position Place, Position Along)> points = new List<(Position Place, Position Along)>();
        double at = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            double length = SegmentMath.Distance(line[i], line[i + 1]);
            if (length <= 0)
            {
                continue;
            }

            Position along = new Position((line[i + 1].X - line[i].X) / length, (line[i + 1].Y - line[i].Y) / length);
            while (at < length)
            {
                points.Add((new Position(line[i].X + (along.X * at), line[i].Y + (along.Y * at)), along));
                at += step;
            }

            at -= length;
        }

        return points;
    }
}
