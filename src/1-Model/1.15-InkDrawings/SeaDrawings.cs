// SeaDrawings.cs
//
// WHAT: what old mapmakers put on the open sea: waves, a great ship, a
// boat, a sea serpent, a whale, a whirlpool and rocks.
//
// OBSERVED (Speed's China of 1626): sails are swollen and hatched with short
// arcs along their right and lower edges; the hull is dark; ship and
// monster lie in a nest of curved strokes that fade away at both sides.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws ships, monsters and waves (see the file header).</summary>
internal static class SeaDrawings
{
    /// <summary>A few waves.</summary>
    /// <param name="pen">The pen.</param>
    public static void Waves(InkPen pen)
    {
        double[] places = { -0.2, -0.2, 0.17, -0.1, -0.1, 0.02 };
        for (int i = 0; i + 1 < places.Length; i += 2)
        {
            double x = places[i] + pen.Between(-0.04, 0.04);
            double y = places[i + 1];
            pen.Curve(InkPen.Thin * 1.4, x - 0.26, y, x - 0.14, y - 0.02, x - 0.05, y - 0.08, x + 0.03, y - 0.09, x + 0.07, y - 0.045, x + 0.04, y - 0.02);
            pen.Curve(InkPen.Thin, x + 0.05, y - 0.015, x + 0.14, y - 0.005, x + 0.24, y);
            pen.Curve(InkPen.Thin, x - 0.13, y + 0.01, x - 0.05, y - 0.035, x + 0.015, y - 0.05);
        }
    }

    /// <summary>A great ship under sail.</summary>
    /// <param name="pen">The pen.</param>
    public static void Ship(InkPen pen)
    {
        // Masts, from the front (left) to the back.
        double[] masts = { -0.24, -0.72, 0.0, -0.98, 0.23, -0.74 };
        pen.Line(InkPen.Thick, -0.33, -0.2, -0.53, -0.36);
        for (int i = 0; i + 1 < masts.Length; i += 2)
        {
            pen.Line(InkPen.Thick, masts[i], -0.16, masts[i], masts[i + 1]);
        }

        // Ropes.
        pen.Line(InkPen.Thin * 0.7, -0.52, -0.35, -0.24, -0.7);
        pen.Line(InkPen.Thin * 0.7, -0.24, -0.7, 0, -0.95);
        pen.Line(InkPen.Thin * 0.7, 0, -0.95, 0.23, -0.72);
        pen.Line(InkPen.Thin * 0.7, 0.23, -0.72, 0.42, -0.3);

        // The hull: high at the back, with a rail and planks.
        pen.Blob(InkPen.Thick, InkTone.Stone, -0.38, -0.21, -0.2, -0.17, 0.05, -0.16, 0.2, -0.21, 0.24, -0.31, 0.44, -0.33, 0.4, -0.12, 0.3, 0.02, -0.2, 0.03, -0.31, -0.06);
        pen.Curve(InkPen.Thin, -0.35, -0.13, -0.1, -0.1, 0.15, -0.11, 0.41, -0.22);
        pen.Curve(InkPen.Thin, -0.31, -0.07, -0.05, -0.05, 0.2, -0.055, 0.38, -0.12);
        for (int port = 0; port < 5; port++)
        {
            double x = -0.2 + (port * 0.1);
            pen.Shape(InkPen.Thin * 0.7, InkTone.Ink, x, -0.055, x, -0.09, x + 0.03, -0.09, x + 0.03, -0.055);
        }

        for (int stroke = 0; stroke < 8; stroke++)
        {
            double x = 0.06 + (stroke * 0.035);
            pen.Line(InkPen.Thin * 0.8, x, -0.03, x + 0.03, 0.02);
        }

        Sail(pen, -0.24, -0.25, 0.24, 0.2);
        Sail(pen, -0.24, -0.48, 0.18, 0.18);
        Sail(pen, 0.0, -0.27, 0.3, 0.27);
        Sail(pen, 0.0, -0.58, 0.23, 0.26);
        Sail(pen, 0.23, -0.37, 0.2, 0.2);
        Pennant(pen, 0, -0.98);
        Pennant(pen, -0.24, -0.72);
        Pennant(pen, 0.23, -0.74);
        Swell(pen, 0.07, 0.52);
    }

