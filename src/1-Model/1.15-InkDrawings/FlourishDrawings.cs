// FlourishDrawings.cs
//
// WHAT: more ornaments for the empty parts of a map: a ribbon for a name, a
// scroll for a text, an oval frame, the sun, the moon, and a wind that blows.
//
// OBSERVED: maps of the 1500s and 1600s put faces of winds at their edges
// (Waldseemueller, 1507), the sun and moon in the corners, and names of
// seas on ribbons.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws flourishes (see the file header).</summary>
internal static class FlourishDrawings
{
    /// <summary>A ribbon with folded ends.</summary>
    /// <param name="pen">The pen.</param>
    public static void Ribbon(InkPen pen)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            // The tail behind, with a notch, then the dark fold.
            pen.Shape(InkPen.Thin * 0.9, InkTone.Gold, side * 0.3, 0.075, side * 0.3, -0.045, side * 0.5, -0.03, side * 0.455, 0.03, side * 0.5, 0.09);
            pen.Shape(InkPen.Thin * 0.9, InkTone.Ink, side * 0.3, 0.045, side * 0.3, 0.075, side * 0.37, 0.05);
        }

        List<Position> band = new List<Position>();
        for (int i = 0; i <= 20; i++)
        {
            double x = -0.37 + (0.74 * i / 20);
            band.Add(new Position(x, -0.075 - (0.035 * Math.Cos(x * Math.PI / 0.74))));
        }

        for (int i = 20; i >= 0; i--)
        {
            double x = -0.37 + (0.74 * i / 20);
            band.Add(new Position(x, 0.05 - (0.035 * Math.Cos(x * Math.PI / 0.74))));
        }

        pen.Add(band, InkPen.Thin * 1.2, InkTone.Paper, true);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int stroke = 0; stroke < 4; stroke++)
            {
                double x = side * (0.355 - (stroke * 0.012));
                pen.Line(InkPen.Thin * 0.5, x, -0.065, x, -0.02 + (stroke * 0.012));
            }
        }
    }

    /// <summary>A sheet of parchment, rolled at the top and bottom.</summary>
    /// <param name="pen">The pen.</param>
    public static void Scroll(InkPen pen)
    {
        pen.Add(pen.Wobbly(0.006, -0.37, -0.36, 0.37, -0.36, 0.36, -0.15, 0.375, 0.1, 0.365, 0.36, -0.36, 0.36, -0.375, 0.12, -0.36, -0.1), InkPen.Thin * 1.1, InkTone.Paper, true);
        for (int side = -1; side <= 1; side += 2)
        {
            double y = side * 0.38;
            pen.Shape(InkPen.Thin * 1.1, InkTone.Gold, -0.42, y - 0.045, 0.42, y - 0.045, 0.42, y + 0.045, -0.42, y + 0.045);
            pen.Ellipse(InkPen.Thin, InkTone.Stone, -0.42, y, 0.022, 0.045);
            pen.Ellipse(InkPen.Thin, InkTone.Stone, 0.42, y, 0.022, 0.045);
            pen.Curve(InkPen.Thin * 0.7, 0.412, y, 0.42, y - 0.02, 0.43, y, 0.42, y + 0.02);
            pen.Line(InkPen.Thin * 0.6, -0.38, y + 0.025, 0.3, y + 0.025);
            pen.Line(InkPen.Thin * 0.6, -0.2, y + 0.012, 0.39, y + 0.012);
        }

        for (int stroke = 0; stroke < 14; stroke++)
        {
            double y = -0.3 + (stroke * 0.044);
            pen.Line(InkPen.Thin * 0.5, 0.3 + pen.Between(0, 0.03), y, 0.355, y + 0.008);
        }
    }

    /// <summary>An oval frame of leaves.</summary>
    /// <param name="pen">The pen.</param>
    public static void Wreath(InkPen pen)
    {
        pen.Ellipse(InkPen.Thin, InkTone.Paper, 0, 0, 0.41, 0.29);
        const int Leaves = 34;
        for (int i = 0; i < Leaves; i++)
        {
            // The leaves climb both sides, from the bottom to the top.
            double half = (i / 2) / (Leaves / 2.0);
            int side = i % 2 == 0 ? 1 : -1;
            double angle = (Math.PI / 2) - (side * half * Math.PI);
            double x = 0.43 * Math.Cos(angle);
            double y = 0.31 * Math.Sin(angle);
            double alongX = side * 0.43 * Math.Sin(angle);
            double alongY = -side * 0.31 * Math.Cos(angle);
            double length = Math.Sqrt((alongX * alongX) + (alongY * alongY));
            Leaf(pen, x, y, (alongX / length) + (0.5 * Math.Cos(angle)), (alongY / length) + (0.5 * Math.Sin(angle)));
            Leaf(pen, x, y, (alongX / length) - (0.5 * Math.Cos(angle)), (alongY / length) - (0.5 * Math.Sin(angle)));
        }

        pen.Shape(InkPen.Thin, InkTone.Roof, 0, 0.3, -0.08, 0.26, -0.08, 0.36);
        pen.Shape(InkPen.Thin, InkTone.Roof, 0, 0.3, 0.08, 0.26, 0.08, 0.36);
        pen.Shape(InkPen.Thin, InkTone.Roof, 0, 0.3, -0.06, 0.45, -0.02, 0.43, 0, 0.36, 0.02, 0.43, 0.06, 0.45);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, 0, 0.31, 0.022, 0.022);
    }

    /// <summary>The sun, with a face.</summary>
    /// <param name="pen">The pen.</param>
    public static void Sun(InkPen pen)
    {
        const int Rays = 16;
        for (int ray = 0; ray < Rays; ray++)
        {
            double angle = 2 * Math.PI * ray / Rays;
            double ux = Math.Cos(angle);
            double uy = Math.Sin(angle);
            if (ray % 2 == 0)
            {
                pen.Shape(InkPen.Thin, InkTone.Gold, (0.24 * ux) - (0.055 * uy), (0.24 * uy) + (0.055 * ux), 0.49 * ux, 0.49 * uy, (0.24 * ux) + (0.055 * uy), (0.24 * uy) - (0.055 * ux));
                pen.Line(InkPen.Thin * 0.6, 0.27 * ux, 0.27 * uy, 0.44 * ux, 0.44 * uy);
            }
            else
            {
                // A ray like a flame.
                pen.Blob(InkPen.Thin, InkTone.Roof, (0.24 * ux) - (0.045 * uy), (0.24 * uy) + (0.045 * ux), (0.33 * ux) - (0.05 * uy), (0.33 * uy) + (0.05 * ux),
                    0.44 * ux, 0.44 * uy, (0.33 * ux) + (0.01 * uy), (0.33 * uy) - (0.01 * ux), (0.24 * ux) + (0.045 * uy), (0.24 * uy) - (0.045 * ux));
            }
        }

        pen.Ellipse(InkPen.Thick * 0.8, InkTone.Gold, 0, 0, 0.25, 0.25);
        Face(pen, 0, 0, 0.25);
    }

    /// <summary>The moon: a crescent with a face, and stars.</summary>
    /// <param name="pen">The pen.</param>
    public static void Moon(InkPen pen)
    {
        pen.Add(Crescent(), InkPen.Thick * 0.8, InkTone.Gold, true);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.13, -0.1, 0.014, 0.014);
        pen.Curve(InkPen.Thin, -0.17, -0.14, -0.13, -0.16, -0.08, -0.14);
        pen.Curve(InkPen.Thin, -0.12, 0.13, -0.09, 0.14, -0.05, 0.115);
        for (int stroke = 0; stroke < 13; stroke++)
        {
            double angle = 2.2 + (stroke * 0.15);
            pen.Line(InkPen.Thin * 0.6, 0.41 * Math.Cos(angle), 0.41 * Math.Sin(angle), 0.33 * Math.Cos(angle + 0.05), 0.33 * Math.Sin(angle + 0.05));
        }

        Star(pen, 0.17, -0.13, 0.075);
        Star(pen, 0.3, 0.06, 0.05);
        Star(pen, 0.16, 0.19, 0.04);
    }

    /// <summary>A wind: a face in a cloud that blows to the right.</summary>
    /// <param name="pen">The pen.</param>
    public static void Wind(InkPen pen)
    {
        double[] cloud = { -0.4, 0.12, 0.15, -0.44, -0.04, 0.13, -0.36, -0.19, 0.14, -0.22, -0.24, 0.13, -0.3, 0.2, 0.13, -0.15, 0.22, 0.12 };
        for (int i = 0; i + 2 < cloud.Length; i += 3)
        {
            Puff(pen, cloud[i], cloud[i + 1], cloud[i + 2]);
        }

        // The head in profile: brow, nose, blowing lips, chin.
        pen.Blob(InkPen.Thick * 0.8, InkTone.Paper, -0.32, -0.02, -0.28, -0.18, -0.15, -0.21, -0.06, -0.15, -0.04, -0.08, 0.0, -0.03, -0.045, -0.005,
            0.01, 0.03, 0.015, 0.055, -0.04, 0.075, -0.05, 0.13, -0.13, 0.17, -0.26, 0.14);
        pen.Curve(InkPen.Thin, -0.13, 0.02, -0.17, 0.06, -0.14, 0.11, -0.08, 0.1);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.1, -0.08, 0.012, 0.012);
        pen.Curve(InkPen.Thin * 1.3, -0.14, -0.115, -0.1, -0.13, -0.065, -0.11);
        for (int curl = 0; curl < 5; curl++)
        {
            double y = -0.17 + (curl * 0.06);
            pen.Curve(InkPen.Thin, -0.17, y - 0.03, -0.24, y - 0.045, -0.28, y, -0.24, y + 0.03, -0.215, y);
        }

        // The breath.
        for (int breath = -3; breath <= 3; breath++)
        {
            double spread = breath * 0.045;
            double length = 0.42 - (Math.Abs(breath) * 0.03) + pen.Between(-0.03, 0.03);
            pen.Curve(InkPen.Thin * 0.9, 0.05, 0.045 + (spread * 0.12), 0.05 + (length * 0.5), 0.04 + (spread * 0.6), 0.05 + length, 0.04 + (spread * 1.5));
        }
    }

    // The shape of the moon: the outer circle, then a nearer, smaller one back.
    private static List<Position> Crescent()
    {
        List<Position> edge = new List<Position>();
        for (int i = 0; i <= 26; i++)
        {
            double angle = (0.32 * Math.PI) + (1.36 * Math.PI * i / 26);
            edge.Add(new Position(0.42 * Math.Cos(angle), 0.42 * Math.Sin(angle)));
        }

        // From the upper horn: forehead, nose, lips, chin, to the lower horn.
        double[] profile = { 0.09, -0.3, 0.0, -0.2, -0.045, -0.1, 0.01, 0.0, 0.04, 0.045, -0.02, 0.06, 0.005, 0.095, -0.03, 0.12, 0.0, 0.15, -0.015, 0.21, 0.09, 0.3 };
        for (int i = 0; i + 1 < profile.Length; i += 2)
        {
            edge.Add(new Position(profile[i], profile[i + 1]));
        }

        return edge;
    }

    private static void Face(InkPen pen, double x, double y, double radius)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            double eye = x + (side * radius * 0.36);
            pen.Curve(InkPen.Thin, eye - (radius * 0.17), y - (radius * 0.2), eye, y - (radius * 0.29), eye + (radius * 0.17), y - (radius * 0.2));
            pen.Curve(InkPen.Thin, eye - (radius * 0.17), y - (radius * 0.2), eye, y - (radius * 0.13), eye + (radius * 0.17), y - (radius * 0.2));
            pen.Ellipse(InkPen.Thin * 0.7, InkTone.Ink, eye, y - (radius * 0.21), radius * 0.055, radius * 0.055);
            pen.Curve(InkPen.Thin * 1.3, eye - (radius * 0.2), y - (radius * 0.4), eye, y - (radius * 0.5), eye + (radius * 0.2), y - (radius * 0.4));
        }

        pen.Curve(InkPen.Thin, x + (radius * 0.04), y - (radius * 0.2), x + (radius * 0.1), y + (radius * 0.18), x - (radius * 0.08), y + (radius * 0.2));
        pen.Curve(InkPen.Thin * 1.2, x - (radius * 0.24), y + (radius * 0.45), x, y + (radius * 0.52), x + (radius * 0.24), y + (radius * 0.45));
        pen.Curve(InkPen.Thin, x - (radius * 0.13), y + (radius * 0.6), x, y + (radius * 0.64), x + (radius * 0.13), y + (radius * 0.6));
        for (int stroke = 0; stroke < 7; stroke++)
        {
            double level = y - (radius * 0.35) + (stroke * radius * 0.15);
            double edge = Math.Sqrt(Math.Max(0, (radius * radius) - ((level - y) * (level - y))));
            pen.Line(InkPen.Thin * 0.6, x + (edge * 0.75), level, x + (edge * 0.95), level + 0.01);
        }
    }

    private static void Star(InkPen pen, double x, double y, double size)
    {
        double[] corners = new double[20];
        for (int i = 0; i < 10; i++)
        {
            double reach = i % 2 == 0 ? size : size * 0.42;
            double angle = (Math.PI * i / 5) - (Math.PI / 2);
            corners[2 * i] = x + (reach * Math.Cos(angle));
            corners[(2 * i) + 1] = y + (reach * Math.Sin(angle));
        }

        pen.Shape(InkPen.Thin * 0.9, InkTone.Gold, corners);
    }

    private static void Puff(InkPen pen, double x, double y, double radius)
    {
        pen.Ellipse(InkPen.Thin * 1.3, InkTone.Water, x, y, radius, radius * 0.85);
        pen.Curve(InkPen.Thin * 0.7, x + (radius * 0.2), y + (radius * 0.5), x + (radius * 0.55), y + (radius * 0.35), x + (radius * 0.7), y);
    }

    // A pointed leaf that leaves (x, y) in a direction.
    private static void Leaf(InkPen pen, double x, double y, double dx, double dy)
    {
        const double Length = 0.075;
        double tipX = x + (dx * Length);
        double tipY = y + (dy * Length);
        double midX = x + (dx * Length * 0.5);
        double midY = y + (dy * Length * 0.5);
        pen.Blob(InkPen.Thin * 0.7, InkTone.Foliage, x, y, midX - (dy * 0.018), midY + (dx * 0.018), tipX, tipY, midX + (dy * 0.018), midY - (dx * 0.018));
    }
}
