// MedievalPlaceDrawings.cs
//
// WHAT: houses, towns, castles and other places in the Medieval style.
//
// HOW THEY LOOK: a flat front, seen straight on, with no side and no shade.
// Medieval maps classed places by signs rather than by likeness: the Gough
// map (about 1370) has lone houses, houses with spires, town walls and
// castles, and crossed spires for cathedrals (N. Millea, "The Gough Map",
// 2007); the Catalan Atlas (1375) marks Christian cities with a cross and
// the others with a dome (ICA Proceedings 1, 69, 2018). Jerusalem as a ring
// of walls and the labyrinth of Crete are on the Hereford map (about 1300).

using System;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws medieval places (see the file header).</summary>
internal static class MedievalPlaceDrawings
{
    private const double Line = InkPen.Thin * 1.3;

    /// <summary>A village: one house and a spire.</summary>
    /// <param name="pen">The pen.</param>
    public static void Village(InkPen pen)
    {
        Spire(pen, -0.2, 0, 0.26, 0.5, true);
        House(pen, 0.18, 0, 0.56, 0.36);
    }

    /// <summary>A town: houses and spires side by side.</summary>
    /// <param name="pen">The pen.</param>
    public static void Town(InkPen pen)
    {
        Spire(pen, -0.17, -0.04, 0.16, 0.46, true);
        Spire(pen, 0.2, -0.04, 0.14, 0.38, false);
        House(pen, -0.36, 0, 0.27, 0.2);
        House(pen, 0.02, 0, 0.3, 0.24);
        House(pen, 0.37, 0, 0.25, 0.19);
    }

    /// <summary>A walled city: towers and spires behind a round wall with a gate.</summary>
    /// <param name="pen">The pen.</param>
    public static void WalledCity(InkPen pen)
    {
        Spire(pen, -0.02, -0.12, 0.14, 0.44, true);
        Tower(pen, -0.2, -0.12, 0.12, 0.3, InkTone.Stone);
        Spire(pen, 0.19, -0.12, 0.12, 0.28, false);
        House(pen, 0.08, -0.13, 0.15, 0.15);
        House(pen, -0.1, -0.13, 0.13, 0.12);
        // The wall bulges towards us.
        pen.Shape(Line, InkTone.Stone, -0.4, -0.2, -0.2, -0.17, 0, -0.16, 0.2, -0.17, 0.4, -0.2, 0.4, -0.02, 0.2, 0.01, 0, 0.02, -0.2, 0.01, -0.4, -0.02);
        for (int i = 0; i < 9; i++)
        {
            double x = -0.32 + (i * 0.08);
            double top = -0.16 - (0.25 * x * x);
            pen.Shape(InkPen.Thin, InkTone.Stone, x - 0.022, top, x - 0.022, top - 0.045, x + 0.022, top - 0.045, x + 0.022, top);
        }

        Courses(pen, -0.34, 0.34, -0.12, -0.02);
        Gate(pen, 0, 0.018, 0.1, 0.12);
        Tower(pen, -0.41, 0, 0.14, 0.32, InkTone.Roof);
        Tower(pen, 0.41, 0, 0.14, 0.32, InkTone.Roof);
    }

    /// <summary>A city of domes, with a banner.</summary>
    /// <param name="pen">The pen.</param>
    public static void DomedCity(InkPen pen)
    {
        Flag(pen, 0.0, -0.86, 0.26, InkTone.Gold);
        Dome(pen, -0.24, -0.06, 0.24, 0.3, InkTone.Water);
        Dome(pen, 0.24, -0.06, 0.24, 0.3, InkTone.Water);
        Dome(pen, 0, -0.04, 0.32, 0.42, InkTone.Gold);
        Tower(pen, -0.42, 0, 0.12, 0.5, InkTone.Stone);
        Tower(pen, 0.42, 0, 0.12, 0.5, InkTone.Stone);
        Wall(pen, -0.36, 0.36, 0, 0.17);
        Gate(pen, 0, 0, 0.11, 0.12);
    }

    /// <summary>A castle: a high tower of three storeys, each narrower.</summary>
    /// <param name="pen">The pen.</param>
    public static void Castle(InkPen pen)
    {
        Flag(pen, 0, -1.12, 0.32, InkTone.Roof);
        Tower(pen, 0, -0.76, 0.26, 0.34, InkTone.Stone);
        Tower(pen, 0, -0.4, 0.46, 0.36, InkTone.Stone);
        Tower(pen, 0, 0, 0.7, 0.42, InkTone.Stone);
        Gate(pen, 0, 0, 0.18, 0.24);
    }

