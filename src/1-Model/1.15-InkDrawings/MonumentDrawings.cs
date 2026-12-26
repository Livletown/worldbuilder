// MonumentDrawings.cs
//
// WHAT: more buildings of old maps: abbey, temple, pyramid, port, gallows,
// wayside cross, crown. The common ones are in BuildingDrawings.cs.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws monuments (see the file header).</summary>
internal static class MonumentDrawings
{
    /// <summary>An abbey: a church inside a wall.</summary>
    /// <param name="pen">The pen.</param>
    public static void Abbey(InkPen pen)
    {
        BuildingDrawings.Church(pen, -0.26, -0.12, 0.6);
        BuildingDrawings.House(pen, -0.5, -0.08, 0.27);
        BuildingDrawings.Wall(pen, -0.5, 0.5, 0, 0.15);
        BuildingDrawings.Gate(pen, 0.06, 0, 0.13, 0.13);
        BuildingDrawings.Ground(pen, 0.5);
    }

    /// <summary>A temple with columns.</summary>
    /// <param name="pen">The pen.</param>
    public static void Temple(InkPen pen)
    {
        pen.Shape(InkPen.Thin * 1.3, InkTone.Stone, -0.46, 0, -0.46, -0.06, 0.46, -0.06, 0.46, 0);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.41, -0.06, -0.41, -0.11, 0.41, -0.11, 0.41, -0.06);
        pen.Shape(0, InkTone.Relief, -0.35, -0.11, -0.35, -0.44, 0.35, -0.44, 0.35, -0.11);
        for (int column = 0; column < 6; column++)
        {
            double x = -0.335 + (column * 0.134);
            pen.Shape(InkPen.Thin * 1.1, InkTone.Paper, x - 0.03, -0.11, x - 0.025, -0.44, x + 0.025, -0.44, x + 0.03, -0.11);
            pen.Line(InkPen.Thin * 0.7, x + 0.008, -0.13, x + 0.008, -0.42);
            pen.Line(InkPen.Thin * 0.7, x + 0.018, -0.13, x + 0.017, -0.42);
        }

