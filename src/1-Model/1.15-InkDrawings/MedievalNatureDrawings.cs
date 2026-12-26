// MedievalNatureDrawings.cs
//
// WHAT: mountains, hills and trees in the Medieval style.
//
// HOW THEY LOOK: no shading and no hatching, unlike ReliefDrawings.cs: flat
// colours inside a firm outline. A mountain is a heap of scales; a range is
// a row of hillocks (Majorcan charts even draw the Danube as "a chain of
// links or hillocks": "Majorcan cartographic school", Wikipedia, read in
// December 2026).
// Trees are a stem with a few round heads of leaves.

using System;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws medieval mountains and trees (see the file header).</summary>
internal static class MedievalNatureDrawings
{
    /// <summary>A mountain: rows of pointed scales, narrower towards the top.</summary>
    /// <param name="pen">The pen.</param>
    public static void Mountain(InkPen pen)
    {
        Heap(pen, new[] { 1, 2, 3, 4 }, 0.23, 0.36, 0.17, true);
    }

    /// <summary>Hills: a low heap of round scales.</summary>
    /// <param name="pen">The pen.</param>
    public static void Hills(InkPen pen)
    {
        Heap(pen, new[] { 2, 3 }, 0.3, 0.25, 0.14, false);
    }

    /// <summary>A chain of hillocks, one beside the other.</summary>
    /// <param name="pen">The pen.</param>
    public static void Ridge(InkPen pen)
    {
        for (int i = 0; i < 7; i++)
        {
            double x = -0.42 + (i * 0.14);
            Scale(pen, x, 0, 0.17, pen.Between(0.13, 0.17), i % 2 == 0 ? InkTone.Foliage : InkTone.Relief, false);
        }
    }

    /// <summary>A tree: a stem that parts in three, each with a round head of leaves.</summary>
    /// <param name="pen">The pen.</param>
    public static void Tree(InkPen pen)
    {
        double lean = pen.Between(-0.04, 0.04);
        pen.Shape(InkPen.Thin * 1.6, InkTone.Stone, -0.06, 0, -0.03, -0.5, 0.03, -0.5, 0.06, 0);
        pen.Curve(InkPen.Thick * 1.6, 0, -0.45, -0.12, -0.52, -0.22, -0.62);
        pen.Curve(InkPen.Thick * 1.6, 0, -0.45, 0.12, -0.52, 0.22, -0.62);
        LeafHead(pen, -0.26, -0.68, 0.19);
        LeafHead(pen, 0.26, -0.68, 0.19);
        LeafHead(pen, lean, -0.98, 0.24);
    }

    /// <summary>A palm: a ringed stem under seven long leaves.</summary>
    /// <param name="pen">The pen.</param>
    public static void Palm(InkPen pen)
    {
        pen.Shape(InkPen.Thin * 1.6, InkTone.Stone, -0.06, 0, -0.035, -0.85, 0.035, -0.85, 0.06, 0);
        for (int ring = 1; ring < 8; ring++)
        {
            pen.Line(InkPen.Thin, -0.05, -ring * 0.1, 0, (-ring * 0.1) + 0.03, 0.05, -ring * 0.1);
        }

        for (int i = 0; i < 7; i++)
        {
            double angle = Math.PI * (-0.02 + (i * 1.04 / 6)) + pen.Between(-0.05, 0.05);
            double x = 0.44 * Math.Cos(angle);
            double y = -0.88 - (0.42 * Math.Sin(angle));
            double sideX = 0.075 * Math.Sin(angle);
            double sideY = 0.075 * Math.Cos(angle);
            pen.Blob(InkPen.Thin * 1.4, InkTone.Foliage, 0, -0.86, (x * 0.55) + sideX, -0.86 + ((y + 0.86) * 0.62) + sideY, x, y + 0.03,
                (x * 0.55) - sideX, -0.86 + ((y + 0.86) * 0.62) - sideY);
        }

        pen.Ellipse(InkPen.Thin * 1.4, InkTone.Roof, -0.07, -0.8, 0.045, 0.045);
        pen.Ellipse(InkPen.Thin * 1.4, InkTone.Roof, 0.07, -0.8, 0.045, 0.045);
    }