    /// <summary>A cathedral: a gable between two high spires with crosses.</summary>
    /// <param name="pen">The pen.</param>
    public static void Cathedral(InkPen pen)
    {
        House(pen, 0, 0, 0.62, 0.52);
        pen.Ellipse(Line, InkTone.Gold, 0, -0.46, 0.08, 0.08);
        pen.Line(InkPen.Thin, -0.08, -0.46, 0.08, -0.46);
        pen.Line(InkPen.Thin, 0, -0.54, 0, -0.38);
        Spire(pen, -0.33, 0, 0.26, 0.74, true);
        Spire(pen, 0.33, 0, 0.26, 0.74, true);
    }

    /// <summary>A holy city: a ring of walls seen from above, its towers pointing outwards.</summary>
    /// <param name="pen">The pen.</param>
    public static void HolyCity(InkPen pen)
    {
        const double Middle = -0.46;
        const int Teeth = 24;
        for (int i = 0; i < Teeth; i++)
        {
            // Every third tooth is a tower.
            double angle = 2 * Math.PI * i / Teeth;
            bool tower = i % 3 == 0;
            Outwards(pen, Middle, angle, 0.34, tower ? 0.41 : 0.39, tower ? 0.045 : 0.024, InkTone.Stone);
            if (tower)
            {
                Roof(pen, Middle, angle, 0.41, 0.5, 0.06);
            }
        }

        pen.Ellipse(Line, InkTone.Stone, 0, Middle, 0.36, 0.36);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, 0, Middle, 0.27, 0.27);
        pen.Ellipse(InkPen.Thin, InkTone.Paper, 0, Middle, 0.22, 0.22);
        for (int i = 0; i < 8; i++)
        {
            double angle = (2 * Math.PI * i / 8) + (Math.PI / 8);
            pen.Ellipse(InkPen.Thin * 0.7, InkTone.Ink, 0.315 * Math.Cos(angle), Middle + (0.315 * Math.Sin(angle)), 0.014, 0.014);
        }