    /// <summary>A small boat with one sail.</summary>
    /// <param name="pen">The pen.</param>
    public static void Boat(InkPen pen)
    {
        pen.Line(InkPen.Thick, 0, -0.1, 0, -0.78);
        pen.Blob(InkPen.Thick, InkTone.Stone, -0.36, -0.17, -0.1, -0.11, 0.15, -0.11, 0.38, -0.2, 0.27, 0.01, -0.22, 0.01);
        pen.Curve(InkPen.Thin, -0.32, -0.1, 0, -0.06, 0.32, -0.12);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Paper, -0.02, -0.74, -0.3, -0.24, -0.16, -0.21, -0.02, -0.22);
        Sail(pen, 0.17, -0.2, 0.3, 0.46);
        Pennant(pen, 0, -0.78);
        Swell(pen, 0.05, 0.48);
    }

    /// <summary>A sea serpent: a head and three coils above the water.</summary>
    /// <param name="pen">The pen.</param>
    public static void Serpent(InkPen pen)
    {
        // The coils, from the tail (right) to the neck.
        Coil(pen, 0.31, 0.1, 0.2);
        Coil(pen, 0.08, 0.13, 0.3);
        pen.Curve(InkPen.Thick, 0.44, 0, 0.48, -0.12, 0.44, -0.2);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Foliage, 0.44, -0.18, 0.38, -0.28, 0.45, -0.25, 0.52, -0.3, 0.5, -0.2);
        pen.Blob(InkPen.Thick, InkTone.Foliage,
            -0.1, 0, -0.13, -0.22, -0.2, -0.38, -0.21, -0.5, -0.29, -0.58, -0.4, -0.53, -0.51, -0.47, -0.5, -0.42, -0.38, -0.43,
            -0.33, -0.38, -0.32, -0.2, -0.26, 0);

        // Jaw, eye, crest and scales.
        pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, -0.38, -0.43, -0.49, -0.35, -0.46, -0.32, -0.34, -0.38);
        pen.Line(InkPen.Thin, -0.47, -0.42, -0.455, -0.38);
        pen.Line(InkPen.Thin, -0.43, -0.42, -0.415, -0.38);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.33, -0.52, 0.014, 0.014);
        double[] crest = { -0.25, -0.57, -0.19, -0.47, -0.17, -0.36, -0.13, -0.25 };
        for (int i = 0; i + 1 < crest.Length; i += 2)
        {
            pen.Shape(InkPen.Thin, InkTone.Roof, crest[i], crest[i + 1], crest[i] + 0.1, crest[i + 1] - 0.05, crest[i] + 0.045, crest[i + 1] + 0.07);
        }

        for (int scale = 0; scale < 5; scale++)
        {
            double y = -0.06 - (scale * 0.075);
            double x = -0.17 - (scale * 0.016);
            pen.Curve(InkPen.Thin, x - 0.05, y - 0.01, x, y + 0.015, x + 0.045, y - 0.012);
        }

        Swell(pen, 0.05, 0.52);
    }

    /// <summary>A whale, with its two jets of water.</summary>
    /// <param name="pen">The pen.</param>
    public static void Whale(InkPen pen)
    {
        pen.Curve(InkPen.Thin * 1.3, -0.24, -0.36, -0.27, -0.55, -0.38, -0.6, -0.45, -0.5);
        pen.Curve(InkPen.Thin * 1.3, -0.23, -0.36, -0.2, -0.58, -0.09, -0.62, -0.03, -0.52);
        pen.Curve(InkPen.Thin, -0.24, -0.4, -0.25, -0.52, -0.31, -0.55);
        pen.Curve(InkPen.Thin, -0.22, -0.4, -0.19, -0.53, -0.13, -0.56);
        pen.Shape(InkPen.Thick, InkTone.Water, 0.36, -0.14, 0.4, -0.3, 0.32, -0.42, 0.44, -0.37, 0.56, -0.44, 0.5, -0.29, 0.44, -0.1);
        pen.Blob(InkPen.Thick, InkTone.Water, -0.5, -0.05, -0.47, -0.22, -0.34, -0.34, -0.12, -0.36, 0.12, -0.27, 0.3, -0.17, 0.42, -0.13, 0.42, -0.02, 0.1, 0.02, -0.3, 0.02);

        // Mouth with teeth, eye with a brow, hatching on the back.
        pen.Curve(InkPen.Thick, -0.49, -0.11, -0.38, -0.1, -0.27, -0.15);
        for (int tooth = 0; tooth < 5; tooth++)
        {
            double x = -0.47 + (tooth * 0.036);
            pen.Shape(InkPen.Thin * 0.7, InkTone.Paper, x, -0.106, x + 0.013, -0.065, x + 0.027, -0.106);
        }

        pen.Ellipse(InkPen.Thin, InkTone.Paper, -0.3, -0.225, 0.028, 0.024);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.305, -0.222, 0.01, 0.01);
        pen.Curve(InkPen.Thin * 1.3, -0.35, -0.25, -0.3, -0.275, -0.25, -0.25);
        for (int stroke = 0; stroke < 12; stroke++)
        {
            double x = -0.12 + (stroke * 0.042);
            double top = -0.31 + (stroke * 0.0145);
            pen.Curve(InkPen.Thin, x, top + 0.05, x + 0.03, top + 0.12, x + 0.035, top + 0.19 - (stroke * 0.006));
        }

        pen.Shape(InkPen.Thin * 1.3, InkTone.Water, -0.15, -0.09, -0.05, -0.06, 0.04, 0.05, -0.1, 0.02);
        Swell(pen, 0.05, 0.52);
    }

    /// <summary>A whirlpool.</summary>
    /// <param name="pen">The pen.</param>
    public static void Whirlpool(InkPen pen)
    {
        double start = pen.Between(0, 6);
        for (int arm = 0; arm < 3; arm++)
        {
            List<Position> points = new List<Position>();
            for (int i = 0; i <= 26; i++)
            {
                double part = i / 26.0;
                double angle = start + (arm * 2 * Math.PI / 3) + (part * 7.5);
                double reach = 0.03 + (0.46 * part);
                points.Add(new Position(reach * Math.Cos(angle), -0.22 + (0.46 * reach * Math.Sin(angle))));
            }

            pen.Add(points, InkPen.Thin * 1.6, InkTone.None, false);
        }
    }

    /// <summary>Rocks and shoals: small stones, and crosses as on sea charts.</summary>
    /// <param name="pen">The pen.</param>
    public static void Rocks(InkPen pen)
    {
        double[] stones = { -0.2, -0.13, 0.14, 0.12, -0.03, 0.17, -0.1, 0.03, 0.11 };
        for (int i = 0; i + 2 < stones.Length; i += 3)
        {
            double x = stones[i];
            double y = stones[i + 1];
            double size = stones[i + 2];
            pen.Add(pen.Wobbly(0.012, x - size, y, x - (size * 0.6), y - (size * 0.9), x + (size * 0.1), y - (size * 1.4), x + (size * 0.6), y - (size * 0.7), x + size, y),
                InkPen.Thin * 1.4, InkTone.Stone, true);
            BuildingDrawings.Shade(pen, x + (size * 0.25), x + (size * 0.75), y, y - (size * 0.8), 4);
            Ripples(pen, x, y + 0.02, size * 1.4, 1);
        }

        double[] crosses = { -0.42, -0.02, 0.38, -0.2, 0.36, 0.05, -0.38, -0.25 };
        for (int i = 0; i + 1 < crosses.Length; i += 2)
        {
            pen.Line(InkPen.Thin * 1.4, crosses[i] - 0.035, crosses[i + 1], crosses[i] + 0.035, crosses[i + 1]);
            pen.Line(InkPen.Thin * 1.4, crosses[i], crosses[i + 1] - 0.035, crosses[i], crosses[i + 1] + 0.035);
        }
    }

    /// <summary>Level strokes of calm water.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="x">Their middle.</param>
    /// <param name="y">The first stroke.</param>
    /// <param name="half">Half the length of the first stroke.</param>
    /// <param name="count">How many, each shorter than the one above.</param>
    public static void Ripples(InkPen pen, double x, double y, double half, int count)
    {
        for (int i = 0; i < count; i++)
        {
            double reach = half * (1 - (i * 0.25));
            double level = y + (i * 0.035);
            double shift = pen.Between(-0.03, 0.03);
            pen.Curve(InkPen.Thin, x + shift - reach, level, x + shift - (reach * 0.4), level - 0.008, x + shift + (reach * 0.2), level + 0.008, x + shift + reach, level);
        }
    }

    // The nest of curved strokes a ship or a monster lies in, denser near the middle.
    internal static void Swell(InkPen pen, double y, double half)
    {
        for (int row = 0; row < 4; row++)
        {
            double reach = half * (1.1 - (row * 0.17));
            int strokes = 9 - row;
            for (int i = 0; i < strokes; i++)
            {
                double x = -reach + (2 * reach * (i + pen.Between(0.2, 0.8)) / strokes);
                double level = y - 0.05 + (row * 0.035) + pen.Between(-0.008, 0.008);
                double length = pen.Between(0.07, 0.13);
                pen.Curve(InkPen.Thin, x - length, level, x - (length * 0.2), level + 0.022, x + length, level - 0.012);
            }
        }
    }

    // A swollen square sail hanging from a yard; "x" is the mast, "bottom" its lower edge.
    private static void Sail(InkPen pen, double x, double bottom, double width, double height)
    {
        double left = x - (width * 0.5);
        double right = x + (width * 0.5);
        double top = bottom - height;
        pen.Blob(InkPen.Thin * 1.5, InkTone.Paper,
            left + (width * 0.1), top, x, top - 0.005, right - (width * 0.06), top,
            right + (width * 0.09), top + (height * 0.45), right + (width * 0.02), bottom,
            x, bottom - (height * 0.12), left - (width * 0.04), bottom, left + (width * 0.09), top + (height * 0.5));
        pen.Line(InkPen.Thick, left + (width * 0.04), top, right, top);
        for (int i = 0; i < 7; i++)
        {
            // Short arcs along the right edge, longer towards the bottom.
            double y = top + (height * (0.16 + (i * 0.105)));
            double reach = width * (0.14 + (i * 0.035));
            pen.Curve(InkPen.Thin * 0.8, right + (width * 0.03) - reach, y - 0.004, right - (reach * 0.4), y + 0.01, right + (width * 0.04), y + 0.004);
        }
    }

    // A narrow flag streaming to the left, as the wind swells the sails.
    private static void Pennant(InkPen pen, double x, double y)
    {
        pen.Blob(InkPen.Thin, InkTone.Roof, x, y - 0.05, x - 0.06, y - 0.065, x - 0.13, y - 0.04, x - 0.06, y - 0.025, x, y - 0.005);
    }

    // One coil of the serpent: an arch with belly rings.
    private static void Coil(InkPen pen, double x, double half, double height)
    {
        double inner = half * 0.42;
        pen.Blob(InkPen.Thick, InkTone.Foliage,
            x - half, 0.01, x - (half * 0.8), -height * 0.7, x, -height, x + (half * 0.8), -height * 0.7, x + half, 0.01,
            x + inner, 0.01, x, -height * 0.45, x - inner, 0.01);
        for (int i = 0; i < 6; i++)
        {
            double angle = Math.PI * (0.1 + (i * 0.16));
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            pen.Line(InkPen.Thin, x + (half * 0.92 * cos), -height * 0.86 * sin, x + (half * 0.6 * cos), -height * 0.6 * sin);
        }
    }
}
