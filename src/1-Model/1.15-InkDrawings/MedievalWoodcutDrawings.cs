// MedievalWoodcutDrawings.cs
//
// WHAT: more signs of the Medieval style: low hill, fir, tower, church, great
// city and sea serpent.
//
// WHERE THEY COME FROM: old printed pictures, looked at one by one in the open
// collection of the Metropolitan Museum of Art (metmuseum.org/art/collection):
//   - Ptolemy's "Geography", woodcut maps of 1525 (no. 355761): hills as lone
//     lenses shaded on one side, firs of flat strokes on a short foot,
//     serpents with a coiled tail;
//   - the Nuremberg Chronicle, 1493 (no. 338301): cities as a crowd of square
//     toothed towers, a dome in the middle, behind a wall;
//   - Breydenbach's journey to the Holy Land, 1486 (no. 338312): square
//     towers, churches with a pointed tower at one end.
// The flat colours stay those of the painted maps (MedievalNatureDrawings.cs).

using System;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws medieval signs after printed pictures (see the file header).</summary>
internal static class MedievalWoodcutDrawings
{
    private const double Line = InkPen.Thin * 1.3;

    /// <summary>A low, lone hill, shaded on its right side.</summary>
    /// <param name="pen">The pen.</param>
    public static void Hill(InkPen pen)
    {
        double top = -0.34 + pen.Between(-0.03, 0.03);
        double lean = pen.Between(-0.08, 0.04);
        pen.Blob(Line, InkTone.Relief, -0.48, 0, -0.34, top * 0.55, lean - 0.1, top * 0.97, lean + 0.08, top, 0.32, top * 0.55, 0.48, 0, 0, 0.02);
        for (int i = 0; i < 6; i++)
        {
            // Strokes that follow the slope, shorter towards its foot.
            double x = lean + 0.12 + (i * 0.055);
            double from = top * (0.92 - (i * 0.13));
            pen.Curve(InkPen.Thin, x, from, x + 0.05, from * 0.6, x + 0.07, from * 0.22);
        }
    }

    /// <summary>A fir: flat strokes, wider towards the ground, on a short foot.</summary>
    /// <param name="pen">The pen.</param>
    public static void Fir(InkPen pen)
    {
        const int Rows = 5;
        pen.Shape(InkPen.Thin * 1.6, InkTone.Stone, -0.05, 0, -0.04, -0.26, 0.04, -0.26, 0.05, 0);
        pen.Line(InkPen.Thick, -0.16, 0, 0.16, 0);
        for (int row = 0; row < Rows; row++)
        {
            // The lowest row first: each one is covered a little by the row above it.
            double foot = -0.2 - (row * 0.19);
            double half = 0.42 - (row * 0.07) + pen.Between(-0.02, 0.02);
            pen.Shape(Line, InkTone.Foliage, -half, foot, -half * 0.35, foot - 0.2, 0, foot - 0.3, half * 0.35, foot - 0.2, half, foot,
                half * 0.4, foot - 0.04, 0, foot + 0.02, -half * 0.4, foot - 0.04);
            pen.Line(InkPen.Thin, half * 0.15, foot - 0.12, half * 0.62, foot - 0.05);
        }
    }

    /// <summary>A lone square tower with teeth.</summary>
    /// <param name="pen">The pen.</param>
    public static void Tower(InkPen pen)
    {
        MedievalPlaceDrawings.Tower(pen, 0, 0, 0.62, 1.2, InkTone.Stone);
        MedievalPlaceDrawings.Courses(pen, -0.3, 0.32, -0.5, -0.34);
        MedievalPlaceDrawings.Gate(pen, 0, 0, 0.2, 0.28);
    }

