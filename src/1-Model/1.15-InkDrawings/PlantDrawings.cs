// PlantDrawings.cs
//
// WHAT: trees (round, fir, palm), a grove, marsh, grass, fields and
// vineyards, in old-map style: each tree stands alone, with a short trunk,
// a small shadow at its right and a hatched right side.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws trees and fields (see the file header).</summary>
internal static class PlantDrawings
{
    /// <summary>A tree with a round crown.</summary>
    /// <param name="pen">The pen.</param>
    public static void RoundTree(InkPen pen)
    {
        pen.Line(InkPen.Thin, 0.05, 0, 0.3, 0.015);
        pen.Line(InkPen.Thin, 0.08, 0.04, 0.24, 0.045);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.05, 0.01, -0.035, -0.32, 0.045, -0.32, 0.06, 0.01);

        // The crown: a ring of small bumps.
        double radiusX = pen.Between(0.31, 0.37);
        double radiusY = pen.Between(0.36, 0.44);
        double centreY = -0.3 - radiusY;
        const int Bumps = 11;
        List<Position> crown = new List<Position>();
        double turn = pen.Between(0, 1);
        for (int i = 0; i < Bumps * 3; i++)
        {
            double angle = 2 * Math.PI * ((i / 3.0) + turn) / Bumps;
            double reach = i % 3 == 0 ? 0.87 : pen.Between(0.99, 1.07);
            crown.Add(new Position(radiusX * reach * Math.Cos(angle), centreY + (radiusY * reach * Math.Sin(angle))));
        }

        pen.Add(InkPen.Smooth(crown, true), InkPen.Thick, InkTone.Foliage, true);

        // The shaded side: small arcs following the crown's right edge.
        for (int row = 0; row < 11; row++)
        {
            double down = -0.72 + (row * 0.145);
            double edge = Math.Sqrt(Math.Max(0, 1 - (down * down)));
            double right = radiusX * edge * 0.88;
            double left = right - (radiusX * pen.Between(0.4, 0.75) * edge);
            double y = centreY + (radiusY * down);
            pen.Curve(InkPen.Thin, left, y - 0.02, (left + right) / 2, y + 0.02, right, y - 0.025);
        }

