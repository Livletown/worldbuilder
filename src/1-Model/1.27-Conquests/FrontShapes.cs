// FrontShapes.cs
//
// WHAT: the outlines of arrows, and of the teeth along a front (small
// triangles that point where the attacker goes, as on maps of the world wars).
// Positions in, positions out: the screen and the SVG export give theirs in
// pixels, so that widths stay the same at every zoom.
//
// THE ARROW follows a quadratic Bezier curve (three points; the usual formula,
// for example in "A Primer on Bezier Curves" by M. Kamermans, section 2). It
// grows from a thin tail to its neck, then opens into a head.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Conquests;

/// <summary>Outlines of arrows and teeth (see the file header).</summary>
public static class FrontShapes
{
    // How many pieces the body of an arrow is made of.
    private const int BodyPieces = 14;

    /// <summary>The outline of an arrow, a closed shape.</summary>
    /// <param name="start">Its tail.</param>
    /// <param name="bend">The point that bends it.</param>
    /// <param name="tip">Its tip.</param>
    /// <param name="width">The width of the body at its neck; the tail has a third of it, the head twice.</param>
    /// <returns>The corners in order; empty when the tail and the tip are at the same place.</returns>
    public static IReadOnlyList<Position> ArrowOutline(Position start, Position bend, Position tip, double width)
    {
        double length = SegmentMath.Distance(start, bend) + SegmentMath.Distance(bend, tip);
        if (length < 1e-9)
        {
            return Array.Empty<Position>();
        }

        // The head takes 1.6 widths, but never more than half of a short arrow.
        double neck = 1 - Math.Min(0.5, 1.6 * width / length);
        List<Position> left = new List<Position>();
        List<Position> right = new List<Position>();
        for (int i = 0; i <= BodyPieces; i++)
        {
            double t = neck * i / BodyPieces;
            double half = width * (0.17 + (0.33 * i / BodyPieces));
            AddBothSides(left, right, start, bend, tip, t, half);
        }

        AddBothSides(left, right, start, bend, tip, neck, width);
        left.Add(tip);
        right.Reverse();
        left.AddRange(right);
        return left;
    }

    /// <summary>The teeth along a line, at equal distances, all on the same side.</summary>
    /// <param name="line">The line.</param>
    /// <param name="onLeft">True for teeth on its left, as ProvinceMap.ProvinceOnLeftOf means it; false for its right.</param>
    /// <param name="size">The width of a tooth along the line, and its height.</param>
    /// <param name="spacing">The distance from one tooth to the next.</param>
    /// <returns>One triangle per tooth; empty for a line shorter than a tooth.</returns>
    public static IReadOnlyList<IReadOnlyList<Position>> Teeth(IReadOnlyList<Position> line, bool onLeft, double size, double spacing)
    {
        ArgumentNullException.ThrowIfNull(line);
        List<IReadOnlyList<Position>> teeth = new List<IReadOnlyList<Position>>();
        double total = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            total += SegmentMath.Distance(line[i], line[i + 1]);
        }

        if (total < size)
        {
            return teeth;
        }

        // As many as fit, spread so that both ends keep the same margin.
        int count = Math.Max(1, (int)(total / spacing));
        for (int i = 0; i < count; i++)
        {
            double middle = total * (i + 0.5) / count;
            Position a = PlaceAt(line, middle - (size / 2));
            Position b = PlaceAt(line, middle + (size / 2));
            double width = SegmentMath.Distance(a, b);
            if (width < size * 0.4)
            {
                continue;  // the line turns back on itself here: a tooth would look torn
            }

            // "Left" of the direction (x, y) is (-y, x), as for the provinces beside a border.
            double side = (onLeft ? size : -size) / width;
            Position top = new Position(((a.X + b.X) / 2) - (side * (b.Y - a.Y)), ((a.Y + b.Y) / 2) + (side * (b.X - a.X)));
            teeth.Add(new[] { a, top, b });
        }

        return teeth;
    }

    // The two edges of the arrow's body at a place of its curve.
    private static void AddBothSides(List<Position> left, List<Position> right, Position start, Position bend, Position tip, double t, double half)
    {
        double u = 1 - t;
        double x = (u * u * start.X) + (2 * u * t * bend.X) + (t * t * tip.X);
        double y = (u * u * start.Y) + (2 * u * t * bend.Y) + (t * t * tip.Y);

        // The direction of the curve there (its derivative, without the factor 2).
        double dx = (u * (bend.X - start.X)) + (t * (tip.X - bend.X));
        double dy = (u * (bend.Y - start.Y)) + (t * (tip.Y - bend.Y));
        double length = Math.Max(Math.Sqrt((dx * dx) + (dy * dy)), 1e-9);
        left.Add(new Position(x + (half * dy / length), y - (half * dx / length)));
        right.Add(new Position(x - (half * dy / length), y + (half * dx / length)));
    }

    // The position at a distance along a line.
    private static Position PlaceAt(IReadOnlyList<Position> line, double distance)
    {
        double left = Math.Max(0, distance);
        for (int i = 0; i + 1 < line.Count; i++)
        {
            double length = SegmentMath.Distance(line[i], line[i + 1]);
            if (left <= length && length > 0)
            {
                return SegmentMath.PointAt(line[i], line[i + 1], left / length);
            }

            left -= length;
        }

        return line[line.Count - 1];
    }
}
