// SvgNameWriter.cs (subset 3.4 Export)
//
// WHAT: the map's look in an SVG layer (0.19.0), as on screen:
//   - the borders between different values (when the look asks for faint
//     province borders or only borders between values), worked out for
//     the layer's own date, since values change with the date;
//   - the names of regions, each written as real text along its path
//     ("textPath"), so it stays editable in Inkscape: a name can be
//     retyped, moved or restyled there.
//
// WHY TEXT AND NOT LETTER SHAPES: shapes would look exactly like the screen
// but could no longer be edited as text. Inkscape draws the text itself,
// with the font of the computer that opens the file, so letter widths may
// differ slightly from the screen [inferred]; the path is made longer at
// both ends so no letter falls off it.

using System;
using System.Collections.Generic;
using System.Text;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Writes the borders between values and the names of an SVG layer (see the file header).</summary>
internal static class SvgNameWriter
{
    /// <summary>Writes the borders between different values of the layer (in map units, inside the map's transform).</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="naming">The layer's map mode (at the layer's date).</param>
    /// <param name="provinceIds">The provinces shown.</param>
    /// <param name="layout">The picture's layout (for the line width).</param>
    /// <param name="decimals">How many decimals positions need.</param>
    public static void WriteValueBorders(StringBuilder svg, ExportScene scene, IRegionNaming naming, IReadOnlyList<string> provinceIds,
        ExportLayout layout, int decimals)
    {
        MapLook look = scene.Look;
        double unitsPerPixel = 1.0 / layout.Viewport.Scale;
        svg.Append("<g fill=\"none\" stroke=\"").Append(SvgText.Colour(look.ValueBorderColour))
            .Append("\" stroke-width=\"").Append(SvgText.Number6(look.ValueBorderPixels * unitsPerPixel))
            .Append("\" stroke-linejoin=\"round\" stroke-linecap=\"round\">\n");
        Dictionary<string, string?> keyOf = new Dictionary<string, string?>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            foreach (ProvinceRing ring in scene.Shapes.ProvinceOf(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    if (seen.Add(step.BorderId) && MapPainter.SeparatesValues(scene.Shapes, naming, step.BorderId, keyOf))
                    {
                        svg.Append("<path d=\"");
                        SvgMapWriter.AppendLine(svg, scene.Shapes.FullBorderLine(step.BorderId), decimals);
                        svg.Append("\"/>\n");
                    }
                }
            }
        }

