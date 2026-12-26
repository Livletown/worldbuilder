// BeastDrawings.cs
//
// WHAT: the animals and monsters that fill the empty parts of old maps:
// elephant, camel, stag, lion, dragon, fish, kraken.
//
// WHERE THEY COME FROM: medieval world maps put camels and elephants in far
// lands (the Catalan Atlas, 1375); the seas of Olaus Magnus' "Carta marina"
// (1539) and of Ortelius' Iceland (1590) are full of monsters.
//
// HOW: each animal is one closed outline (so it hides what is behind), then
// the legs of the far side, the eye, and a few lines of shade at its right.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws animals and monsters (see the file header).</summary>
internal static class BeastDrawings
{
    /// <summary>An elephant, facing left.</summary>
    /// <param name="pen">The pen.</param>
    public static void Elephant(InkPen pen)
    {
        // The legs of the far side, darker, then the body with the near legs.
        pen.Shape(InkPen.Thin, InkTone.Relief, -0.16, -0.25, -0.16, 0, -0.06, 0, -0.05, -0.25);
        pen.Shape(InkPen.Thin, InkTone.Relief, 0.2, -0.25, 0.21, 0, 0.31, 0, 0.33, -0.25);
        pen.Blob(InkPen.Thick, InkTone.Stone,
            0.44, -0.5, 0.46, -0.3, 0.44, 0.01, 0.33, 0.01, 0.32, -0.2, 0.15, -0.21, -0.04, -0.2, -0.05, 0.01, -0.16, 0.01, -0.19, -0.27,
            -0.29, -0.28, -0.34, -0.2, -0.37, -0.03, -0.45, -0.02, -0.46, -0.07, -0.42, -0.1, -0.42, -0.3, -0.42, -0.47, -0.35, -0.6, -0.22, -0.64,
            -0.12, -0.6, 0.08, -0.67, 0.3, -0.63);
        pen.Curve(InkPen.Thin * 1.3, 0.45, -0.48, 0.5, -0.36, 0.48, -0.24);
        pen.Blob(InkPen.Thin * 1.4, InkTone.Stone, -0.2, -0.58, -0.09, -0.58, -0.04, -0.45, -0.09, -0.3, -0.17, -0.33, -0.22, -0.45);
        pen.Shape(InkPen.Thin, InkTone.Paper, -0.33, -0.31, -0.42, -0.24, -0.52, -0.27, -0.42, -0.29, -0.35, -0.36);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.31, -0.48, 0.013, 0.013);
        for (int ring = 0; ring < 6; ring++)
        {
            double y = -0.24 + (ring * 0.032);
            pen.Line(InkPen.Thin * 0.7, -0.415, y, -0.365, y + 0.01);
        }

