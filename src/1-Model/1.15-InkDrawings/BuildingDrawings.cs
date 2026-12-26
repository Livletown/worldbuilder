// BuildingDrawings.cs
//
// WHAT: the parts every settlement is built from: a house, a church, a
// round or square tower, a castle, a stretch of wall; and the settlements
// themselves (hamlet, village, town, city).
//
// OBSERVED: old maps show a place as a small cluster seen from the front:
// pointed towers with a ball or cross, gabled houses, walls with
// battlements, red roofs when the map is coloured by hand.

using System;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws buildings and settlements (see the file header).</summary>
internal static class BuildingDrawings
{
    /// <summary>A house: its gable at the left, its long side and red roof at the right.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="x">Its left foot.</param>
    /// <param name="y">The ground.</param>
    /// <param name="size">Its whole width.</param>
    public static void House(InkPen pen, double x, double y, double size)
    {
        double gable = size * 0.42;
        double wall = size * 0.36;
        double top = size * 0.78;
        double right = x + size;
        pen.Shape(InkPen.Thin, InkTone.Paper, x, y, x, y - wall, x + (gable / 2), y - top, x + gable, y - wall, x + gable, y);
        pen.Shape(InkPen.Thin, InkTone.Stone, x + gable, y, x + gable, y - wall, right, y - wall, right, y);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, x + (gable / 2), y - top, x + gable, y - wall, right, y - wall, right - (size * 0.17), y - top);
        pen.Shape(InkPen.Thin * 0.7, InkTone.Ink, x + (gable * 0.36), y, x + (gable * 0.36), y - (wall * 0.6), x + (gable * 0.64), y - (wall * 0.6), x + (gable * 0.64), y);
        for (int i = 1; i < 4; i++)
        {
            // The long side lies in the shade: upright strokes.
            double strokeX = x + gable + ((size - gable) * i / 4);
            pen.Line(InkPen.Thin * 0.7, strokeX, y - 0.004, strokeX, y - (wall * 0.75));
        }
    }

    /// <summary>A church: a nave and a bell tower with a pointed roof and a cross.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="x">Its left foot.</param>
    /// <param name="y">The ground.</param>
    /// <param name="size">Its whole width.</param>
    public static void Church(InkPen pen, double x, double y, double size)
    {
        double towerWidth = size * 0.3;
        double towerHeight = size * 0.85;
        double spire = size * 1.45;
        double naveWall = size * 0.36;
        double naveTop = size * 0.72;
        double middle = x + (towerWidth / 2);
        double right = x + size;
        pen.Shape(InkPen.Thin, InkTone.Stone, x + towerWidth, y, x + towerWidth, y - naveWall, right, y - naveWall, right, y);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, x + towerWidth, y - naveTop, x + towerWidth, y - naveWall, right, y - naveWall, right - (size * 0.12), y - naveTop);
        for (int i = 1; i < 4; i++)
        {
            double windowX = x + towerWidth + ((size - towerWidth) * i / 4);
            pen.Line(InkPen.Thin * 1.6, windowX, y - (naveWall * 0.25), windowX, y - (naveWall * 0.7));
        }

        pen.Shape(InkPen.Thin, InkTone.Paper, x, y, x, y - towerHeight, x + towerWidth, y - towerHeight, x + towerWidth, y);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, x - (size * 0.03), y - towerHeight, middle, y - spire, x + towerWidth + (size * 0.03), y - towerHeight);
        Shade(pen, x + (towerWidth * 0.62), x + towerWidth, y, y - towerHeight, 6);
        pen.Line(InkPen.Thin * 1.6, x + (towerWidth * 0.35), y - (towerHeight * 0.72), x + (towerWidth * 0.35), y - (towerHeight * 0.86));
        pen.Shape(InkPen.Thin * 0.7, InkTone.Ink, x + (towerWidth * 0.22), y, x + (towerWidth * 0.22), y - (size * 0.18), x + (towerWidth * 0.52), y - (size * 0.18), x + (towerWidth * 0.52), y);
        Cross(pen, middle, y - spire, size * 0.2);
    }

    /// <summary>A tower with battlements, or with a pointed roof.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="x">Its left foot.</param>
    /// <param name="y">The ground.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height without the roof.</param>
    /// <param name="roof">True for a pointed roof.</param>
    public static void Tower(InkPen pen, double x, double y, double width, double height, bool roof)
    {
        double head = width * 0.14;
        double headHeight = Math.Min(height * 0.2, width * 0.5);
        double top = y - height;
        pen.Shape(InkPen.Thin * 1.2, InkTone.Stone, x, y, x, top + headHeight, x + width, top + headHeight, x + width, y);
        pen.Shape(InkPen.Thin * 1.2, InkTone.Stone, x - head, top + headHeight, x - head, top, x + width + head, top, x + width + head, top + headHeight);
        if (roof)
        {
            pen.Shape(InkPen.Thin * 1.3, InkTone.Roof, x - (head * 1.5), top, x + (width / 2), top - (width * 1.35), x + width + (head * 1.5), top);
            pen.Line(InkPen.Thin, x + (width * 0.62), top - (width * 0.8), x + (width * 0.85), top - 0.01);
            pen.Line(InkPen.Thin, x + (width * 0.54), top - (width * 1.0), x + (width * 0.6), top - 0.01);
        }
        else
        {
            double whole = width + (2 * head);
            for (int i = 0; i < 3; i++)
            {
                double left = x - head + (whole * i * 0.375);
                pen.Shape(InkPen.Thin, InkTone.Stone, left, top + 0.002, left, top - (headHeight * 0.55), left + (whole * 0.25), top - (headHeight * 0.55), left + (whole * 0.25), top + 0.002);
            }
        }

        Shade(pen, x + (width * 0.6), x + width, y, top + headHeight, (int)Math.Clamp(height / 0.07, 3, 14));
        pen.Line(InkPen.Thin * 1.8, x + (width * 0.36), y - (height * 0.5), x + (width * 0.36), y - (height * 0.62));
    }

    /// <summary>A wall with battlements.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="left">Its left end.</param>
    /// <param name="right">Its right end.</param>
    /// <param name="y">The ground.</param>
    /// <param name="height">Its height.</param>
    public static void Wall(InkPen pen, double left, double right, double y, double height)
    {
        pen.Shape(InkPen.Thin * 1.2, InkTone.Stone, left, y, left, y - height, right, y - height, right, y);
        int teeth = Math.Max(2, (int)((right - left) / 0.07));
        double step = (right - left) / teeth;
        for (int i = 0; i < teeth; i++)
        {
            double x = left + (i * step) + (step * 0.2);
            pen.Shape(InkPen.Thin * 0.9, InkTone.Stone, x, y - height + 0.002, x, y - height - 0.03, x + (step * 0.55), y - height - 0.03, x + (step * 0.55), y - height + 0.002);
        }

        for (int i = 0; i < teeth; i++)
        {
            // A few courses of stone, not every one: an engraver only hints at them.
            double x = pen.Between(left, right - 0.05);
            double stoneY = y - pen.Between(0.02, height * 0.85);
            pen.Line(InkPen.Thin * 0.7, x, stoneY, x + 0.035, stoneY);
        }
    }

    /// <summary>A castle: a high keep, a wall with a gate and two towers.</summary>
    /// <param name="pen">The pen.</param>
    public static void Castle(InkPen pen)
    {
        Tower(pen, -0.13, -0.05, 0.24, 0.72, false);
        Flag(pen, -0.01, -0.83, 0.16);
        Wall(pen, -0.36, 0.36, 0, 0.24);
        Gate(pen, 0, 0, 0.13, 0.17);
        Tower(pen, -0.45, 0.01, 0.17, 0.42, true);
        Tower(pen, 0.28, 0.01, 0.17, 0.42, true);
        Ground(pen, 0.45);
    }

    /// <summary>Three houses.</summary>
    /// <param name="pen">The pen.</param>
    public static void Hamlet(InkPen pen)
    {
        House(pen, -0.17 + pen.Between(-0.04, 0.04), -0.2, 0.34);
        House(pen, -0.46, 0, 0.38);
        House(pen, 0.06, 0.02, 0.4);
        Ground(pen, 0.44);
    }

    /// <summary>A church among houses.</summary>
    /// <param name="pen">The pen.</param>
    public static void Village(InkPen pen)
    {
        House(pen, 0.14, -0.17, 0.28);
        Church(pen, -0.2, -0.08, 0.38);
        House(pen, -0.48, -0.03, 0.28);
        House(pen, -0.13 + pen.Between(-0.03, 0.03), 0.06, 0.27);
        House(pen, 0.2, 0.03, 0.29);
        Ground(pen, 0.47);
    }

    /// <summary>A walled town.</summary>
    /// <param name="pen">The pen.</param>
    public static void Town(InkPen pen)
    {
        Church(pen, -0.1, -0.22, 0.32);
        House(pen, -0.36, -0.17, 0.24);
        House(pen, 0.17, -0.18, 0.24);
        House(pen, -0.17, -0.13, 0.22);
        House(pen, 0.05, -0.12, 0.22);
        Wall(pen, -0.42, 0.42, 0, 0.16);
        Gate(pen, 0, 0, 0.11, 0.12);
        Tower(pen, -0.48, 0.01, 0.12, 0.3, true);
        Tower(pen, 0.36, 0.01, 0.12, 0.3, true);
        Ground(pen, 0.48);
    }

    /// <summary>A great city: several towers, a cathedral, a long wall.</summary>
    /// <param name="pen">The pen.</param>
    public static void City(InkPen pen)
    {
        Tower(pen, 0.2, -0.24, 0.1, 0.42, true);
        Tower(pen, -0.34, -0.24, 0.1, 0.36, false);
        Church(pen, -0.17, -0.25, 0.36);
        House(pen, -0.42, -0.19, 0.2);
        House(pen, 0.27, -0.19, 0.18);
        House(pen, -0.23, -0.16, 0.19);
        House(pen, 0.0, -0.17, 0.2);
        House(pen, -0.36, -0.12, 0.17);
        House(pen, 0.17, -0.12, 0.18);
        House(pen, -0.1, -0.11, 0.17);
        Wall(pen, -0.45, 0.45, 0, 0.13);
        Tower(pen, -0.5, 0.01, 0.1, 0.27, true);
        Tower(pen, -0.13, 0.015, 0.08, 0.22, false);
        Tower(pen, 0.05, 0.015, 0.08, 0.22, false);
        Gate(pen, 0, 0, 0.08, 0.1);
        Tower(pen, 0.4, 0.01, 0.1, 0.27, true);
        Ground(pen, 0.5);
    }

    /// <summary>A flag on a pole, flying to the right.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="x">The pole.</param>
    /// <param name="y">The pole's foot.</param>
    /// <param name="height">The pole's height.</param>
    public static void Flag(InkPen pen, double x, double y, double height)
    {
        pen.Line(InkPen.Thin, x, y, x, y - height);
        pen.Shape(InkPen.Thin, InkTone.Roof, x, y - height, x + (height * 0.45), y - (height * 0.9), x + (height * 0.9), y - (height * 0.95),
            x + (height * 0.7), y - (height * 0.72), x + (height * 0.9), y - (height * 0.5), x + (height * 0.45), y - (height * 0.46), x, y - (height * 0.55));
    }

    /// <summary>An arched gate.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="x">Its middle.</param>
    /// <param name="y">The ground.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height.</param>
    public static void Gate(InkPen pen, double x, double y, double width, double height)
    {
        double half = width / 2;
        pen.Shape(InkPen.Thin, InkTone.Ink, x - half, y, x - half, y - (height * 0.55), x - (half * 0.6), y - (height * 0.88), x, y - height,
            x + (half * 0.6), y - (height * 0.88), x + half, y - (height * 0.55), x + half, y);
    }

    /// <summary>A small cross on top of a roof.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="x">Its middle.</param>
    /// <param name="y">Its foot.</param>
    /// <param name="height">Its height.</param>
    public static void Cross(InkPen pen, double x, double y, double height)
    {
        pen.Line(InkPen.Thin * 1.2, x, y + 0.01, x, y - height);
        pen.Line(InkPen.Thin * 1.2, x - (height * 0.3), y - (height * 0.62), x + (height * 0.3), y - (height * 0.62));
    }

    /// <summary>The shaded side of a wall: short level strokes.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="left">Where the strokes start.</param>
    /// <param name="right">Where they end.</param>
    /// <param name="bottom">The lowest.</param>
    /// <param name="top">The highest.</param>
    /// <param name="count">How many.</param>
    public static void Shade(InkPen pen, double left, double right, double bottom, double top, int count)
    {
        for (int i = 1; i <= count; i++)
        {
            double y = bottom + ((top - bottom) * i / (count + 1));
            double start = left + ((right - left) * pen.Between(-0.15, 0.25));
            pen.Line(InkPen.Thin * 0.8, start, y, right, y);
        }
    }

    /// <summary>A few loose strokes on the ground at the right.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="right">Where the building ends.</param>
    public static void Ground(InkPen pen, double right)
    {
        for (int i = 0; i < 3; i++)
        {
            double x = right + pen.Between(-0.06, 0.03);
            pen.Line(InkPen.Thin, x, 0.02 + (i * 0.022), x + 0.1 - (i * 0.02), 0.02 + (i * 0.022));
        }
    }
}
