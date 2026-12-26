// PlaceDrawings.cs
//
// WHAT: single places and buildings that are not a settlement: windmill,
// lighthouse, ruins, camp, bridge, mine, battlefield, harbour, standing stones.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws single places (see the file header).</summary>
internal static class PlaceDrawings
{
    /// <summary>A windmill.</summary>
    /// <param name="pen">The pen.</param>
    public static void Windmill(InkPen pen)
    {
        pen.Shape(InkPen.Thin * 1.3, InkTone.Stone, -0.2, 0, -0.13, -0.58, 0.13, -0.58, 0.2, 0);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, -0.16, -0.57, -0.07, -0.74, 0.07, -0.74, 0.16, -0.57);
        BuildingDrawings.Gate(pen, 0, 0, 0.12, 0.2);
        BuildingDrawings.Shade(pen, 0.09, 0.155, -0.02, -0.56, 8);
        double turn = pen.Between(0.4, 1.1);
        for (int i = 0; i < 4; i++)
        {
            double angle = turn + (i * Math.PI / 2);
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            // Each sail: a pole and, beside it, a ladder of cloth.
            pen.Shape(InkPen.Thin, InkTone.Paper,
                (0.13 * cos), -0.62 + (0.13 * sin), (0.47 * cos), -0.62 + (0.47 * sin),
                (0.47 * cos) - (0.1 * sin), -0.62 + (0.47 * sin) + (0.1 * cos), (0.13 * cos) - (0.1 * sin), -0.62 + (0.13 * sin) + (0.1 * cos));
            for (int rung = 1; rung < 5; rung++)
            {
                double reach = 0.13 + (0.068 * rung);
                pen.Line(InkPen.Thin * 0.8, reach * cos, -0.62 + (reach * sin), (reach * cos) - (0.1 * sin), -0.62 + (reach * sin) + (0.1 * cos));
            }

            pen.Line(InkPen.Thick * 0.8, 0, -0.62, 0.5 * cos, -0.62 + (0.5 * sin));
        }