        Belly(pen, 0.0, 0.3, -0.22, 10);
        Back(pen, 0.34, 0.42, -0.52, -0.1);
        BuildingDrawings.Ground(pen, 0.42);
    }

    /// <summary>A camel with two humps, facing left.</summary>
    /// <param name="pen">The pen.</param>
    public static void Camel(InkPen pen)
    {
        Leg(pen, -0.07, -0.32, 0.05);
        Leg(pen, 0.26, -0.32, 0.05);
        pen.Blob(InkPen.Thick, InkTone.Stone,
            0.36, -0.44, 0.36, -0.28, 0.33, 0.01, 0.29, 0.01, 0.28, -0.24, 0.12, -0.27, -0.09, -0.26, -0.11, 0.01, -0.15, 0.01, -0.17, -0.28,
            -0.26, -0.33, -0.31, -0.45, -0.33, -0.6, -0.42, -0.58, -0.46, -0.62, -0.43, -0.68, -0.34, -0.73, -0.27, -0.7, -0.24, -0.55, -0.18, -0.46,
            -0.1, -0.5, -0.05, -0.65, 0.01, -0.67, 0.06, -0.54, 0.1, -0.53, 0.15, -0.66, 0.21, -0.66, 0.27, -0.52);
        pen.Curve(InkPen.Thin * 1.3, 0.36, -0.42, 0.41, -0.33, 0.39, -0.22);
        pen.Line(InkPen.Thin, -0.28, -0.71, -0.26, -0.76, -0.24, -0.7);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.36, -0.665, 0.011, 0.011);
        Belly(pen, -0.05, 0.27, -0.28, 9);
        Back(pen, 0.27, 0.34, -0.44, -0.24);
        pen.Curve(InkPen.Thin * 0.8, 0.0, -0.64, 0.03, -0.57, 0.02, -0.52);
        pen.Curve(InkPen.Thin * 0.8, 0.2, -0.63, 0.23, -0.55, 0.22, -0.5);
        BuildingDrawings.Ground(pen, 0.34);
    }

    /// <summary>A stag, facing left.</summary>
    /// <param name="pen">The pen.</param>
    public static void Stag(InkPen pen)
    {
        Leg(pen, -0.05, -0.3, 0.035);
        Leg(pen, 0.23, -0.3, 0.035);
        for (int side = -1; side <= 1; side += 2)
        {
            double tilt = side * 0.05;
            pen.Curve(InkPen.Thin * 1.6, -0.27, -0.68, -0.27 + tilt, -0.78, -0.24 + (tilt * 3), -0.86, -0.25 + (tilt * 3.6), -0.97);
            pen.Line(InkPen.Thin * 1.3, -0.27 + tilt, -0.77, -0.34 + tilt, -0.85);
            pen.Line(InkPen.Thin * 1.3, -0.245 + (tilt * 2.6), -0.85, -0.2 + (tilt * 3.4), -0.93);
        }

        pen.Blob(InkPen.Thick, InkTone.Stone,
            0.33, -0.44, 0.32, -0.28, 0.31, 0.01, 0.275, 0.01, 0.26, -0.24, 0.12, -0.29, -0.09, -0.27, -0.11, 0.01, -0.145, 0.01, -0.16, -0.3,
            -0.22, -0.4, -0.25, -0.56, -0.33, -0.55, -0.4, -0.55, -0.39, -0.6, -0.29, -0.68, -0.22, -0.68, -0.15, -0.55, -0.05, -0.48, 0.15, -0.47, 0.28, -0.49);
        pen.Shape(InkPen.Thin, InkTone.Paper, 0.31, -0.48, 0.39, -0.45, 0.33, -0.38);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.22, -0.67, -0.14, -0.71, -0.17, -0.64);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.3, -0.625, 0.011, 0.011);
        Belly(pen, -0.05, 0.25, -0.29, 9);
        Back(pen, 0.24, 0.31, -0.44, -0.24);
        BuildingDrawings.Ground(pen, 0.32);
    }

    /// <summary>A dragon with one wing raised, facing left.</summary>
    /// <param name="pen">The pen.</param>
    public static void Dragon(InkPen pen)
    {
        // Tail, with its point.
        pen.Blob(InkPen.Thick, InkTone.Foliage, 0.12, -0.3, 0.3, -0.2, 0.42, -0.24, 0.43, -0.37, 0.36, -0.42, 0.35, -0.45, 0.45, -0.42, 0.5, -0.3, 0.45, -0.12, 0.28, -0.06, 0.1, -0.08);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, 0.38, -0.4, 0.27, -0.46, 0.38, -0.54, 0.38, -0.46);

        // The wing: fingers of bone with skin hung between them.
        pen.Shape(InkPen.Thick, InkTone.Roof, -0.02, -0.38, 0.0, -0.72, 0.1, -0.95, 0.16, -0.76, 0.28, -0.86, 0.27, -0.68, 0.4, -0.7, 0.3, -0.52, 0.2, -0.36, 0.1, -0.28);
        pen.Curve(InkPen.Thin, 0.03, -0.36, 0.1, -0.6, 0.16, -0.76);
        pen.Curve(InkPen.Thin, 0.07, -0.33, 0.18, -0.52, 0.27, -0.68);

        // Body, neck and head; the near legs.
        pen.Blob(InkPen.Thick, InkTone.Foliage,
            0.22, -0.28, 0.24, -0.12, 0.2, 0.0, 0.08, 0.0, 0.07, -0.04, 0.12, -0.08, 0.05, -0.12, -0.1, -0.12, -0.1, 0.0, -0.22, 0.0, -0.21, -0.04, -0.18, -0.12,
            -0.24, -0.26, -0.24, -0.45, -0.3, -0.55, -0.38, -0.55, -0.49, -0.52, -0.5, -0.57, -0.41, -0.64, -0.32, -0.68, -0.22, -0.65, -0.13, -0.52, -0.11, -0.38, 0.05, -0.4);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, -0.36, -0.55, -0.49, -0.47, -0.45, -0.43, -0.32, -0.5);
        Flame(pen);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.33, -0.615, 0.012, 0.012);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.27, -0.67, -0.2, -0.77, -0.21, -0.65);
        for (int plate = 0; plate < 5; plate++)
        {
            double y = -0.19 - (plate * 0.065);
            pen.Curve(InkPen.Thin * 0.9, -0.23, y, -0.18, y + 0.02, -0.14, y - 0.005);
        }

        Back(pen, 0.12, 0.21, -0.28, -0.08);
        BuildingDrawings.Ground(pen, 0.4);
    }

    /// <summary>A great fish leaping out of the sea.</summary>
    /// <param name="pen">The pen.</param>
    public static void Fish(InkPen pen)
    {
        pen.Shape(InkPen.Thick, InkTone.Water, 0.3, -0.26, 0.34, -0.46, 0.44, -0.4, 0.52, -0.45, 0.47, -0.28, 0.37, -0.16);
        pen.Shape(InkPen.Thin * 1.4, InkTone.Roof, -0.15, -0.42, -0.08, -0.58, 0.0, -0.5, 0.08, -0.54, 0.14, -0.38);
        pen.Blob(InkPen.Thick, InkTone.Water, -0.47, -0.12, -0.42, -0.26, -0.28, -0.4, -0.05, -0.46, 0.16, -0.4, 0.34, -0.23, 0.36, -0.18, 0.2, -0.22, 0.05, -0.2, -0.05, -0.05, -0.2, 0.0, -0.36, -0.01);
        pen.Curve(InkPen.Thin * 1.3, -0.46, -0.12, -0.38, -0.11, -0.33, -0.14);
        pen.Curve(InkPen.Thin * 1.3, -0.24, -0.36, -0.18, -0.22, -0.23, -0.06);
        pen.Ellipse(InkPen.Thin, InkTone.Paper, -0.33, -0.25, 0.03, 0.03);
        pen.Ellipse(InkPen.Thin, InkTone.Ink, -0.335, -0.25, 0.012, 0.012);
        for (int row = 0; row < 3; row++)
        {
            for (int scale = 0; scale < 5 - row; scale++)
            {
                double x = -0.12 + (scale * 0.075) + (row * 0.02);
                double y = -0.36 + (row * 0.075) + (Math.Abs(scale - 1) * 0.02);
                pen.Curve(InkPen.Thin * 0.8, x, y - 0.03, x + 0.03, y, x, y + 0.03);
            }
        }

        SeaDrawings.Swell(pen, 0.05, 0.5);
    }

    /// <summary>A kraken: a round head and arms with curled ends coming out of the water.</summary>
    /// <param name="pen">The pen.</param>
    public static void Kraken(InkPen pen)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Arm(pen, side * 0.2, side * 0.24, 0.52, side * 0.07);
            Arm(pen, side * 0.36, side * 0.11, 0.36, side * 0.055);
        }

        pen.Blob(InkPen.Thick, InkTone.Roof, -0.15, 0, -0.14, -0.18, -0.19, -0.36, -0.13, -0.56, 0, -0.66, 0.13, -0.56, 0.19, -0.36, 0.14, -0.18, 0.15, 0);
        for (int side = -1; side <= 1; side += 2)
        {
            pen.Ellipse(InkPen.Thin * 1.3, InkTone.Paper, side * 0.075, -0.23, 0.045, 0.038);
            pen.Ellipse(InkPen.Thin, InkTone.Ink, (side * 0.075) - 0.008, -0.225, 0.018, 0.022);
            pen.Curve(InkPen.Thin * 1.5, side * 0.025, -0.27, side * 0.08, -0.29, side * 0.13, -0.27);
        }

        for (int row = 0; row < 7; row++)
        {
            double y = -0.52 + (row * 0.045);
            double edge = 0.12 + (0.05 * Math.Sin(row * 0.45));
            pen.Curve(InkPen.Thin * 0.8, edge * 0.45, y, edge * 0.75, y + 0.015, edge, y - 0.005);
        }

        SeaDrawings.Swell(pen, 0.05, 0.5);
    }

    // Fire from the dragon's mouth.
    private static void Flame(InkPen pen)
    {
        pen.Blob(InkPen.Thin, InkTone.Gold, -0.46, -0.5, -0.53, -0.47, -0.6, -0.51, -0.58, -0.44, -0.65, -0.41, -0.57, -0.39, -0.58, -0.34, -0.5, -0.39, -0.45, -0.46);
    }

    // One arm of the kraken: it rises from the water, bends outwards and curls at the end.
    private static void Arm(InkPen pen, double x, double lean, double height, double width)
    {
        List<Position> outer = new List<Position>();
        List<Position> inner = new List<Position>();
        for (int i = 0; i <= 22; i++)
        {
            double part = i / 22.0;
            double thin = width * (1 - (part * 0.85)) / 2;
            double alongX;
            double alongY;
            if (part < 0.6)
            {
                double rise = part / 0.6;
                alongX = x + (lean * rise * rise * 0.6);
                alongY = -height * Math.Sin(rise * Math.PI / 2);
            }
            else
            {
                // The curl: a circle that gets smaller.
                double turn = (part - 0.6) / 0.4 * 4.6;
                double reach = 0.09 * (1 - ((part - 0.6) * 1.6));
                alongX = x + (lean * 0.6) + (Math.Sign(lean) * reach * Math.Sin(turn));
                alongY = -height - 0.03 + (0.09 * (1 - Math.Cos(turn)) * 0.7);
            }

            outer.Add(new Position(alongX + thin, alongY));
            inner.Add(new Position(alongX - thin, alongY));
        }

        inner.Reverse();
        outer.AddRange(inner);
        pen.Add(outer, InkPen.Thin * 1.4, InkTone.Roof, true);
        for (int sucker = 0; sucker < 5; sucker++)
        {
            double rise = 0.2 + (sucker * 0.14);
            pen.Ellipse(InkPen.Thin * 0.7, InkTone.Paper, x + (lean * rise * rise * 0.6) - (width * 0.15), -height * Math.Sin(rise * Math.PI / 2), 0.012, 0.009);
        }
    }

    private static void Leg(InkPen pen, double x, double top, double width)
    {
        pen.Shape(InkPen.Thin, InkTone.Relief, x, top, x + (width * 0.2), 0, x + width, 0, x + (width * 1.3), top);
    }

    // Shade under a belly: short strokes hanging along a level line.
    private static void Belly(InkPen pen, double left, double right, double y, int count)
    {
        for (int i = 0; i < count; i++)
        {
            double x = left + ((right - left) * (i + pen.Between(0.2, 0.8)) / count);
            pen.Curve(InkPen.Thin * 0.8, x, y - pen.Between(0.05, 0.1), x + 0.015, y - 0.03, x + 0.02, y - 0.005);
        }
    }

    // Shade on the back of an animal: slanted strokes one under the other.
    private static void Back(InkPen pen, double left, double right, double top, double bottom)
    {
        const int Count = 8;
        for (int i = 0; i < Count; i++)
        {
            double y = top + ((bottom - top) * i / Count);
            pen.Curve(InkPen.Thin * 0.8, left + pen.Between(0, 0.03), y - 0.01, (left + right) / 2, y + 0.012, right, y);
        }
    }
}
