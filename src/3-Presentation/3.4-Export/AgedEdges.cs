// AgedEdges.cs (subset 3.4 Export)
//
// WHAT: the browned edges of an old sheet: a soft shade, clear in the middle
// and darker towards the corners, laid on the paper of a picture in the
// cartographer style.
//
// HOW: a "radial gradient", a colour that changes with the distance from the
// middle. Avalonia (PNG) and SVG both know it, so one list of shades serves
// both formats.

using System.Text;
using Avalonia;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Export;

/// <summary>Browns the edges of the paper (see the file header).</summary>
internal static class AgedEdges
{
    // Reaches the corners: they are 0.71 of a side away from the middle.
    private const double Radius = 0.72;

    private static readonly Color Brown = Color.FromRgb(0x6B, 0x42, 0x1A);

    // How opaque the brown is at each share of the radius.
    private static readonly (double Share, double Opacity)[] Shades = { (0, 0), (0.55, 0), (0.8, 0.12), (1, 0.38) };

    /// <summary>Paints the shade over the whole picture.</summary>
    /// <param name="context">Where to draw, in screen pixels.</param>
    /// <param name="screen">The size of the picture, in screen pixels.</param>
    public static void Paint(DrawingContext context, Size screen)
    {
        RadialGradientBrush brush = new RadialGradientBrush
        {
            Center = RelativePoint.Center,
            GradientOrigin = RelativePoint.Center,
            RadiusX = new RelativeScalar(Radius, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(Radius, RelativeUnit.Relative),
        };
        foreach ((double share, double opacity) in Shades)
        {
            brush.GradientStops.Add(new GradientStop(new Color((byte)(255 * opacity), Brown.R, Brown.G, Brown.B), share));
        }

        context.FillRectangle(brush, new Rect(screen));
    }

    /// <summary>Writes the same shade in an SVG file.</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="layout">The picture's layout.</param>
    public static void Write(StringBuilder svg, ExportLayout layout)
    {
        svg.Append("<defs><radialGradient id=\"wb-aged\" r=\"").Append(SvgText.Number6(Radius)).Append("\">");
        foreach ((double share, double opacity) in Shades)
        {
            svg.Append("<stop offset=\"").Append(SvgText.Number6(share)).Append("\" stop-color=\"").Append(SvgText.Colour(Brown))
                .Append("\" stop-opacity=\"").Append(SvgText.Number6(opacity)).Append("\"/>");
        }

        svg.Append("</radialGradient></defs>\n<rect width=\"").Append(layout.Width).Append("\" height=\"").Append(layout.Height)
            .Append("\" fill=\"url(#wb-aged)\"/>\n");
    }
}
