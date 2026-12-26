// SvgLegendWriter.cs (subset 3.4 Export)
//
// WHAT: writes an exported legend in an SVG file. The places come from
// LegendLayout.cs, the look from LegendStyle.cs; LegendPainter.cs draws the
// same legend in a PNG picture.

using System.Globalization;
using System.Text;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Writes a legend in an SVG file (see the file header).</summary>
internal static class SvgLegendWriter
{
    /// <summary>Writes the box, the gradient, the squares, then the texts.</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="legend">The laid-out legend.</param>
    /// <param name="layerIndex">The date layer's number, which makes the gradient's ID unique.</param>
    public static void Write(StringBuilder svg, LegendLayout legend, int layerIndex)
    {
        LegendStyle style = legend.Style;
        svg.Append("<g class=\"wb-legend\"");
        if (style.SvgFamilies != null)
        {
            svg.Append(" font-family=\"").Append(style.SvgFamilies).Append('"');
        }

        svg.Append(">\n");
        WriteBox(svg, legend);
        if (legend.Gradient != null)
        {
            LegendGradient bar = legend.Gradient;
            string gradientId = "wb-gradient" + layerIndex.ToString(CultureInfo.InvariantCulture);
            svg.Append("<linearGradient id=\"").Append(gradientId).Append("\">");
            svg.Append("<stop offset=\"0\" stop-color=\"").Append(SvgText.Colour(bar.Low)).Append("\"/>");
            svg.Append("<stop offset=\"1\" stop-color=\"").Append(SvgText.Colour(bar.High)).Append("\"/></linearGradient>\n");
            svg.Append("<rect x=\"").Append(SvgText.Number(bar.X)).Append("\" y=\"").Append(SvgText.Number(bar.Y))
                .Append("\" width=\"").Append(SvgText.Number(LegendLayout.GradientWidth)).Append("\" height=\"")
                .Append(SvgText.Number(LegendLayout.GradientHeight)).Append("\" fill=\"url(#").Append(gradientId).Append(")\"/>\n");
        }

        foreach (LegendSquare square in legend.Squares)
        {
            string fill = square.Colour == null ? SvgText.Colour(AttributeColouring.NoValueColour) : SvgText.Colour(square.Colour.Value);
            svg.Append("<rect x=\"").Append(SvgText.Number(square.X)).Append("\" y=\"").Append(SvgText.Number(square.Y))
                .Append("\" width=\"").Append(SvgText.Number(LegendLayout.SquareSide)).Append("\" height=\"")
                .Append(SvgText.Number(LegendLayout.SquareSide)).Append("\" fill=\"").Append(fill)
                .Append("\" stroke=\"").Append(SvgText.Colour(style.OnPaper ? style.Edge : MapPainter.BorderColour)).Append("\"/>\n");
        }

        double foot = style.FootOfLetters();
        foreach (LegendText text in legend.Texts)
        {
            string colour = SvgText.Colour(text.Faint ? style.FaintText : style.Text);
            SvgText.AppendLine(svg, text.X, text.Top + (text.Size * foot), text.Text, text.Size, text.Bold, colour, text.Anchor);
        }

        svg.Append("</g>\n");
    }

    // A rounded card, or on old paper a double line with square corners.
    private static void WriteBox(StringBuilder svg, LegendLayout legend)
    {
        LegendStyle style = legend.Style;
        string fill = " fill=\"" + SvgText.Colour(style.Background) + "\"";
        string stroke = " stroke=\"" + SvgText.Colour(style.Edge) + "\"";
        if (!style.OnPaper)
        {
            WriteRectangle(svg, legend, 0, " rx=\"4\"" + fill + " fill-opacity=\"0.9\"" + stroke);
            return;
        }

        WriteRectangle(svg, legend, 0, fill + stroke + " stroke-width=\"" + SvgText.Number(LegendPainter.OuterLine) + "\"");
        WriteRectangle(svg, legend, LegendPainter.LineGap, " fill=\"none\"" + stroke + " stroke-width=\"" + SvgText.Number(LegendPainter.InnerLine) + "\"");
    }

    // The legend's box, made smaller by a gap on every side.
    private static void WriteRectangle(StringBuilder svg, LegendLayout legend, double gap, string look)
    {
        svg.Append("<rect x=\"").Append(SvgText.Number(legend.BoxX + gap)).Append("\" y=\"").Append(SvgText.Number(legend.BoxY + gap))
            .Append("\" width=\"").Append(SvgText.Number(legend.BoxWidth - (2 * gap))).Append("\" height=\"").Append(SvgText.Number(legend.BoxHeight - (2 * gap)))
            .Append('"').Append(look).Append("/>\n");
    }
}