        pen.Shape(InkPen.Thin * 1.3, InkTone.Stone, -0.42, -0.44, -0.42, -0.5, 0.42, -0.5, 0.42, -0.44);
        pen.Shape(InkPen.Thick, InkTone.Roof, -0.46, -0.5, 0, -0.71, 0.46, -0.5);
        pen.Shape(InkPen.Thin * 0.8, InkTone.Stone, -0.29, -0.53, 0, -0.66, 0.29, -0.53);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, 0, -0.575, 0.032, 0.032);
        BuildingDrawings.Ground(pen, 0.46);
    }

    /// <summary>Two pyramids.</summary>
    /// <param name="pen">The pen.</param>
    public static void Pyramid(InkPen pen)
    {
        One(pen, 0.24, -0.1, 0.5);
        One(pen, -0.1, 0, 0.78);
        BuildingDrawings.Ground(pen, 0.4);
    }

    /// <summary>A port: houses, a quay and a ship's masts.</summary>
    /// <param name="pen">The pen.</param>
    public static void Port(InkPen pen)
    {
        BuildingDrawings.Tower(pen, -0.46, -0.05, 0.17, 0.55, true);
        BuildingDrawings.House(pen, -0.27, -0.08, 0.32);
        BuildingDrawings.House(pen, -0.02, -0.06, 0.27);
        pen.Shape(InkPen.Thin * 1.2, InkTone.Stone, -0.5, 0, -0.5, -0.07, 0.28, -0.07, 0.28, 0);
        for (int stone = 0; stone < 6; stone++)
        {
            double x = -0.42 + (stone * 0.12);
            pen.Line(InkPen.Thin * 0.7, x, -0.07, x, -0.01);
        }

        pen.MoveTo(0.33, 0.05, 0.42);
        SeaDrawings.Boat(pen);
        pen.MoveTo(0, 0, 1);
        SeaDrawings.Ripples(pen, -0.12, 0.04, 0.28, 2);
    }

    /// <summary>A gallows on a mound.</summary>
    /// <param name="pen">The pen.</param>
    public static void Gallows(InkPen pen)
    {
        pen.Blob(InkPen.Thin * 1.4, InkTone.Relief, -0.44, 0.01, -0.3, -0.1, 0, -0.15, 0.28, -0.1, 0.44, 0.01);
        BuildingDrawings.Shade(pen, 0.15, 0.36, 0, -0.09, 5);
        pen.Shape(InkPen.Thin * 1.2, InkTone.Stone, -0.2, -0.11, -0.2, -0.95, -0.14, -0.95, -0.14, -0.12);
        pen.Shape(InkPen.Thin * 1.2, InkTone.Stone, -0.27, -0.95, -0.27, -1.0, 0.3, -1.0, 0.3, -0.95);
        pen.Shape(InkPen.Thin, InkTone.Stone, -0.14, -0.77, 0.03, -0.95, 0.09, -0.95, -0.14, -0.7);
        pen.Line(InkPen.Thin * 1.3, 0.22, -0.95, 0.22, -0.7);
        pen.Ellipse(InkPen.Thin * 1.3, InkTone.None, 0.22, -0.63, 0.045, 0.065);
    }

    /// <summary>A stone cross by the road.</summary>
    /// <param name="pen">The pen.</param>
    public static void WaysideCross(InkPen pen)
    {
        pen.Shape(InkPen.Thin * 1.3, InkTone.Stone, -0.36, 0, -0.36, -0.1, 0.36, -0.1, 0.36, 0);
        pen.Shape(InkPen.Thin * 1.3, InkTone.Stone, -0.23, -0.1, -0.23, -0.2, 0.23, -0.2, 0.23, -0.1);
        pen.Shape(InkPen.Thin * 1.5, InkTone.Stone, -0.07, -0.2, -0.055, -0.72, -0.28, -0.72, -0.28, -0.86, -0.055, -0.86, -0.055, -1.08,
            0.055, -1.08, 0.055, -0.86, 0.28, -0.86, 0.28, -0.72, 0.055, -0.72, 0.07, -0.2);
        BuildingDrawings.Shade(pen, 0.0, 0.05, -0.22, -0.7, 3);
        BuildingDrawings.Ground(pen, 0.36);
    }

    /// <summary>A crown, to mark a capital.</summary>
    /// <param name="pen">The pen.</param>
    public static void Crown(InkPen pen)
    {
        pen.Shape(InkPen.Thick, InkTone.Gold, -0.4, -0.1, -0.48, -0.5, -0.26, -0.3, -0.17, -0.6, 0, -0.34, 0.17, -0.6, 0.26, -0.3, 0.48, -0.5, 0.4, -0.1);
        pen.Shape(InkPen.Thick, InkTone.Roof, -0.4, 0, -0.4, -0.1, 0.4, -0.1, 0.4, 0);
        double[] pearls = { -0.48, -0.53, -0.17, -0.63, 0.17, -0.63, 0.48, -0.53 };
        for (int i = 0; i + 1 < pearls.Length; i += 2)
        {
            pen.Ellipse(InkPen.Thin * 1.3, InkTone.Paper, pearls[i], pearls[i + 1], 0.036, 0.036);
        }

        for (int gem = -2; gem <= 2; gem++)
        {
            double x = gem * 0.15;
            pen.Shape(InkPen.Thin, InkTone.Paper, x - 0.03, -0.05, x, -0.08, x + 0.03, -0.05, x, -0.02);
        }

        BuildingDrawings.Shade(pen, 0.24, 0.4, -0.13, -0.27, 5);
    }

    private static void One(InkPen pen, double x, double y, double width)
    {
        double half = width / 2;
        double height = width * 0.72;
        double edge = x + (half * 0.3);
        pen.Shape(InkPen.Thick, InkTone.Stone, x - half, y, x, y - height, edge, y + 0.03);
        pen.Shape(InkPen.Thick, InkTone.Relief, x, y - height, x + half, y - 0.02, edge, y + 0.03);
        for (int row = 1; row < 9; row++)
        {
            double part = row / 9.0;
            double level = y - height + (height * part);
            pen.Line(InkPen.Thin * 0.6, x - (half * part), level, x + (half * 0.3 * part), level + (0.03 * part));
            pen.Line(InkPen.Thin * 1.1, x + (half * 0.3 * part), level + (0.03 * part), x + (half * part), level - (0.02 * part));
        }
    }
}
