// ReliefDrawings.cs
//
// WHAT: hills, mountains, a group of peaks, a volcano and dunes, seen from
// the side as on maps before about 1750 (their history: C. Delano Smith,
// "Signs on Printed Topographical Maps, ca. 1470 - ca. 1640", in The
// History of Cartography, volume 3, chapter 21, 2007).
//
// HOW A HILL IS MADE: the outline from the left foot over the top to the
// right foot; a wash of colour inside; a ridge that winds from the top down
// to the middle of the foot; hatching between the ridge and the right side;
// and a few strokes on the ground at the right (InkPen.cs says where this
// was observed). There is no line along the foot, so hills blend together.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws hills and mountains (see the file header).</summary>
internal static class ReliefDrawings
{
    /// <summary>A rounded hill.</summary>
    /// <param name="pen">The pen.</param>
    public static void Hill(InkPen pen)
    {
        // A molehill: a dome, lit from the left, with shade only along its right side.
        double height = pen.Between(0.32, 0.44);
        double top = pen.Between(-0.08, 0.04);
        List<Position> left = pen.Wobbly(0.008,
            -0.52, 0.01, -0.45, -0.16 * height, -0.37, -0.48 * height, -0.26, -0.78 * height, top - 0.09, -0.96 * height, top, -height);
        List<Position> right = pen.Wobbly(0.008,
            top + 0.11, -0.96 * height, 0.25, -0.79 * height, 0.36, -0.5 * height, 0.45, -0.18 * height, 0.54, 0.01);
        List<Position> shadeEdge = pen.Wobbly(0.01,
            top, -height, top + 0.09, -0.8 * height, 0.16, -0.58 * height, 0.21, -0.36 * height, 0.24, -0.16 * height, 0.25, -0.03);
        Slope(pen, left, right, shadeEdge, true, 13);
        pen.Curve(InkPen.Thin, -0.27, -0.6 * height, -0.31, -0.42 * height, -0.32, -0.26 * height);
        pen.Curve(InkPen.Thin, -0.13, -0.72 * height, -0.17, -0.5 * height, -0.18, -0.36 * height);
    }

    /// <summary>A steep, rocky mountain.</summary>
    /// <param name="pen">The pen.</param>
    public static void Mountain(InkPen pen)
    {
        double height = pen.Between(0.56, 0.74);
        double top = pen.Between(-0.09, 0.07);
        List<Position> left = pen.Wobbly(0.012,
            -0.54, 0.01, -0.45, -0.1 * height, -0.38, -0.27 * height, -0.31, -0.32 * height, -0.24, -0.53 * height, -0.18, -0.57 * height,
            top - 0.09, -0.86 * height, top - 0.03, -0.95 * height, top, -height);
        List<Position> right = pen.Wobbly(0.012,
            top + 0.05, -0.94 * height, top + 0.1, -0.76 * height, top + 0.17, -0.7 * height, top + 0.22, -0.52 * height, 0.32, -0.43 * height,
            0.37, -0.25 * height, 0.45, -0.18 * height, 0.51, -0.05 * height, 0.58, 0.01);
        List<Position> ridge = pen.Wobbly(0.012,
            top, -height, top + 0.035, -0.84 * height, top - 0.02, -0.7 * height, top + 0.055, -0.52 * height,
            top, -0.38 * height, top + 0.08, -0.22 * height, top + 0.03, -0.05);
        Slope(pen, left, right, ridge, false, 30);

        // Folds on the lit side: short lines falling from the left edge, with a little shade.
        Fold(pen, -0.18, -0.55 * height, 0.34 * height);
        Fold(pen, -0.31, -0.31 * height, 0.2 * height);
        Fold(pen, top - 0.085, -0.83 * height, 0.26 * height);
    }

    /// <summary>A small range: two peaks behind, one in front.</summary>
    /// <param name="pen">The pen.</param>
    public static void Range(InkPen pen)
    {
        pen.MoveTo(0.2, -0.12, pen.Between(0.5, 0.58));
        Mountain(pen);
        pen.MoveTo(-0.2, -0.08, pen.Between(0.52, 0.62));
        Mountain(pen);
        pen.MoveTo(0.04, 0, pen.Between(0.46, 0.54));
        Mountain(pen);
        pen.MoveTo(0, 0, 1);
    }

