// OrnamentDrawings.cs
//
// WHAT: the ornaments of an old map: compass rose, north arrow, title frame
// (a "cartouche"), empty shield and scale bar. Unlike the other symbols
// they are centred on their point, because they stand on nothing.

using System;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws the ornaments (see the file header).</summary>
internal static class OrnamentDrawings
{
    /// <summary>A compass rose with 16 points; its north bears a lily.</summary>
    /// <param name="pen">The pen.</param>
    public static void CompassRose(InkPen pen)
    {
        pen.Ellipse(InkPen.Thin, InkTone.Paper, 0, 0, 0.36, 0.36);
        pen.Ellipse(InkPen.Thin * 0.7, InkTone.None, 0, 0, 0.335, 0.335);
        for (int mark = 0; mark < 32; mark++)
        {
            double angle = 2 * Math.PI * mark / 32;
            pen.Line(InkPen.Thin * 0.7, 0.335 * Math.Cos(angle), 0.335 * Math.Sin(angle), 0.36 * Math.Cos(angle), 0.36 * Math.Sin(angle));
        }

        // Three layers of points, the shortest first: the four main winds lie on top.
        Points(pen, 8, Math.PI / 8, 0.27, 0.05, InkTone.Stone);
        Points(pen, 4, Math.PI / 4, 0.35, 0.075, InkTone.Roof);
        Points(pen, 4, 0, 0.45, 0.085, InkTone.Ink);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, 0, 0, 0.05, 0.05);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, 0, 0, 0.012, 0.012);
        Lily(pen, 0, -0.44, 0.11);
        BuildingDrawings.Cross(pen, 0.485, 0.025, 0.055);
    }

    /// <summary>A simple north arrow: one long needle in a small circle.</summary>
    /// <param name="pen">The pen.</param>
    public static void NorthArrow(InkPen pen)
    {
        pen.Ellipse(InkPen.Thin * 1.5, InkTone.Paper, 0, 0.05, 0.2, 0.2);
        pen.Shape(InkPen.Thin, InkTone.Ink, 0, 0.42, -0.07, 0.05, 0, -0.42);
        pen.Shape(InkPen.Thin, InkTone.Paper, 0, 0.42, 0.07, 0.05, 0, -0.42);
        pen.Line(InkPen.Thin, -0.27, 0.05, -0.14, 0.05);
        pen.Line(InkPen.Thin, 0.14, 0.05, 0.27, 0.05);
        Lily(pen, 0, -0.41, 0.13);
    }

    /// <summary>A title frame: a panel with rolled leather edges ("strapwork"), garlands and a mask of leaves.</summary>
    /// <param name="pen">The pen.</param>
    public static void TitleFrame(InkPen pen)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            // Garland under the frame, from the side to the middle.
            for (int leaf = 0; leaf < 9; leaf++)
            {
                double part = leaf / 8.0;
                double x = side * (0.36 - (0.33 * part));
                double y = 0.23 + (0.075 * Math.Sin(part * Math.PI));
                pen.Ellipse(InkPen.Thin * 0.6, leaf % 3 == 1 ? InkTone.Roof : InkTone.Foliage, x, y, 0.022, 0.018);
            }

            // The rolled side: an outer strap, its curl above and below, and its shade.
            pen.Blob(InkPen.Thin, InkTone.Gold, side * 0.36, -0.27, side * 0.46, -0.3, side * 0.5, -0.23, side * 0.455, -0.17, side * 0.48, 0,
                side * 0.455, 0.15, side * 0.5, 0.21, side * 0.45, 0.27, side * 0.36, 0.24, side * 0.38, 0);
            Curl(pen, side * 0.45, -0.235, 0.034 * side);
            Curl(pen, side * 0.45, 0.21, 0.034 * side);
            for (int stroke = 0; stroke < 9; stroke++)
            {
                double y = -0.14 + (stroke * 0.034);
                pen.Line(InkPen.Thin * 0.55, side * 0.425, y, side * 0.462, y + 0.012);
            }
        }

        pen.Blob(InkPen.Thin, InkTone.Gold, -0.22, -0.24, -0.16, -0.31, -0.06, -0.33, 0, -0.38, 0.06, -0.33, 0.16, -0.31, 0.22, -0.24, 0, -0.2);
        pen.Shape(InkPen.Thin * 1.2, InkTone.Paper, -0.4, -0.2, -0.36, -0.25, 0.36, -0.25, 0.4, -0.2, 0.4, 0.17, 0.36, 0.22, -0.36, 0.22, -0.4, 0.17);
        pen.Shape(InkPen.Thin * 0.6, InkTone.None, -0.38, -0.19, -0.35, -0.23, 0.35, -0.23, 0.38, -0.19, 0.38, 0.16, 0.35, 0.2, -0.35, 0.2, -0.38, 0.16);
        for (int leaf = -2; leaf <= 2; leaf++)
        {
            // Five leaves standing on the top edge.
            double x = leaf * 0.045;
            double top = -0.36 + (0.022 * Math.Abs(leaf));
            pen.Blob(InkPen.Thin * 0.8, InkTone.Foliage, x - 0.018, -0.25, x - 0.026 + (leaf * 0.01), -0.31, x + (leaf * 0.022), top, x + 0.026 + (leaf * 0.01), -0.31, x + 0.018, -0.25);
            pen.Line(InkPen.Thin * 0.5, x, -0.255, x + (leaf * 0.014), top + 0.035);
        }

        pen.Ellipse(InkPen.Thin, InkTone.Roof, 0, 0.24, 0.028, 0.028);
    }

    /// <summary>An empty shield.</summary>
    /// <param name="pen">The pen.</param>
    public static void Shield(InkPen pen)
    {
        double[] edge = { -0.32, -0.38, 0.32, -0.38, 0.33, -0.05, 0.27, 0.17, 0.14, 0.33, 0, 0.42, -0.14, 0.33, -0.27, 0.17, -0.33, -0.05 };
        pen.Shape(InkPen.Thick * 1.2, InkTone.Gold, edge);
        double[] inner = new double[edge.Length];
        for (int i = 0; i < edge.Length; i++)
        {
            inner[i] = edge[i] * 0.88;
        }

        pen.Shape(InkPen.Thin, InkTone.Paper, inner);
        for (int i = 0; i < 9; i++)
        {
            double y = -0.26 + (i * 0.052);
            pen.Line(InkPen.Thin * 0.7, 0.2, y, 0.275, y - 0.02);
        }
    }

    /// <summary>A scale bar: a ruler of dark and light parts under an open pair of compasses.</summary>
    /// <param name="pen">The pen.</param>
    public static void ScaleBar(InkPen pen)
    {
        const int Parts = 8;
        for (int i = 0; i < Parts; i++)
        {
            double left = -0.48 + (0.96 * i / Parts);
            double right = -0.48 + (0.96 * (i + 1) / Parts);
            pen.Shape(InkPen.Thin * 0.6, i % 2 == 0 ? InkTone.Ink : InkTone.Paper, left, 0, left, -0.022, right, -0.022, right, 0);
            pen.Shape(InkPen.Thin * 0.6, i % 2 == 0 ? InkTone.Paper : InkTone.Ink, left, 0.022, left, 0, right, 0, right, 0.022);
        }

        pen.Shape(InkPen.Thin * 0.8, InkTone.None, -0.495, 0.037, -0.495, -0.037, 0.495, -0.037, 0.495, 0.037);
        pen.Shape(InkPen.Thin * 0.8, InkTone.Gold, -0.012, -0.3, -0.19, -0.045, 0.012, -0.265);
        pen.Shape(InkPen.Thin * 0.8, InkTone.Gold, 0.012, -0.3, 0.19, -0.045, -0.012, -0.265);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, 0, -0.3, 0.024, 0.024);
        pen.Curve(InkPen.Thin * 0.8, -0.105, -0.17, 0, -0.145, 0.105, -0.17);
    }

    // A ring of compass points, each half dark and half light, as if cut in relief.
    private static void Points(InkPen pen, int count, double firstAngle, double length, double waist, InkTone dark)
    {
        for (int i = 0; i < count; i++)
        {
            double angle = firstAngle + (2 * Math.PI * i / count) - (Math.PI / 2);
            double tipX = length * Math.Cos(angle);
            double tipY = length * Math.Sin(angle);
            double half = Math.PI / 4;
            pen.Shape(InkPen.Thin * 0.8, dark, 0, 0, waist * Math.Cos(angle + half), waist * Math.Sin(angle + half), tipX, tipY);
            pen.Shape(InkPen.Thin * 0.8, InkTone.Paper, 0, 0, waist * Math.Cos(angle - half), waist * Math.Sin(angle - half), tipX, tipY);
        }
    }

    // The lily that marks the north on sea charts since the 1500s; (x, y) is its foot.
    private static void Lily(InkPen pen, double x, double y, double height)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            pen.Blob(InkPen.Thin * 0.8, InkTone.Roof, x, y - (height * 0.2), x + (side * height * 0.25), y - (height * 0.55), x + (side * height * 0.48), y - (height * 0.6),
                x + (side * height * 0.5), y - (height * 0.3), x + (side * height * 0.36), y - (height * 0.36), x + (side * height * 0.2), y - (height * 0.15));
        }

        pen.Blob(InkPen.Thin * 0.8, InkTone.Roof, x, y, x - (height * 0.15), y - (height * 0.5), x, y - height, x + (height * 0.15), y - (height * 0.5));
        pen.Line(InkPen.Thin * 1.6, x - (height * 0.25), y - (height * 0.17), x + (height * 0.25), y - (height * 0.17));
    }

    // A small spiral: the rolled end of a strap. A negative size turns it the other way.
    private static void Curl(InkPen pen, double x, double y, double size)
    {
        pen.Curve(InkPen.Thin * 0.9, x + size, y, x, y - Math.Abs(size), x - size, y, x, y + (Math.Abs(size) * 0.7), x + (size * 0.4), y, x, y - (Math.Abs(size) * 0.3));
    }
}