    /// <summary>A church: a long roof seen from the side, a pointed tower at one end.</summary>
    /// <param name="pen">The pen.</param>
    public static void Church(InkPen pen)
    {
        pen.Shape(Line, InkTone.Paper, -0.2, 0, -0.2, -0.3, 0.46, -0.3, 0.46, 0);
        pen.Shape(Line, InkTone.Roof, -0.24, -0.3, -0.14, -0.56, 0.4, -0.56, 0.5, -0.3);
        for (int window = 0; window < 3; window++)
        {
            pen.Line(InkPen.Thin * 2.2, 0.02 + (window * 0.16), -0.09, 0.02 + (window * 0.16), -0.21);
        }

        MedievalPlaceDrawings.Spire(pen, -0.31, 0, 0.3, 0.6, true);
        MedievalPlaceDrawings.Gate(pen, -0.31, 0, 0.13, 0.2);
    }

    /// <summary>A great city: a crowd of towers and gables round a dome, behind a wall with a gate.</summary>
    /// <param name="pen">The pen.</param>
    public static void GreatCity(InkPen pen)
    {
        const InkTone Stone = InkTone.Stone;
        MedievalPlaceDrawings.Dome(pen, 0, -0.34, 0.26, 0.2, InkTone.Water);
        double[] back = { -0.34, 0.34, -0.2, 0.2 };
        foreach (double x in back)
        {
            MedievalPlaceDrawings.Tower(pen, x, -0.26, 0.11, 0.24 + pen.Between(0, 0.12), Stone);
        }

        MedievalPlaceDrawings.Spire(pen, -0.27, -0.18, 0.1, 0.24, true);
        MedievalPlaceDrawings.Spire(pen, 0.27, -0.18, 0.1, 0.22, false);
        double[] houses = { -0.36, -0.15, 0.03, 0.17, 0.37 };
        foreach (double x in houses)
        {
            MedievalPlaceDrawings.House(pen, x, -0.13, 0.15, 0.11 + pen.Between(0, 0.05));
        }

        MedievalPlaceDrawings.Wall(pen, -0.42, 0.42, 0, 0.17);
        double[] towers = { -0.44, -0.16, 0.16, 0.44 };
        foreach (double x in towers)
        {
            MedievalPlaceDrawings.Tower(pen, x, 0, 0.11, 0.27, InkTone.Roof);
        }

        MedievalPlaceDrawings.Gate(pen, 0, 0, 0.12, 0.13);
    }

    /// <summary>A sea serpent: a raised neck, a coil, a pointed tail.</summary>
    /// <param name="pen">The pen.</param>
    public static void Serpent(InkPen pen)
    {
        // The body is a row of flattened rings along a wave, from the tail to the neck.
        const int Rings = 26;
        for (int i = 0; i <= Rings; i++)
        {
            double along = (double)i / Rings;
            double x = 0.44 - (0.74 * along);
            double y = -0.2 - (0.13 * Math.Sin(along * 4 * Math.PI)) - (0.3 * along * along * along);
            double thick = 0.025 + (0.075 * Math.Sin(Math.PI * Math.Min(1, along * 0.85)));
            pen.Ellipse(InkPen.Thin, i % 2 == 0 ? InkTone.Foliage : InkTone.Relief, x, y, 0.035 + (thick * 0.35), thick);
        }

        // The head, with an open mouth, an ear and an eye.
        pen.Shape(Line, InkTone.Foliage, -0.24, -0.6, -0.28, -0.72, -0.36, -0.68, -0.5, -0.63, -0.38, -0.58, -0.49, -0.53, -0.34, -0.48, -0.24, -0.44);
        pen.Ellipse(0, InkTone.Ink, -0.33, -0.63, 0.014, 0.014);
        pen.Line(InkPen.Thin * 1.4, -0.4, -0.58, -0.5, -0.585);
        for (int side = 0; side < 3; side++)
        {
            double x = -0.36 + (side * 0.34);
            pen.Curve(InkPen.Thin * 1.2, x - 0.1, 0, x - 0.04, -0.035, x + 0.02, 0, x + 0.08, -0.035, x + 0.13, 0);
        }
    }
}