    /// <summary>A volcano with its smoke.</summary>
    /// <param name="pen">The pen.</param>
    public static void Volcano(InkPen pen)
    {
        List<Position> left = pen.Wobbly(0.01, -0.5, 0, -0.33, -0.16, -0.2, -0.42, -0.11, -0.62);
        List<Position> right = pen.Wobbly(0.01, 0.11, -0.62, 0.2, -0.42, 0.33, -0.17, 0.52, 0.01);
        List<Position> ridge = pen.Wobbly(0.012, 0.02, -0.58, 0.05, -0.42, 0.0, -0.26, 0.07, -0.1, 0.03, -0.02);
        // Smoke first: the crater's edge covers its foot.
        pen.Blob(InkPen.Thin, InkTone.Paper, -0.05, -0.58, -0.09, -0.72, -0.18, -0.8, -0.13, -0.93, 0, -0.95, 0.06, -1.06,
            0.2, -1.05, 0.24, -0.93, 0.15, -0.87, 0.1, -0.76, 0.06, -0.58);
        pen.Curve(InkPen.Thin, -0.03, -0.72, 0.02, -0.8, -0.02, -0.87);
        pen.Curve(InkPen.Thin, 0.06, -0.86, 0.12, -0.92, 0.1, -0.98);
        Slope(pen, left, right, ridge, true, 24);
        pen.Ellipse(InkPen.Thin, InkTone.Roof, 0, -0.62, 0.11, 0.03);
        pen.Curve(InkPen.Thin, -0.07, -0.58, -0.12, -0.42, -0.1, -0.32);
        pen.Curve(InkPen.Thin, -0.2, -0.34, -0.26, -0.2, -0.24, -0.12);
    }

    /// <summary>Sand dunes: low crescents and dots.</summary>
    /// <param name="pen">The pen.</param>
    public static void Dunes(InkPen pen)
    {
        double[] places = { -0.22, -0.2, 0.2, -0.14, -0.04, 0 };
        for (int i = 0; i + 1 < places.Length; i += 2)
        {
            double x = places[i] + pen.Between(-0.03, 0.03);
            double y = places[i + 1];
            pen.Curve(InkPen.Thin * 1.4, x - 0.24, y, x - 0.1, y - 0.07, x + 0.04, y - 0.12, x + 0.13, y - 0.07, x + 0.26, y);
            pen.Curve(InkPen.Thin, x + 0.04, y - 0.12, x + 0.02, y - 0.06, x + 0.08, y - 0.01);
            for (int dot = 0; dot < 7; dot++)
            {
                double dotX = x + pen.Between(0.07, 0.2);
                double dotY = y - pen.Between(0, 0.05);
                pen.Line(InkPen.Thin, dotX, dotY, dotX + 0.008, dotY);
            }
        }
    }

    // The common parts of every slope: wash, hatching, ridge, outline, ground strokes.
    private static void Slope(InkPen pen, List<Position> left, List<Position> right, List<Position> ridge, bool rounded, int hatches)
    {
        List<Position> outline = new List<Position>(left);
        outline.AddRange(right);
        if (rounded)
        {
            outline = InkPen.Smooth(outline, false);
        }

        // The wash has a loose lower edge, as when a brush runs dry.
        List<Position> wash = new List<Position>(outline);
        for (int i = 0; i < 6; i++)
        {
            wash.Add(new Position(0.42 - (i * 0.165), pen.Between(0.005, 0.045)));
        }

        pen.Add(wash, 0, InkTone.Relief, true);

        // The shaded side starts at the top, which is the last point of "left".
        List<Position> side = new List<Position> { left[left.Count - 1] };
        side.AddRange(right);
        pen.Hatch(ridge, side, hatches, rounded ? 0.34 : 0.2, InkPen.Thin);
        if (!rounded)
        {
            pen.Add(ridge, InkPen.Thin, InkTone.None, false);
        }

        pen.Add(outline, InkPen.Thick, InkTone.None, false);
        for (int i = 0; i < 7; i++)
        {
            double x = 0.16 + (i * 0.065) + pen.Between(-0.015, 0.015);
            pen.Line(InkPen.Thin, x, 0.012, x + pen.Between(0.06, 0.1), pen.Between(0.045, 0.06));
        }
    }

    // A fold of rock: a crooked line going down, with three short strokes at its right.
    private static void Fold(InkPen pen, double x, double y, double length)
    {
        double shift = pen.Between(-0.015, 0.015);
        pen.Line(InkPen.Thin, x, y, x + 0.025 + shift, y + (length * 0.4), x - 0.01 + shift, y + (length * 0.65), x + 0.02, y + length);
        for (int i = 0; i < 4; i++)
        {
            double down = y + (length * (0.25 + (i * 0.2)));
            pen.Line(InkPen.Thin, x + 0.015, down, x + 0.05, down + 0.03);
        }
    }
}
