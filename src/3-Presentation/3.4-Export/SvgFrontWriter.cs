// SvgFrontWriter.cs (subset 3.4 Export)
//
// WHAT: writes the fronts and arrows of the Conquests view in an SVG file, as
// a group of their own ("Fronts"), so that they can be moved or removed in
// Inkscape. The marks are those of the screen (FrontDrawing.cs, subset 3.1).

using System.Collections.Generic;
using System.Text;
using Avalonia.Media;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Writes fronts and arrows (see the file header).</summary>
internal static class SvgFrontWriter
{
    /// <summary>Writes the fronts of a view, in pixels of the pretend screen.</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="view">The Conquests view.</param>
    /// <param name="layout">The picture's layout.</param>
    /// <param name="clipField">The field that cuts the group to the frame of the Cartography layer, or null.</param>
    public static void Write(StringBuilder svg, ConquestView view, ExportLayout layout, string? clipField)
    {
        svg.Append("<g id=\"wb-fronts\" inkscape:label=\"Fronts\" transform=\"scale(").Append(SvgText.Number6(layout.Zoom))
            .Append(")\" stroke-linejoin=\"round\"").Append(clipField).Append(">\n");
        foreach (FrontMark mark in FrontDrawing.MarksOf(view, layout.Viewport))
        {
            WriteMark(svg, mark);
        }

        svg.Append("</g>\n");
    }

    private static void WriteMark(StringBuilder svg, FrontMark mark)
    {
        if (mark.Points.Count < 2)
        {
            return;
        }

        svg.Append("<path d=\"");
        for (int i = 0; i < mark.Points.Count; i++)
        {
            Position point = mark.Points[i];
            svg.Append(i == 0 ? "M" : "L").Append(SvgText.Number(point.X)).Append(' ').Append(SvgText.Number(point.Y));
        }

        svg.Append(mark.Closed ? "Z\" fill=\"" : "\" fill=\"").Append(mark.Fill == null ? "none" : SvgText.Colour(mark.Fill.Value))
            .Append("\" stroke=\"").Append(SvgText.Colour(mark.Stroke)).Append("\" stroke-width=\"").Append(SvgText.Number(mark.Width)).Append('"');
        if (mark.Stroke.A < 255)
        {
            svg.Append(" stroke-opacity=\"").Append(SvgText.Number6(mark.Stroke.A / 255.0)).Append('"');
        }

        if (mark.Dashed)
        {
            // Here the dashes are in pixels, on the screen in widths of the line.
            List<string> dashes = new List<string>();
            foreach (double dash in FrontDrawing.Dashes)
            {
                dashes.Add(SvgText.Number(dash * mark.Width));
            }

            svg.Append(" stroke-dasharray=\"").Append(string.Join(" ", dashes)).Append('"');
        }
        else
        {
            svg.Append(" stroke-linecap=\"round\"");
        }

        svg.Append("/>\n");
    }
}