        pen.Shape(InkPen.Thin, InkTone.Roof, -0.035, Middle + 0.16, -0.035, Middle + 0.035, -0.13, Middle + 0.035, -0.13, Middle - 0.035, -0.035, Middle - 0.035,
            -0.035, Middle - 0.16, 0.035, Middle - 0.16, 0.035, Middle - 0.035, 0.13, Middle - 0.035, 0.13, Middle + 0.035, 0.035, Middle + 0.035, 0.035, Middle + 0.16);
    }

    /// <summary>A labyrinth: walls in rings, each with one opening.</summary>
    /// <param name="pen">The pen.</param>
    public static void Labyrinth(InkPen pen)
    {
        const double Middle = -0.48;
        pen.Ellipse(0, InkTone.Paper, 0, Middle, 0.48, 0.48);
        for (int ring = 0; ring < 6; ring++)
        {
            double radius = 0.48 - (ring * 0.072);
            double opening = ring % 2 == 0 ? Math.PI / 2 : -Math.PI / 2;
            double gap = 0.05 / radius;
            double[] points = new double[2 * 41];
            for (int i = 0; i <= 40; i++)
            {
                double angle = opening + gap + ((2 * (Math.PI - gap)) * i / 40);
                points[i * 2] = radius * Math.Cos(angle);
                points[(i * 2) + 1] = Middle + (radius * Math.Sin(angle));
            }

            pen.Line(InkPen.Thick * 1.4, points);
            if (ring < 5)
            {
                // A wall across the passage, beside the opening of the next ring.
                double wall = -opening + ((ring % 2 == 0 ? 1 : -1) * (gap + 0.12));
                double inside = radius - 0.072;
                pen.Line(InkPen.Thick * 1.4, radius * Math.Cos(wall), Middle + (radius * Math.Sin(wall)), inside * Math.Cos(wall), Middle + (inside * Math.Sin(wall)));
            }
        }

        pen.Ellipse(InkPen.Thin, InkTone.Roof, 0, Middle, 0.045, 0.045);
    }

    /// <summary>A lord's tent, striped, with a golden ball.</summary>
    /// <param name="pen">The pen.</param>
    public static void Tent(InkPen pen)
    {
        for (int i = 0; i < 6; i++)
        {
            // Stripes: six slices from the top to the foot.
            double left = -0.45 + (i * 0.15);
            double edge = left * 0.92;
            pen.Shape(InkPen.Thin, i % 2 == 0 ? InkTone.Roof : InkTone.Gold, edge, 0, left, -0.5, left + 0.15, -0.5, (left + 0.15) * 0.92, 0);
            pen.Shape(InkPen.Thin, i % 2 == 0 ? InkTone.Gold : InkTone.Roof, left * 1.08, -0.5, 0, -1.02, (left + 0.15) * 1.08, -0.5);
        }

        for (int i = 0; i < 6; i++)
        {
            double x = -0.405 + (i * 0.162);
            pen.Blob(InkPen.Thin, InkTone.Paper, x - 0.08, -0.52, x + 0.08, -0.52, x + 0.06, -0.45, x, -0.42, x - 0.06, -0.45);
        }

        pen.Shape(InkPen.Thin, InkTone.Ink, -0.1, 0, 0, -0.42, 0.1, 0);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, 0, -1.06, 0.05, 0.05);
    }

    /// <summary>A banner on its pole, striped, to say who rules a place.</summary>
    /// <param name="pen">The pen.</param>
    public static void Banner(InkPen pen)
    {
        pen.Shape(Line, InkTone.Stone, -0.34, 0, -0.33, -1.4, -0.28, -1.4, -0.27, 0);
        pen.Ellipse(Line, InkTone.Gold, -0.305, -1.44, 0.05, 0.05);
        for (int stripe = 0; stripe < 5; stripe++)
        {
            double top = -1.34 + (stripe * 0.12);
            double sag = pen.Between(-0.01, 0.01);
            double end = stripe == 2 ? 0.24 : stripe == 1 || stripe == 3 ? 0.36 : 0.48;
            pen.Shape(InkPen.Thin, stripe % 2 == 0 ? InkTone.Gold : InkTone.Roof, -0.28, top, 0.1, top + 0.03 + sag, end, top,
                end, top + 0.12, 0.1, top + 0.15 + sag, -0.28, top + 0.12);
        }
    }

    // The parts below are shared with MedievalWoodcutDrawings.cs.

    // The front of a house: a wall and a pointed gable.
    internal static void House(InkPen pen, double x, double y, double width, double wall)
    {
        double half = width / 2;
        pen.Shape(Line, InkTone.Paper, x - half, y, x - half, y - wall, x + half, y - wall, x + half, y);
        pen.Shape(Line, InkTone.Roof, x - (half * 1.15), y - wall, x, y - wall - (width * 0.62), x + (half * 1.15), y - wall);
        Gate(pen, x, y, width * 0.26, wall * 0.62);
    }

    // A slim tower with a long pointed roof, and a cross or a ball on it.
    internal static void Spire(InkPen pen, double x, double y, double width, double wall, bool cross)
    {
        double half = width / 2;
        double top = y - wall - (width * 1.9);
        pen.Shape(Line, InkTone.Paper, x - half, y, x - half, y - wall, x + half, y - wall, x + half, y);
        pen.Shape(Line, InkTone.Water, x - (half * 1.2), y - wall, x, top, x + (half * 1.2), y - wall);
        pen.Line(InkPen.Thin * 2.2, x, y - (wall * 0.55), x, y - (wall * 0.8));
        if (cross)
        {
            BuildingDrawings.Cross(pen, x, top, width * 0.6);
        }
        else
        {
            pen.Ellipse(InkPen.Thin, InkTone.Gold, x, top, width * 0.13, width * 0.13);
        }
    }

    // A tower with three teeth and one window.
    internal static void Tower(InkPen pen, double x, double y, double width, double height, InkTone tone)
    {
        double half = width / 2;
        double head = half * 1.2;
        double top = y - height;
        double lip = width * 0.22;
        pen.Shape(Line, tone, x - half, y, x - half, top + lip, x + half, top + lip, x + half, y);
        pen.Shape(Line, tone, x - head, top + lip, x - head, top - lip, x - (head * 0.6), top - lip, x - (head * 0.6), top, x - (head * 0.2), top, x - (head * 0.2), top - lip,
            x + (head * 0.2), top - lip, x + (head * 0.2), top, x + (head * 0.6), top, x + (head * 0.6), top - lip, x + head, top - lip, x + head, top + lip);
        pen.Line(InkPen.Thin * 2, x, y - (height * 0.5), x, y - (height * 0.62));
    }

    // A round tower under a dome that swells and ends in a point.
    internal static void Dome(InkPen pen, double x, double y, double width, double wall, InkTone tone)
    {
        double half = width / 2;
        double foot = y - wall;
        pen.Shape(Line, InkTone.Paper, x - half, y, x - half, foot, x + half, foot, x + half, y);
        pen.Blob(Line, tone, x - (half * 0.9), foot, x - (half * 1.15), foot - (half * 0.6), x - (half * 0.62), foot - (half * 1.3), x, foot - (half * 2.05),
            x + (half * 0.62), foot - (half * 1.3), x + (half * 1.15), foot - (half * 0.6), x + (half * 0.9), foot);
        pen.Line(InkPen.Thin * 1.5, x - half, foot, x + half, foot);
        for (int side = -1; side <= 1; side++)
        {
            pen.Line(InkPen.Thin * 2, x + (side * half * 0.55), y - (wall * 0.62), x + (side * half * 0.55), y - (wall * 0.84));
        }
    }

    internal static void Wall(InkPen pen, double left, double right, double y, double height)
    {
        int teeth = (int)((right - left) / 0.09);
        double step = (right - left) / teeth;
        for (int i = 0; i < teeth; i++)
        {
            double x = left + (i * step) + (step * 0.2);
            pen.Shape(InkPen.Thin, InkTone.Stone, x, y - height + 0.01, x, y - height - 0.045, x + (step * 0.6), y - height - 0.045, x + (step * 0.6), y - height + 0.01);
        }

        pen.Shape(Line, InkTone.Stone, left, y, left, y - height, right, y - height, right, y);
        Courses(pen, left, right, y - (height * 0.75), y - (height * 0.2));
    }

    // Rows of stones, all drawn: a scribe is more patient than an engraver.
    internal static void Courses(InkPen pen, double left, double right, double top, double bottom)
    {
        for (int row = 0; row < 3; row++)
        {
            double y = top + ((bottom - top) * row / 2);
            for (double x = left + 0.03 + (row % 2 * 0.045); x < right - 0.05; x += 0.09)
            {
                pen.Line(InkPen.Thin * 0.7, x, y, x + 0.05, y);
            }
        }
    }

    internal static void Gate(InkPen pen, double x, double y, double width, double height)
    {
        double half = width / 2;
        pen.Blob(InkPen.Thin * 0.6, InkTone.Ink, x - half, y, x - half, y - (height * 0.6), x, y - height, x + half, y - (height * 0.6), x + half, y, x, y);
    }

    // A pole with a small pointed flag.
    private static void Flag(InkPen pen, double x, double y, double length, InkTone tone)
    {
        pen.Line(InkPen.Thin * 1.5, x, y + 0.12, x, y - 0.2);
        pen.Shape(InkPen.Thin, tone, x, y - 0.2, x + length, y - 0.12, x, y - 0.03);
    }

    // A pointed roof at the end of such a block.
    private static void Roof(InkPen pen, double middleY, double angle, double from, double to, double half)
    {
        double alongX = Math.Cos(angle);
        double alongY = Math.Sin(angle);
        pen.Shape(InkPen.Thin, InkTone.Roof, (alongX * from) + (alongY * half), middleY + (alongY * from) - (alongX * half), alongX * to, middleY + (alongY * to),
            (alongX * from) - (alongY * half), middleY + (alongY * from) + (alongX * half));
    }

    // A small block standing on a circle and pointing away from its middle.
    private static void Outwards(InkPen pen, double middleY, double angle, double from, double to, double half, InkTone tone)
    {
        double alongX = Math.Cos(angle);
        double alongY = Math.Sin(angle);
        double sideX = -alongY * half;
        double sideY = alongX * half;
        pen.Shape(InkPen.Thin, tone, (alongX * from) - sideX, middleY + (alongY * from) - sideY, (alongX * to) - sideX, middleY + (alongY * to) - sideY,
            (alongX * to) + sideX, middleY + (alongY * to) + sideY, (alongX * from) + sideX, middleY + (alongY * from) + sideY);
    }
}
