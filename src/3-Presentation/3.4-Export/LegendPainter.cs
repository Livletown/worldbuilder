// LegendPainter.cs (subset 3.4 Export)
//
// WHAT: draws an exported legend in a PNG picture. The places come from
// LegendLayout.cs, the look from LegendStyle.cs; SvgLegendWriter.cs writes the
// same legend in an SVG file.

using System;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Draws a legend in a picture (see the file header).</summary>
public static class LegendPainter
{
    /// <summary>The thickness of the outer line round a legend on old paper, in screen pixels.</summary>
    public const double OuterLine = 1.8;

    /// <summary>The thickness of the inner line.</summary>
    public const double InnerLine = 0.7;

    /// <summary>The distance between the two lines.</summary>
    public const double LineGap = 4;

    /// <summary>Draws the box, the gradient, the squares, then the texts.</summary>
    /// <param name="context">Where to draw, in screen pixels.</param>
    /// <param name="legend">The laid-out legend.</param>
    public static void Paint(DrawingContext context, LegendLayout legend)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(legend);
        LegendStyle style = legend.Style;
        PaintBox(context, legend);
        if (legend.Gradient != null)
        {
            LinearGradientBrush gradient = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
            };
            gradient.GradientStops.Add(new GradientStop(ToColour(legend.Gradient.Low), 0));
            gradient.GradientStops.Add(new GradientStop(ToColour(legend.Gradient.High), 1));
            context.DrawRectangle(gradient, null, new Rect(legend.Gradient.X, legend.Gradient.Y, LegendLayout.GradientWidth, LegendLayout.GradientHeight));
        }

        Pen squareEdge = new Pen(new SolidColorBrush(style.OnPaper ? style.Edge : MapPainter.BorderColour), 1);
        foreach (LegendSquare square in legend.Squares)
        {
            Color fill = square.Colour == null ? AttributeColouring.NoValueColour : ToColour(square.Colour.Value);
            context.DrawRectangle(new SolidColorBrush(fill), squareEdge, new Rect(square.X, square.Y, LegendLayout.SquareSide, LegendLayout.SquareSide));
        }

        IBrush ink = new SolidColorBrush(style.Text);
        IBrush faintInk = new SolidColorBrush(style.FaintText);
        foreach (LegendText text in legend.Texts)
        {
            FormattedText drawn = style.MakeText(text.Text, text.Size, text.Bold, text.Faint ? faintInk : ink);
            double left = text.Anchor == TextAnchor.End ? text.X - drawn.Width : text.X;
            context.DrawText(drawn, new Point(left, text.Top));
        }
    }

    // A rounded card, or on old paper a double line with square corners.
    private static void PaintBox(DrawingContext context, LegendLayout legend)
    {
        LegendStyle style = legend.Style;
        Rect box = new Rect(legend.BoxX, legend.BoxY, legend.BoxWidth, legend.BoxHeight);
        IBrush background = new SolidColorBrush(style.Background);
        IBrush edge = new SolidColorBrush(style.Edge);
        if (!style.OnPaper)
        {
            context.DrawRectangle(background, new Pen(edge, 1), box, 4, 4);
            return;
        }

        context.DrawRectangle(background, new Pen(edge, OuterLine), box);
        context.DrawRectangle(null, new Pen(edge, InnerLine), box.Deflate(LineGap));
    }

    private static Color ToColour(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }
}