        BuildingDrawings.Ground(pen, 0.22);
    }

    /// <summary>A lighthouse on a rock.</summary>
    /// <param name="pen">The pen.</param>
    public static void Lighthouse(InkPen pen)
    {
        pen.Shape(InkPen.Thin * 1.3, InkTone.Stone, -0.38, 0.02, -0.3, -0.13, -0.17, -0.19, -0.02, -0.16, 0.14, -0.21, 0.28, -0.11, 0.38, 0.02);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Paper, -0.13, -0.18, -0.085, -0.82, 0.085, -0.82, 0.13, -0.18);
        BuildingDrawings.Shade(pen, 0.03, 0.095, -0.2, -0.82, 11);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.13, -0.82, -0.13, -0.87, 0.13, -0.87, 0.13, -0.82);
        pen.Blob(InkPen.Thin, InkTone.Roof, -0.07, -0.87, -0.1, -0.97, -0.03, -1.03, -0.01, -1.13, 0.05, -1.02, 0.1, -0.95, 0.06, -0.87);
        for (int i = 0; i < 3; i++)
        {
            double y = -0.9 - (i * 0.1);
            pen.Line(InkPen.Thin, -0.18, y, -0.36, y - ((i - 1) * 0.06));
            pen.Line(InkPen.Thin, 0.18, y, 0.36, y - ((i - 1) * 0.06));
        }

        SeaDrawings.Ripples(pen, 0, 0.07, 0.48, 2);
    }

    /// <summary>Broken walls and columns.</summary>
    /// <param name="pen">The pen.</param>
    public static void Ruins(InkPen pen)
    {
        pen.Shape(InkPen.Thin * 1.3, InkTone.Stone, -0.45, 0, -0.45, -0.42, -0.39, -0.38, -0.34, -0.47, -0.27, -0.31, -0.2, -0.33, -0.13, -0.17, -0.08, 0);
        BuildingDrawings.Gate(pen, -0.29, 0, 0.12, 0.2);
        double[] columns = { 0.03, 0.5, 0.2, 0.62, 0.37, 0.27 };
        for (int i = 0; i + 1 < columns.Length; i += 2)
        {
            double x = columns[i];
            double height = columns[i + 1] + pen.Between(-0.05, 0.05);
            pen.Shape(InkPen.Thin * 1.2, InkTone.Paper, x - 0.04, 0, x - 0.035, -height, x - 0.01, -height - 0.03, x + 0.035, -height + 0.02, x + 0.04, 0);
            pen.Shape(InkPen.Thin, InkTone.Stone, x - 0.06, 0.02, x - 0.06, -0.03, x + 0.06, -0.03, x + 0.06, 0.02);
            pen.Line(InkPen.Thin, x + 0.015, -0.04, x + 0.013, -height + 0.04);
        }

        pen.Shape(InkPen.Thin, InkTone.Stone, 0.1, 0.08, 0.13, 0.03, 0.27, 0.05, 0.25, 0.1);
        BuildingDrawings.Ground(pen, 0.42);
    }

    /// <summary>A camp: three tents.</summary>
    /// <param name="pen">The pen.</param>
    public static void Camp(InkPen pen)
    {
        double[] tents = { -0.02, -0.16, 0.36, -0.28, 0, 0.42, 0.24, 0.02, 0.42 };
        for (int i = 0; i + 2 < tents.Length; i += 3)
        {
            double x = tents[i];
            double y = tents[i + 1];
            double size = tents[i + 2];
            pen.Shape(InkPen.Thin * 1.3, InkTone.Paper, x - (size / 2), y, x, y - (size * 0.85), x + (size / 2), y);
            pen.Shape(InkPen.Thin, InkTone.Ink, x - (size * 0.08), y, x, y - (size * 0.45), x + (size * 0.08), y);
            for (int stroke = 1; stroke < 4; stroke++)
            {
                double foot = x + (size * (0.14 + (stroke * 0.09)));
                pen.Line(InkPen.Thin * 0.9, foot, y - 0.01, x + (size * 0.02 * stroke), y - (size * 0.72));
            }

            BuildingDrawings.Flag(pen, x, y - (size * 0.85), size * 0.3);
        }

        BuildingDrawings.Ground(pen, 0.44);
    }

    /// <summary>A stone bridge.</summary>
    /// <param name="pen">The pen.</param>
    public static void Bridge(InkPen pen)
    {
        pen.Blob(InkPen.Thin * 1.3, InkTone.Stone, -0.5, 0, -0.5, -0.12, -0.27, -0.23, 0, -0.29, 0.27, -0.23, 0.5, -0.12, 0.5, 0);
        double[] arches = { -0.29, 0.13, 0, 0.18, 0.29, 0.13 };
        for (int i = 0; i + 1 < arches.Length; i += 2)
        {
            double x = arches[i];
            double height = arches[i + 1];
            pen.Blob(InkPen.Thin, InkTone.Water, x - 0.1, 0.03, x - 0.09, -height * 0.6, x, -height, x + 0.09, -height * 0.6, x + 0.1, 0.03);
        }

        pen.Curve(InkPen.Thin, -0.5, -0.17, -0.27, -0.28, 0, -0.34, 0.27, -0.28, 0.5, -0.17);
        SeaDrawings.Ripples(pen, 0, 0.08, 0.45, 2);
    }

    /// <summary>A mine: a tunnel in a small hill, with crossed picks.</summary>
    /// <param name="pen">The pen.</param>
    public static void Mine(InkPen pen)
    {
        pen.MoveTo(0, 0, 0.95);
        ReliefDrawings.Hill(pen);
        pen.MoveTo(0, 0, 1);
        pen.Shape(InkPen.Thick, InkTone.Ink, -0.13, 0.02, -0.11, -0.2, 0.05, -0.2, 0.07, 0.02);
        for (int side = -1; side <= 1; side += 2)
        {
            pen.Line(InkPen.Thick, side * 0.16, -0.5, -side * 0.12, -0.8);
            pen.Curve(InkPen.Thick * 1.2, (-side * 0.12) - 0.1, -0.76 - (side * 0.05), -side * 0.12, -0.82, (-side * 0.12) + 0.1, -0.76 + (side * 0.05));
        }
    }

    /// <summary>A battlefield: two crossed swords.</summary>
    /// <param name="pen">The pen.</param>
    public static void Battle(InkPen pen)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            // From the hilt, low on one side, to the point, high on the other.
            pen.Shape(InkPen.Thin * 1.3, InkTone.Paper, side * 0.27, -0.2, -side * 0.36, -0.86, -side * 0.42, -0.94, -side * 0.31, -0.89, side * 0.32, -0.25);
            pen.Line(InkPen.Thin * 0.8, side * 0.28, -0.24, -side * 0.33, -0.87);
            pen.Line(InkPen.Thick * 1.5, side * 0.2, -0.12, side * 0.4, -0.32);
            pen.Line(InkPen.Thick * 1.6, side * 0.3, -0.22, side * 0.4, -0.11);
            pen.Ellipse(InkPen.Thin, InkTone.Gold, side * 0.42, -0.09, 0.035, 0.035);
        }
    }

    /// <summary>A harbour: an anchor.</summary>
    /// <param name="pen">The pen.</param>
    public static void Harbour(InkPen pen)
    {
        pen.Ellipse(InkPen.Thick, InkTone.Paper, 0, -0.82, 0.07, 0.07);
        pen.Line(InkPen.Thick * 1.8, 0, -0.75, 0, -0.06);
        pen.Line(InkPen.Thick * 1.6, -0.17, -0.64, 0.17, -0.64);
        pen.Curve(InkPen.Thick * 1.8, -0.32, -0.32, -0.24, -0.14, 0, -0.04, 0.24, -0.14, 0.32, -0.32);
        pen.Shape(InkPen.Thin, InkTone.Ink, -0.4, -0.27, -0.33, -0.43, -0.22, -0.3);
        pen.Shape(InkPen.Thin, InkTone.Ink, 0.4, -0.27, 0.33, -0.43, 0.22, -0.3);
        pen.Curve(InkPen.Thin * 1.3, 0.06, -0.86, 0.2, -0.8, 0.1, -0.52, -0.1, -0.4, 0.02, -0.24, 0.13, -0.14);
    }

    /// <summary>A circle of standing stones.</summary>
    /// <param name="pen">The pen.</param>
    public static void StandingStones(InkPen pen)
    {
        double[] stones = { -0.12, -0.22, 0.12, -0.23, -0.34, -0.13, 0.33, -0.12, -0.24, 0.01, 0.02, 0.05, 0.25, 0.01 };
        for (int i = 0; i + 1 < stones.Length; i += 2)
        {
            double x = stones[i];
            double y = stones[i + 1];
            double height = pen.Between(0.24, 0.34);
            List<Position> stone = pen.Wobbly(0.01, x - 0.06, y, x - 0.05, y - height, x + 0.03, y - height - 0.03, x + 0.06, y - (height * 0.8), x + 0.07, y);
            pen.Add(stone, InkPen.Thin * 1.3, InkTone.Stone, true);
            BuildingDrawings.Shade(pen, x + 0.015, x + 0.06, y, y - (height * 0.85), 5);
            pen.Line(InkPen.Thin, x + 0.07, y + 0.01, x + 0.14, y + 0.012);
        }
    }
}
