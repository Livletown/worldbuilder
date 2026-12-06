// SvgStripes.cs (subset 3.4 Export)
//
// WHAT: the striped provinces of an SVG picture (format 1.11: a province
// in several larger groups of an overlapping family), drawn as on screen:
// diagonal stripes in the colours of all those groups. Each mix of colours
// becomes one SVG <pattern> (vertical bands, one per colour, turned 45
// degrees), and a striped province is filled with it.
//
// WHY PATTERNS: the province stays one shape in Inkscape, with its values
// (data-* fields) on it; only its fill changes. One pattern per colour mix
// keeps the file small, even with thousands of striped provinces.
//
// WHY THIS WIDTH: the stripes are MapPainter.UsualStripePixels wide on the
// pretend screen of the export, like the stripes of the app.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Avalonia.Media;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Stripe patterns for one SVG layer (see the file header).</summary>
internal sealed class SvgStripes
{
    private readonly Dictionary<string, string> patternIds = new Dictionary<string, string>(StringComparer.Ordinal);
    private readonly StringBuilder patterns = new StringBuilder();
    private readonly int layerIndex;
    private readonly double width;

    /// <summary>Prepares the patterns of one layer.</summary>
    /// <param name="layerIndex">The layer's number, so pattern IDs differ between layers.</param>
    /// <param name="stripeWidth">The width of one stripe, in map units.</param>
    public SvgStripes(int layerIndex, double stripeWidth)
    {
        this.layerIndex = layerIndex;
        width = stripeWidth;
    }

    /// <summary>
    /// The fill of a striped province: "url(#...)" to a pattern of its
    /// colours (made once per mix of colours).
    /// </summary>
    /// <param name="colours">The stripes' colours, the main one first (two or more).</param>
    /// <returns>The value of the fill attribute.</returns>
    public string FillOf(IReadOnlyList<Color> colours)
    {
        StringBuilder key = new StringBuilder();
        foreach (Color colour in colours)
        {
            key.Append(SvgText.Colour(colour)).Append(';');
        }

        string mix = key.ToString();
        if (!patternIds.TryGetValue(mix, out string? id))
        {
            id = "wb-stripes" + layerIndex.ToString(CultureInfo.InvariantCulture)
                + "-" + patternIds.Count.ToString(CultureInfo.InvariantCulture);
            patternIds[mix] = id;
            WritePattern(id, colours);
        }

        return "url(#" + id + ")";
    }

    /// <summary>Writes the patterns made so far (nothing when no province was striped).</summary>
    /// <param name="svg">The SVG text being written.</param>
    public void WriteDefinitions(StringBuilder svg)
    {
        if (patterns.Length > 0)
        {
            svg.Append("<defs>\n").Append(patterns).Append("</defs>\n");
        }
    }

    // Vertical bands, one per colour, then turned 45 degrees anticlockwise:
    // the bands go down to the right, like the stripes on screen
    // (MapPainterStripes.cs), each "width" wide across.
    private void WritePattern(string id, IReadOnlyList<Color> colours)
    {
        string band = SvgText.Number6(width);
        patterns.Append("<pattern id=\"").Append(id).Append("\" patternUnits=\"userSpaceOnUse\" width=\"")
            .Append(SvgText.Number6(width * colours.Count)).Append("\" height=\"").Append(band)
            .Append("\" patternTransform=\"rotate(-45)\">\n");
        // The whole tile in the first colour, then the other bands over it:
        // no hairline gap can show between bands.
        patterns.Append("<rect x=\"0\" y=\"0\" width=\"").Append(SvgText.Number6(width * colours.Count))
            .Append("\" height=\"").Append(band).Append("\" fill=\"").Append(SvgText.Colour(colours[0])).Append("\"/>\n");
        for (int i = 1; i < colours.Count; i++)
        {
            patterns.Append("<rect x=\"").Append(SvgText.Number6(width * i)).Append("\" y=\"0\" width=\"").Append(band)
                .Append("\" height=\"").Append(band).Append("\" fill=\"").Append(SvgText.Colour(colours[i])).Append("\"/>\n");
        }

        patterns.Append("</pattern>\n");
    }
}