        pen.Curve(InkPen.Thin, -0.2, centreY - 0.08, -0.14, centreY - 0.02, -0.08, centreY - 0.07);
        pen.Curve(InkPen.Thin, -0.17, centreY + 0.14, -0.11, centreY + 0.19, -0.04, centreY + 0.13);
    }

    /// <summary>A dead tree.</summary>
    /// <param name="pen">The pen.</param>
    public static void DeadTree(InkPen pen)
    {
        pen.Shape(InkPen.Thin * 1.2, InkTone.Stone, -0.08, 0.01, -0.045, -0.4, 0.035, -0.42, 0.08, 0.01);
        double[] branches =
        {
            -0.01, -0.35, -0.22, -0.62, -0.3, -0.88, 0.0, -0.38, 0.02, -0.72, -0.06, -1.02, 0.01, -0.36, 0.22, -0.58, 0.32, -0.82,
            -0.18, -0.57, -0.33, -0.64, -0.42, -0.62, 0.18, -0.54, 0.34, -0.58, 0.42, -0.68, 0.01, -0.7, 0.1, -0.84, 0.12, -0.98,
        };
        for (int i = 0; i + 5 < branches.Length; i += 6)
        {
            double bend = pen.Between(-0.04, 0.04);
            pen.Curve(i < 18 ? InkPen.Thick * 1.7 : InkPen.Thick, branches[i], branches[i + 1], branches[i + 2] + bend, branches[i + 3], branches[i + 4] + bend, branches[i + 5]);
        }

        BuildingDrawings.Shade(pen, 0.0, 0.05, 0, -0.36, 3);
        pen.Line(InkPen.Thin, 0.07, 0, 0.3, 0.015);
    }

    /// <summary>A cypress: tall and narrow.</summary>
    /// <param name="pen">The pen.</param>
    public static void Cypress(InkPen pen)
    {
        double height = pen.Between(1.15, 1.32);
        pen.Line(InkPen.Thin, 0.04, 0, 0.26, 0.015);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.03, 0.01, -0.03, -0.14, 0.03, -0.14, 0.035, 0.01);
        pen.Blob(InkPen.Thick, InkTone.Foliage, 0, -0.1, -0.13, -0.18, -0.17, -height * 0.4, -0.1, -height * 0.75, 0, -height, 0.1, -height * 0.75, 0.17, -height * 0.4, 0.13, -0.18);
        for (int row = 0; row < 9; row++)
        {
            double y = -0.2 - (row * height * 0.078);
            double edge = 0.15 - (Math.Abs(row - 2) * 0.011);
            pen.Curve(InkPen.Thin, edge * 0.1, y + 0.03, edge * 0.55, y + 0.01, edge * 0.9, y - 0.05);
        }
    }

    /// <summary>A fir tree.</summary>
    /// <param name="pen">The pen.</param>
    public static void Fir(InkPen pen)
    {
        double height = pen.Between(1.0, 1.2);
        pen.Line(InkPen.Thin, 0.05, 0, 0.27, 0.015);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.035, 0.01, -0.03, -0.16, 0.035, -0.16, 0.04, 0.01);

        // Four tiers of branches, each wider than the one above.
        const int Tiers = 4;
        List<Position> left = new List<Position>();
        List<Position> right = new List<Position>();
        for (int tier = 0; tier < Tiers; tier++)
        {
            double low = -height + ((height - 0.13) * (tier + 1) / Tiers);
            double wide = 0.09 + (0.24 * (tier + 1) / Tiers) + pen.Between(-0.015, 0.015);
            left.Add(new Position(-wide, low + 0.02));
            left.Add(new Position(-wide * 0.52, low - 0.03));
            right.Add(new Position(wide, low + 0.02));
            right.Add(new Position(wide * 0.52, low - 0.03));
        }

        List<Position> outline = new List<Position> { new Position(0, -height) };
        outline.AddRange(right);
        outline.RemoveAt(outline.Count - 1);
        left.RemoveAt(left.Count - 1);
        left.Reverse();
        outline.AddRange(left);
        pen.Add(outline, InkPen.Thick * 0.9, InkTone.Foliage, true);
        for (int i = 0; i < 15; i++)
        {
            double y = -height + (height * (0.2 + (i * 0.045)));
            double wide = 0.28 * (y + height) / height;
            pen.Line(InkPen.Thin, 0.02, y - 0.03, wide * pen.Between(0.75, 0.95), y + 0.02);
        }
    }

    /// <summary>A palm tree.</summary>
    /// <param name="pen">The pen.</param>
    public static void Palm(InkPen pen)
    {
        double lean = pen.Between(-0.1, 0.12);
        pen.Line(InkPen.Thin, 0.04, 0, 0.28, 0.015);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.045, 0.01, (lean * 0.4) - 0.03, -0.35, lean - 0.02, -0.72, lean + 0.03, -0.72,
            (lean * 0.4) + 0.035, -0.35, 0.05, 0.01);
        for (int ring = 1; ring < 6; ring++)
        {
            double y = -0.12 * ring;
            double x = lean * ring / 6;
            pen.Line(InkPen.Thin, x - 0.035, y, x + 0.035, y - 0.015);
        }

        double[] tips = { -0.4, -0.56, -0.34, -0.84, -0.12, -1.02, 0.14, -1.02, 0.36, -0.84, 0.42, -0.55 };
        for (int i = 0; i + 1 < tips.Length; i += 2)
        {
            double tipX = lean + tips[i] + pen.Between(-0.03, 0.03);
            double tipY = tips[i + 1];
            double midX = lean + (tips[i] * 0.55);
            double midY = -0.76 + ((tipY + 0.76) * 0.5) - 0.1;
            pen.Blob(InkPen.Thin, InkTone.Foliage, lean, -0.73, midX, midY, tipX, tipY, midX, midY + 0.09);
            pen.Curve(InkPen.Thin, lean, -0.73, midX, midY + 0.045, tipX, tipY);
        }
    }

    /// <summary>Several trees close together.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="firs">True for firs, false for round trees.</param>
    public static void Grove(InkPen pen, bool firs)
    {
        // From the back (north) to the front, so the front trees cover the others.
        double[] places = { -0.12, -0.27, 0.19, -0.25, -0.33, -0.13, 0.04, -0.12, 0.36, -0.1, -0.17, 0, 0.2, 0.01 };
        for (int i = 0; i + 1 < places.Length; i += 2)
        {
            pen.MoveTo(places[i] + pen.Between(-0.03, 0.03), places[i + 1] + pen.Between(-0.02, 0.02), pen.Between(0.33, 0.41));
            if (firs)
            {
                Fir(pen);
            }
            else
            {
                RoundTree(pen);
            }
        }

        pen.MoveTo(0, 0, 1);
    }

    /// <summary>A marsh: level strokes of water and reeds.</summary>
    /// <param name="pen">The pen.</param>
    public static void Marsh(InkPen pen)
    {
        double[] rows = { -0.24, 0.3, -0.12, 0.46, 0, 0.36 };
        for (int i = 0; i + 1 < rows.Length; i += 2)
        {
            double y = rows[i];
            double half = rows[i + 1];
            double gap = pen.Between(-0.1, 0.1);
            pen.Line(InkPen.Thin * 1.3, -half, y, gap - 0.05, y);
            pen.Line(InkPen.Thin * 1.3, gap + 0.05, y, half, y);
            Tuft(pen, gap - 0.17, y);
            Tuft(pen, gap + 0.2, y);
        }
    }

    /// <summary>Tufts of grass.</summary>
    /// <param name="pen">The pen.</param>
    public static void Grass(InkPen pen)
    {
        Tuft(pen, -0.27, -0.13);
        Tuft(pen, 0.05, -0.2);
        Tuft(pen, 0.3, -0.08);
        Tuft(pen, -0.07, 0);
    }

    /// <summary>Ploughed fields: strips of furrows in two directions.</summary>
    /// <param name="pen">The pen.</param>
    public static void Fields(InkPen pen)
    {
        pen.Shape(InkPen.Thin, InkTone.Gold, -0.5, -0.02, -0.34, -0.3, 0.04, -0.33, -0.06, 0);
        pen.Shape(InkPen.Thin, InkTone.Foliage, -0.06, 0, 0.04, -0.33, 0.46, -0.28, 0.5, -0.02);
        for (int i = 1; i < 6; i++)
        {
            double t = i / 6.0;
            pen.Line(InkPen.Thin, -0.5 + (0.44 * t), -0.02 + (0.02 * t), -0.34 + (0.38 * t), -0.3 - (0.03 * t));
            pen.Line(InkPen.Thin, -0.06 + (0.1 * t), -0.33 * t, 0.5 - (0.04 * t), -0.02 - (0.26 * t));
        }
    }

    /// <summary>A vineyard: vines climbing on stakes.</summary>
    /// <param name="pen">The pen.</param>
    public static void Vineyard(InkPen pen)
    {
        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < 4; i++)
            {
                double x = -0.36 + (i * 0.23) + (row * 0.09);
                double y = -0.26 + (row * 0.26);
                pen.Line(InkPen.Thin * 1.3, x, y, x, y - 0.25);
                pen.Curve(InkPen.Thin, x - 0.05, y, x + 0.06, y - 0.06, x - 0.06, y - 0.12, x + 0.05, y - 0.19, x - 0.02, y - 0.24);
                pen.Ellipse(InkPen.Thin, InkTone.Foliage, x + 0.05, y - 0.13, 0.03, 0.024);
                pen.Ellipse(InkPen.Thin, InkTone.Foliage, x - 0.05, y - 0.19, 0.03, 0.024);
            }
        }
    }

    // One tuft: five blades from the same foot.
    private static void Tuft(InkPen pen, double x, double y)
    {
        for (int blade = -2; blade <= 2; blade++)
        {
            double height = 0.15 - (0.022 * Math.Abs(blade)) + pen.Between(-0.015, 0.015);
            pen.Curve(InkPen.Thin, x + (blade * 0.012), y, x + (blade * 0.022), y - (height * 0.55), x + (blade * 0.045), y - height);
        }
    }
}