        svg.Append("</g>\n");
    }

    /// <summary>Writes the thicker borders of larger groups (MapLook.LargerGroupBorders), in map units, inside the map's transform.</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="naming">The layer's map mode (at the layer's date).</param>
    /// <param name="provinceIds">The provinces shown.</param>
    /// <param name="layout">The picture's layout (for the line width).</param>
    /// <param name="decimals">How many decimals positions need.</param>
    public static void WriteLargerGroupBorders(StringBuilder svg, ExportScene scene, IRegionNaming naming, IReadOnlyList<string> provinceIds,
        ExportLayout layout, int decimals)
    {
        MapLook look = scene.Look;
        double unitsPerPixel = 1.0 / layout.Viewport.Scale;
        foreach (KeyValuePair<int, List<IReadOnlyList<Position>>> rank in MapPainter.LargerGroupLines(scene.Shapes, naming, provinceIds, scene.Shapes.FullBorderLine))
        {
            svg.Append("<g fill=\"none\" stroke=\"").Append(SvgText.Colour(look.ValueBorderColour))
                .Append("\" stroke-width=\"").Append(SvgText.Number6(look.ValueBorderPixels * (1 + rank.Key) * unitsPerPixel))
                .Append("\" stroke-linejoin=\"round\" stroke-linecap=\"round\">\n");
            foreach (IReadOnlyList<Position> line in rank.Value)
            {
                svg.Append("<path d=\"");
                SvgMapWriter.AppendLine(svg, line, decimals);
                svg.Append("\"/>\n");
            }

            svg.Append("</g>\n");
        }
    }

    /// <summary>Writes the names of the layer's regions (in map units, inside the map's transform).</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="naming">What the names name (it says which ones are always in italic).</param>
    /// <param name="labels">The placed names (NameLabels.Place).</param>
    /// <param name="look">How the names look (the map's look, or one made from it for the substates).</param>
    /// <param name="layout">The picture's layout (names too small for it are left out, as on screen).</param>
    /// <param name="idStart">The start of the paths' IDs, different for each set of names in a layer.</param>
    /// <param name="layerIndex">The layer's number (gives the paths unique IDs).</param>
    /// <param name="decimals">How many decimals positions need.</param>
    public static void WriteNames(StringBuilder svg, IRegionNaming naming, IReadOnlyList<PlacedLabel> labels, MapLook look, ExportLayout layout,
        string idStart, int layerIndex, int decimals)
    {
        if (labels.Count == 0)
        {
            return;
        }

        svg.Append("<g font-family=\"").Append(SvgText.EscapeAttribute(CartographerPicture.SvgFamiliesOf(look))).Append("\" font-weight=\"")
            .Append(look.Bold ? "bold" : "normal").Append("\" font-style=\"").Append(look.Italic ? "italic" : "normal")
            .Append("\" fill=\"").Append(SvgText.Colour(look.TextColour)).Append("\" opacity=\"").Append(SvgText.Number6(look.TextOpacity))
            .Append("\" text-anchor=\"middle\" dominant-baseline=\"central\"");
        if (look.OutlineWidth > 0)
        {
            svg.Append(" stroke=\"").Append(SvgText.Colour(look.OutlineColour)).Append("\" stroke-linejoin=\"round\" paint-order=\"stroke\"");
        }

        svg.Append(">\n");
        int number = 0;
        foreach (PlacedLabel label in labels)
        {
            double size = label.Placement.Size;
            if (size * layout.Viewport.Scale < look.SmallestPixels)
            {
                continue;
            }

            string id = idStart + layerIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-"
                + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            number++;
            svg.Append("<path id=\"").Append(id).Append("\" fill=\"none\" stroke=\"none\" d=\"");
            SvgMapWriter.AppendLine(svg, Lengthened(label.Placement.Path), decimals);
            svg.Append("\"/>\n<text font-size=\"").Append(SvgText.Number6(size))
                .Append("\" letter-spacing=\"").Append(SvgText.Number6(look.LetterSpacing * size)).Append('"');
            if (naming.IsItalicRegion(label.Key) && !look.Italic)
            {
                svg.Append(" font-style=\"italic\"");
            }

            if (look.OutlineWidth > 0)
            {
                svg.Append(" stroke-width=\"").Append(SvgText.Number6(2 * look.OutlineWidth * size)).Append('"');
            }

            svg.Append("><textPath xlink:href=\"#").Append(id).Append("\" startOffset=\"50%\">")
                .Append(SvgText.Escape(label.Text)).Append("</textPath></text>\n");
        }

        svg.Append("</g>\n");
    }

    // The path with a straight piece added at each end, as long as half the
    // path, so the middle stays the middle and no letter falls off.
    private static List<Position> Lengthened(IReadOnlyList<Position> path)
    {
        Position first = path[0];
        Position second = path[1];
        Position last = path[^1];
        Position beforeLast = path[^2];
        double length = 0;
        for (int i = 1; i < path.Count; i++)
        {
            length += Distance(path[i - 1], path[i]);
        }

        List<Position> longer = new List<Position> { Beyond(second, first, length / 2) };
        longer.AddRange(path);
        longer.Add(Beyond(beforeLast, last, length / 2));
        return longer;
    }

    // The point 'extra' further on, going from 'from' through 'through'.
    private static Position Beyond(Position from, Position through, double extra)
    {
        double step = Distance(from, through);
        if (step <= 0)
        {
            return through;
        }

        return new Position(through.X + ((through.X - from.X) / step * extra), through.Y + ((through.Y - from.Y) / step * extra));
    }

    private static double Distance(Position a, Position b)
    {
        return Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Y - a.Y) * (b.Y - a.Y)));
    }
}
