// MedievalFigureDrawings.cs
//
// WHAT: the people of medieval maps: a king on his cushion, and two of the
// strange peoples said to live at the edge of the world.
//
// WHERE THEY COME FROM: "sceptred and stately potentates" sit all over the
// Catalan Atlas (1375; ICA Proceedings 1, 69, 2018). The men with their face
// on the chest (Blemmyes) and those who shade themselves with their only
// foot (Sciapods) come from Pliny's Natural History, book 7, and are drawn on
// the Hereford map (about 1300).

using System;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Draws medieval figures (see the file header).</summary>
internal static class MedievalFigureDrawings
{
    private const double Line = InkPen.Thin * 1.3;

    /// <summary>A king seated on a cushion, with crown and sceptre.</summary>
    /// <param name="pen">The pen.</param>
    public static void King(InkPen pen)
    {
        // The cushion, then the crossed legs under the robe, then the body.
        pen.Blob(Line, InkTone.Gold, -0.46, -0.06, -0.4, -0.16, 0, -0.15, 0.4, -0.16, 0.46, -0.06, 0.4, 0.01, 0, 0, -0.4, 0.01);
        pen.Blob(Line, InkTone.Water, -0.42, -0.16, -0.34, -0.36, -0.12, -0.42, 0.12, -0.42, 0.34, -0.36, 0.42, -0.16, 0.2, -0.1, 0, -0.14, -0.2, -0.1);
        pen.Curve(InkPen.Thin, -0.3, -0.16, -0.1, -0.26, 0.05, -0.16);
        pen.Curve(InkPen.Thin, 0.3, -0.18, 0.12, -0.28, 0, -0.24);
        pen.Blob(Line, InkTone.Roof, -0.2, -0.36, -0.24, -0.62, -0.13, -0.76, 0, -0.78, 0.13, -0.76, 0.24, -0.62, 0.2, -0.36, 0, -0.32);
        pen.Line(InkPen.Thin, 0, -0.74, 0, -0.36);
        for (int button = 0; button < 4; button++)
        {
            pen.Ellipse(InkPen.Thin * 0.6, InkTone.Gold, 0, -0.68 + (button * 0.09), 0.014, 0.014);
        }

        // The sceptre, then the arm that holds it, then the other arm on the knee.
        pen.Line(InkPen.Thick, 0.4, -0.3, 0.33, -1.06);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, 0.325, -1.1, 0.045, 0.055);
        pen.Blob(Line, InkTone.Roof, 0.14, -0.74, 0.3, -0.6, 0.4, -0.54, 0.38, -0.46, 0.24, -0.5, 0.13, -0.6);
        pen.Ellipse(InkPen.Thin, InkTone.Paper, 0.375, -0.53, 0.038, 0.038);
        pen.Blob(Line, InkTone.Roof, -0.14, -0.74, -0.3, -0.58, -0.32, -0.4, -0.23, -0.38, -0.2, -0.52, -0.12, -0.6);
        pen.Ellipse(InkPen.Thin, InkTone.Paper, -0.275, -0.36, 0.038, 0.038);
        Head(pen, 0, -0.92, 0.125, true);
        pen.Shape(Line, InkTone.Gold, -0.13, -1.0, -0.16, -1.18, -0.08, -1.09, 0, -1.22, 0.08, -1.09, 0.16, -1.18, 0.13, -1.0);
    }

    /// <summary>A man without a head, his face on his chest.</summary>
    /// <param name="pen">The pen.</param>
    public static void Headless(InkPen pen)
    {
        // A spear in one hand, a shield in the other.
        pen.Line(InkPen.Thick, 0.36, 0, 0.34, -1.2);
        pen.Shape(Line, InkTone.Water, 0.29, -1.18, 0.34, -1.36, 0.39, -1.18);
        for (int side = -1; side <= 1; side += 2)
        {
            pen.Blob(Line, InkTone.Stone, side * 0.04, -0.46, side * 0.2, -0.46, side * 0.17, -0.2, side * 0.15, -0.05, side * 0.27, 0, side * 0.06, 0, side * 0.07, -0.2);
            pen.Blob(Line, InkTone.Stone, side * 0.22, -1.0, side * 0.35, -0.86, side * 0.38, -0.6, side * 0.32, -0.56, side * 0.27, -0.74, side * 0.2, -0.82);
        }

        pen.Blob(Line, InkTone.Stone, -0.24, -1.02, 0, -1.08, 0.24, -1.02, 0.27, -0.76, 0.2, -0.42, 0, -0.38, -0.2, -0.42, -0.27, -0.76);
        for (int side = -1; side <= 1; side += 2)
        {
            pen.Ellipse(Line, InkTone.Paper, side * 0.1, -0.84, 0.06, 0.042);
            pen.Ellipse(0, InkTone.Ink, side * 0.1, -0.84, 0.02, 0.024);
            pen.Curve(Line, side * 0.03, -0.92, side * 0.1, -0.95, side * 0.18, -0.91);
        }

        pen.Curve(Line, -0.015, -0.84, -0.045, -0.7, 0.03, -0.69);
        pen.Curve(Line, -0.11, -0.59, 0, -0.55 + pen.Between(-0.02, 0.02), 0.11, -0.59);
        pen.Ellipse(Line, InkTone.Roof, -0.36, -0.56, 0.13, 0.17);
        pen.Ellipse(InkPen.Thin, InkTone.Gold, -0.36, -0.56, 0.04, 0.05);
    }

    /// <summary>A man lying in the shade of his only, enormous foot.</summary>
    /// <param name="pen">The pen.</param>
    public static void OneFoot(InkPen pen)
    {
        // The leg goes up from the hip; the foot spreads over him like a sunshade.
        pen.Blob(Line, InkTone.Stone, 0.12, -0.1, 0.34, -0.1, 0.36, -0.4, 0.27, -0.76, 0.13, -0.76, 0.16, -0.4);
        pen.Blob(Line, InkTone.Stone, 0.36, -0.7, 0.38, -0.84, 0.2, -0.93, -0.1, -0.95, -0.36, -0.92, -0.47, -0.85, -0.42, -0.78, -0.1, -0.76, 0.12, -0.7);
        for (int toe = 0; toe < 5; toe++)
        {
            pen.Ellipse(InkPen.Thin, InkTone.Stone, -0.47 + (toe * 0.022), -0.8 - (toe * 0.033), 0.034, 0.026);
        }

        // The body on its back, one arm under the head and one along the leg.
        pen.Blob(Line, InkTone.Roof, -0.22, -0.25, 0, -0.27, 0.24, -0.25, 0.36, -0.12, 0.3, 0, 0, 0.01, -0.22, 0);
        pen.Curve(InkPen.Thin, -0.02, -0.02, 0.02, -0.12, 0, -0.24);
        pen.Blob(Line, InkTone.Stone, -0.18, -0.2, -0.02, -0.34, 0.15, -0.44, 0.19, -0.38, 0.04, -0.24, -0.12, -0.12);
        pen.Blob(Line, InkTone.Stone, -0.2, -0.04, -0.36, 0, -0.5, -0.03, -0.48, -0.09, -0.34, -0.07, -0.2, -0.12);
        Head(pen, -0.34, -0.2, 0.125, true);
    }

    // A face seen from the front: long hair, two eyes, nose, mouth, perhaps a beard.
    private static void Head(InkPen pen, double x, double y, double radius, bool beard)
    {
        pen.Blob(InkPen.Thin, InkTone.Stone, x - (radius * 1.2), y + (radius * 0.9), x - (radius * 1.25), y - (radius * 0.3), x, y - (radius * 1.2),
            x + (radius * 1.25), y - (radius * 0.3), x + (radius * 1.2), y + (radius * 0.9), x, y + (radius * 0.6));
        pen.Ellipse(InkPen.Thin, InkTone.Paper, x, y, radius * 0.86, radius);
        if (beard)
        {
            pen.Blob(InkPen.Thin, InkTone.Stone, x - (radius * 0.72), y + (radius * 0.35), x, y + (radius * 0.55), x + (radius * 0.72), y + (radius * 0.35),
                x + (radius * 0.4), y + (radius * 1.2), x, y + (radius * 1.55), x - (radius * 0.4), y + (radius * 1.2));
        }

        for (int side = -1; side <= 1; side += 2)
        {
            pen.Ellipse(0, InkTone.Ink, x + (side * radius * 0.34), y - (radius * 0.12), radius * 0.1, radius * 0.1);
            pen.Curve(InkPen.Thin, x + (side * radius * 0.16), y - (radius * 0.32), x + (side * radius * 0.36), y - (radius * 0.42), x + (side * radius * 0.56), y - (radius * 0.3));
        }

        pen.Line(InkPen.Thin, x, y - (radius * 0.1), x - (radius * 0.08), y + (radius * 0.25), x + (radius * 0.05), y + (radius * 0.27));
    }
}