    /// <summary>A wood: a few trees with a single round head.</summary>
    /// <param name="pen">The pen.</param>
    public static void Wood(InkPen pen)
    {
        double[] places = { -0.2, -0.2, 0.18, -0.22, -0.36, 0, 0.36, -0.01, 0, 0 };
        for (int i = 0; i + 1 < places.Length; i += 2)
        {
            double x = places[i] + pen.Between(-0.02, 0.02);
            double y = places[i + 1];
            pen.Line(InkPen.Thick * 1.3, x, y, x, y - 0.16);
            LeafHead(pen, x, y - 0.27, 0.13);
        }
    }

    // Rows of scales, the furthest (highest) row first so that nearer ones cover it.
    private static void Heap(InkPen pen, int[] rows, double width, double height, double step, bool pointed)
    {
        for (int row = 0; row < rows.Length; row++)
        {
            double foot = -(rows.Length - 1 - row) * step;
            for (int i = 0; i < rows[row]; i++)
            {
                double x = (i - ((rows[row] - 1) / 2.0)) * width * 0.94;
                InkTone tone = (row + i) % 3 == 0 ? InkTone.Stone : (row + i) % 3 == 1 ? InkTone.Relief : InkTone.Foliage;
                Scale(pen, x + pen.Between(-0.012, 0.012), foot, width * 1.12, height * pen.Between(0.92, 1.05), tone, pointed);
            }
        }
    }

    // One scale: a round or pointed arch, with a second arch inside it.
    private static void Scale(InkPen pen, double x, double foot, double width, double height, InkTone tone, bool pointed)
    {
        double half = width / 2;
        double shoulder = pointed ? 0.6 : 0.88;
        pen.Blob(InkPen.Thin * 1.3, tone, x - half, foot, x - (half * 0.86), foot - (height * 0.45), x - (half * (pointed ? 0.42 : 0.55)), foot - (height * shoulder),
            x, foot - height, x + (half * (pointed ? 0.42 : 0.55)), foot - (height * shoulder), x + (half * 0.86), foot - (height * 0.45), x + half, foot, x, foot + 0.012);
        pen.Curve(InkPen.Thin * 0.8, x - (half * 0.5), foot - (height * 0.18), x - (half * 0.34), foot - (height * 0.52), x, foot - (height * 0.68),
            x + (half * 0.34), foot - (height * 0.52), x + (half * 0.5), foot - (height * 0.18));
    }

    // A round head of leaves: a scalloped edge and a few leaves inside.
    private static void LeafHead(InkPen pen, double x, double y, double radius)
    {
        const int Lobes = 8;
        double turn = pen.Between(0, 1);
        double[] edge = new double[Lobes * 4];
        for (int i = 0; i < Lobes * 2; i++)
        {
            double angle = turn + (Math.PI * i / Lobes);
            double reach = radius * (i % 2 == 0 ? 1.04 : 0.84);
            edge[i * 2] = x + (reach * Math.Cos(angle));
            edge[(i * 2) + 1] = y + (reach * Math.Sin(angle));
        }

        pen.Blob(InkPen.Thin * 1.3, InkTone.Foliage, edge);
        for (int leaf = 0; leaf < 5; leaf++)
        {
            double angle = turn + (2 * Math.PI * leaf / 5);
            double leafX = x + (radius * 0.45 * Math.Cos(angle));
            double leafY = y + (radius * 0.45 * Math.Sin(angle));
            pen.Curve(InkPen.Thin, leafX - (radius * 0.16), leafY, leafX, leafY - (radius * 0.16), leafX + (radius * 0.16), leafY);
        }
    }
}
