// MedievalSeaDrawings.cs
//
// WHAT: what swims and sails in the Medieval style, and its two ornaments:
// the wind rose of sea charts and a shield.
//
// HOW THEY LOOK: a round ship with one square sail; the siren with two tails
// she holds in her hands; seas "symbolized by wavy blue vertical lines"
// (Catalan Atlas, 1375; ICA Proceedings 1, 69, 2018); a wind rose of eight
// coloured leaves with the Pole Star at the north ("Majorcan cartographic
// school", Wikipedia, read in December 2026).

using System;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws medieval ships, sea creatures and ornaments (see the file header).</summary>
internal static class MedievalSeaDrawings
{
    private const double Line = InkPen.Thin * 1.3;

    /// <summary>A round ship with one square sail.</summary>
    /// <param name="pen">The pen.</param>
    public static void Ship(InkPen pen)
    {
        pen.Line(InkPen.Thick * 1.2, 0, -0.2, 0, -0.98);
        pen.Line(InkPen.Thin, 0, -0.95, -0.4, -0.36);
        pen.Line(InkPen.Thin, 0, -0.95, 0.4, -0.36);
        double belly = pen.Between(0.02, 0.07);
        pen.Blob(Line, InkTone.Paper, -0.29, -0.86, 0, -0.87, 0.29, -0.86, 0.3 + belly, -0.62, 0.27, -0.4, 0, -0.36, -0.27, -0.4, -0.3 + belly, -0.62);
        pen.Shape(InkPen.Thin, InkTone.Roof, -0.04, -0.85, 0.04, -0.85, 0.05, -0.66, 0.3, -0.66, 0.3, -0.57, 0.05, -0.57, 0.04, -0.38, -0.04, -0.38, -0.03, -0.57,
            -0.27, -0.57, -0.27, -0.66, -0.03, -0.66);
        pen.Line(InkPen.Thick, -0.33, -0.87, 0.33, -0.87);
        pen.Shape(InkPen.Thin, InkTone.Roof, 0, -1.1, 0.24, -1.04, 0, -0.98);
        pen.Line(InkPen.Thin * 1.4, 0, -0.98, 0, -1.12);
        // The hull is a crescent of planks, with a little castle at each end.
        pen.Shape(Line, InkTone.Gold, -0.48, -0.4, -0.3, -0.4, -0.3, -0.27, -0.44, -0.27);
        pen.Shape(Line, InkTone.Gold, 0.3, -0.38, 0.47, -0.38, 0.43, -0.27, 0.3, -0.27);
        pen.Blob(Line, InkTone.Stone, -0.48, -0.31, -0.25, -0.24, 0, -0.22, 0.25, -0.24, 0.48, -0.31, 0.38, -0.1, 0.2, 0, 0, 0.02, -0.2, 0, -0.38, -0.1);
        pen.Curve(InkPen.Thin, -0.44, -0.22, -0.2, -0.15, 0, -0.14, 0.2, -0.15, 0.44, -0.22);
        pen.Curve(InkPen.Thin, -0.37, -0.12, -0.18, -0.07, 0, -0.06, 0.18, -0.07, 0.37, -0.12);
        Wavelets(pen, 0.03);
    }

    /// <summary>A siren who holds her two tails.</summary>
    /// <param name="pen">The pen.</param>
    public static void Siren(InkPen pen)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            // A tail: out from the hip, up, and a fin at the end.
            pen.Blob(Line, InkTone.Foliage, side * 0.36, -0.68, side * 0.5, -0.86, side * 0.4, -0.8, side * 0.31, -0.88, side * 0.33, -0.7);
            pen.Blob(Line, InkTone.Foliage, 0, -0.32, side * 0.14, -0.3, side * 0.3, -0.2, side * 0.33, -0.4, side * 0.32, -0.7, side * 0.38, -0.7,
                side * 0.45, -0.4, side * 0.42, -0.12, side * 0.22, -0.02, 0, -0.08);
            for (int scale = 0; scale < 4; scale++)
            {
                double x = side * (0.1 + (scale * 0.075));
                double y = scale < 3 ? -0.17 + (scale * 0.02) : -0.28;
                pen.Curve(InkPen.Thin * 0.8, x - 0.03, y - 0.03, x, y + 0.02, x + 0.03, y - 0.03);
            }

            pen.Blob(Line, InkTone.Paper, side * 0.09, -0.64, side * 0.24, -0.6, side * 0.36, -0.58, side * 0.36, -0.53, side * 0.22, -0.53, side * 0.09, -0.56);
        }

        pen.Blob(Line, InkTone.Gold, -0.13, -0.6, -0.15, -0.84, 0, -0.98, 0.15, -0.84, 0.13, -0.6, 0, -0.66);
        pen.Blob(Line, InkTone.Paper, -0.1, -0.64, 0, -0.67, 0.1, -0.64, 0.09, -0.46, 0.13, -0.28, 0, -0.24, -0.13, -0.28, -0.09, -0.46);
        pen.Ellipse(Line, InkTone.Paper, 0, -0.8, 0.085, 0.1);
        pen.Ellipse(0, InkTone.Ink, -0.032, -0.81, 0.011, 0.011);
        pen.Ellipse(0, InkTone.Ink, 0.032, -0.81, 0.011, 0.011);
        pen.Curve(InkPen.Thin, -0.028, -0.755, 0, -0.745, 0.028, -0.755);
        Wavelets(pen, 0.02);
    }

    /// <summary>A fish covered with scales.</summary>
    /// <param name="pen">The pen.</param>
    public static void Fish(InkPen pen)
    {
        const double Middle = -0.2;
        pen.Blob(Line, InkTone.Water, 0.28, Middle, 0.49, Middle - 0.17, 0.42, Middle, 0.49, Middle + 0.17);
        pen.Blob(Line, InkTone.Water, -0.12, Middle - 0.12, 0, Middle - 0.25, 0.14, Middle - 0.2, 0.12, Middle - 0.09);
        pen.Blob(Line, InkTone.Water, -0.48, Middle + 0.01, -0.34, Middle - 0.11, -0.1, Middle - 0.16, 0.14, Middle - 0.1, 0.34, Middle,
            0.14, Middle + 0.1, -0.1, Middle + 0.15, -0.34, Middle + 0.1);
        pen.Curve(Line, -0.29, Middle - 0.12, -0.24, Middle, -0.29, Middle + 0.11);
        pen.Ellipse(InkPen.Thin, InkTone.Paper, -0.36, Middle - 0.03, 0.028, 0.028);
        pen.Ellipse(0, InkTone.Ink, -0.36, Middle - 0.03, 0.011, 0.011);
        pen.Line(InkPen.Thin, -0.47, Middle + 0.03, -0.4, Middle + 0.045);
        for (int column = 0; column < 6; column++)
        {
            for (int row = -1; row <= 1; row++)
            {
                double x = -0.18 + (column * 0.075);
                double y = Middle + (row * 0.065) + (column % 2 * 0.03);
                if (Math.Abs(y - Middle) < 0.13 - (Math.Max(0, x) * 0.35))
                {
                    pen.Curve(InkPen.Thin * 0.8, x + 0.02, y - 0.03, x - 0.015, y, x + 0.02, y + 0.03);
                }
            }
        }
    }

    /// <summary>The sea itself: wavy lines, side by side, from top to foot.</summary>
    /// <param name="pen">The pen.</param>
    public static void Waves(InkPen pen)
    {
        pen.LineTone = InkTone.Water;
        for (int i = 0; i < 6; i++)
        {
            double x = -0.42 + (i * 0.168);
            double[] points = new double[22];
            for (int step = 0; step < 11; step++)
            {
                points[step * 2] = x + (step % 2 == 0 ? -0.035 : 0.035);
                points[(step * 2) + 1] = -step * 0.07;
            }

            pen.Curve(InkPen.Thick * 1.2, points);
        }

        pen.LineTone = InkTone.Ink;
    }

    /// <summary>The wind rose of a sea chart: eight coloured leaves, the Pole Star at the north, a cross at the east.</summary>
    /// <param name="pen">The pen.</param>
    public static void WindRose(InkPen pen)
    {
        const double Outer = 0.33;
        pen.Ellipse(Line, InkTone.Gold, 0, 0, Outer + 0.035, Outer + 0.035);
        pen.Ellipse(InkPen.Thin, InkTone.Paper, 0, 0, Outer, Outer);
        InkTone[] tones = { InkTone.Water, InkTone.Roof, InkTone.Foliage, InkTone.Roof };
        for (int half = 1; half >= 0; half--)
        {
            // The eight leaves between the winds first, then the eight winds over them.
            for (int leaf = 0; leaf < 8; leaf++)
            {
                double angle = (Math.PI * leaf / 4) + (half * Math.PI / 8);
                InkTone tone = half == 1 ? InkTone.Gold : tones[leaf % 4];
                Leaf(pen, angle, Outer * (half == 1 ? 0.92 : 1), half == 1 ? 0.045 : 0.07, tone);
            }
        }

        pen.Ellipse(Line, InkTone.Gold, 0, 0, 0.075, 0.075);
        pen.Ellipse(InkPen.Thin, InkTone.Roof, 0, 0, 0.035, 0.035);
        double[] star = new double[32];
        for (int i = 0; i < 16; i++)
        {
            double reach = i % 2 == 0 ? 0.07 : 0.028;
            star[i * 2] = reach * Math.Sin(Math.PI * i / 8);
            star[(i * 2) + 1] = -0.43 - (reach * Math.Cos(Math.PI * i / 8));
        }

        pen.Shape(InkPen.Thin, InkTone.Gold, star);
        BuildingDrawings.Cross(pen, 0.42, 0.04, 0.08);
    }

    /// <summary>A pointed shield with a cross.</summary>
    /// <param name="pen">The pen.</param>
    public static void Shield(InkPen pen)
    {
        pen.Blob(InkPen.Thick, InkTone.Paper, -0.36, -0.44, 0, -0.46, 0.36, -0.44, 0.37, -0.1, 0.22, 0.24, 0, 0.46, -0.22, 0.24, -0.37, -0.1);
        pen.Shape(InkPen.Thin, InkTone.Roof, -0.07, -0.45, 0.07, -0.45, 0.07, -0.17, 0.37, -0.17, 0.355, -0.03, 0.07, -0.03, 0.07, 0.39, 0, 0.455, -0.07, 0.39,
            -0.07, -0.03, -0.355, -0.03, -0.37, -0.17, -0.07, -0.17);
    }

    // A pointed leaf from the middle to the edge, with its vein.
    private static void Leaf(InkPen pen, double angle, double length, double half, InkTone tone)
    {
        double alongX = Math.Sin(angle);
        double alongY = -Math.Cos(angle);
        double middle = length * 0.55;
        pen.Shape(InkPen.Thin, tone, 0, 0, (alongX * middle) - (alongY * half), (alongY * middle) + (alongX * half), alongX * length, alongY * length,
            (alongX * middle) + (alongY * half), (alongY * middle) - (alongX * half));
        pen.Line(InkPen.Thin * 0.7, alongX * 0.08, alongY * 0.08, alongX * length * 0.92, alongY * length * 0.92);
    }

    // Two rows of short waves in blue under what floats.
    private static void Wavelets(InkPen pen, double y)
    {
        pen.LineTone = InkTone.Water;
        for (int row = 0; row < 2; row++)
        {
            double top = y + (row * 0.05);
            double shift = pen.Between(-0.03, 0.03);
            pen.Curve(InkPen.Thick, -0.4 + shift, top, -0.3 + shift, top - 0.03, -0.2 + shift, top, -0.1 + shift, top - 0.03, shift, top,
                0.1 + shift, top - 0.03, 0.2 + shift, top, 0.3 + shift, top - 0.03, 0.4 + shift, top);
        }

        pen.LineTone = InkTone.Ink;
    }
}
