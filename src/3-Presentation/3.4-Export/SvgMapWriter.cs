// SvgMapWriter.cs (subset 3.4 Export)
//
// WHAT: writes the map as an SVG file (a vector picture: sharp at any size,
// editable in Inkscape). The file is laid out as Inkscape layers, one per
// history date (the project owner's wish, 5 December 2026):
//
//   <svg>
//     <defs>                       shapes written ONCE, used by every layer:
//       each province's outline (no colour of its own), ID and name
//       all borders, all rivers
//     </defs>
//     background
//     layer "Starting values"      hidden
//     layer "Year 1066"            visible (the date shown in the app)
//       provinces: a copy ("use") of each outline, in that date's colour,
//                  with that date's attribute values (SvgValueFields)
//       borders, rivers (copies of the shared ones)
//       cities, legend (SvgLayerWriter.cs)
//     ...
//
// WHY COPIES ("use"): shapes never change over time (decision 9a), only
// colours and values do. Writing each outline once and referring to it
// from every date keeps a file of 100 dates about as small as a file of
// one date plus a short line per province per date (measured in the step
// 11 speed test: 5,000 provinces and 101 layers with values stored make
// about 70 MB; without values, or with only the shown date, far less).
//
// Positions are written in map units, inside one transform that places the
// map on the picture (ExportLayout). Line widths are given in map units too,
// worked out so they look as wide as in the window (see ExportLayout.cs).

using System;
using System.Collections.Generic;
using System.Text;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Writes the map as an SVG file (see the file header).</summary>
public static class SvgMapWriter
{
    /// <summary>The fonts asked for, in order: the app's own font first, then common ones.</summary>
    public const string FontFamilies = "Inter, 'Segoe UI', Helvetica, Arial, sans-serif";

    /// <summary>Makes the bytes of an .svg file (UTF-8 text).</summary>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="settings">The width, the area, the extras, and the SVG settings (every date or one, values stored or not).</param>
    /// <param name="shownDateId">The date shown in the app (null: starting values): its layer is the visible one,
    /// and the only one when <see cref="ExportSettings.AllDates"/> is false.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Export(ExportScene scene, ExportSettings settings, string? shownDateId)
    {
        return Encoding.UTF8.GetBytes(Write(scene, settings, shownDateId));
    }

    /// <summary>Writes the SVG text (see Export).</summary>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="shownDateId">The date shown in the app, or null.</param>
    /// <returns>The whole file as text.</returns>
    public static string Write(ExportScene scene, ExportSettings settings, string? shownDateId)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(settings);
        scene = CartographerPicture.Prepare(scene, settings, shownDateId);
        CartographySheet? sheet = scene.CartographyAt(settings, shownDateId);
        ExportLayout layout = ExportLayout.For(scene, settings, sheet);
        List<string> provinceIds = ProvincesShown(scene, layout);
        int decimals = SvgText.DecimalsFor(layout.Viewport.Scale * layout.Zoom);
        StringBuilder svg = new StringBuilder();
        svg.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"");
        svg.Append(" xmlns:inkscape=\"http://www.inkscape.org/namespaces/inkscape\"");
        svg.Append(" width=\"").Append(layout.Width).Append("\" height=\"").Append(layout.Height).Append('"');
        svg.Append(" viewBox=\"0 0 ").Append(layout.Width).Append(' ').Append(layout.Height).Append("\">\n");
        svg.Append("<title>").Append(SvgText.Escape(scene.LegendAt(shownDateId).Title)).Append("</title>\n");
        WriteDefinitions(svg, scene, settings, layout, provinceIds, decimals);
        svg.Append("<rect width=\"").Append(layout.Width).Append("\" height=\"").Append(layout.Height)
            .Append("\" fill=\"").Append(SvgText.Colour(MapPainter.BackgroundColour)).Append("\"/>\n");
        SvgCartographyWriter? cartography = sheet == null ? null : new SvgCartographyWriter(svg, sheet, layout, decimals, scene.OwnPictures);
        cartography?.WriteUnder(settings.ShowLegend, settings.CartographerStyle && (scene.Look.ShowNames || scene.Look.Substates.Shown), scene.Title);
        if (settings.CartographerStyle)
        {
            AgedEdges.Write(svg, layout);
        }

        IReadOnlyList<string?> dates = settings.AllDates ? scene.AllDateIds() : new List<string?> { shownDateId };
        cartography?.PrepareOver(scene.ColouringAt(shownDateId) as ICityColouring, settings.ShowCityNames, dates.Count > 1);
        IReadOnlyList<SvgValueField> fields = settings.StoreValues ? SvgValueFields.For(scene.BookAt(null)) : new SvgValueField[0];
        for (int i = 0; i < dates.Count; i++)
        {
            bool visible = dates[i] == shownDateId;
            SvgLayerWriter.WriteLayer(svg, scene, settings, layout, provinceIds, fields, dates[i], i, visible, cartography);
        }

        if (scene.Title != null)
        {
            cartography?.WriteTitle(scene.Title);
        }

        svg.Append("</svg>\n");
        return svg.ToString();
    }

    /// <summary>The transform that places map units on the picture, as SVG writes it.</summary>
    /// <param name="layout">The picture's layout.</param>
    /// <returns>For example "matrix(2.5 0 0 2.5 30 -12)".</returns>
    public static string MapTransform(ExportLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        double scale = layout.Viewport.Scale * layout.Zoom;
        return "matrix(" + SvgText.Number6(scale) + " 0 0 " + SvgText.Number6(scale) + " "
            + SvgText.Number(layout.Viewport.OffsetX * layout.Zoom) + " " + SvgText.Number(layout.Viewport.OffsetY * layout.Zoom) + ")";
    }

    // The provinces whose box touches what the picture shows (the area and
    // its margin, as the PNG draws them), in the map's own order
    // (so the same map always gives the same file).
    private static List<string> ProvincesShown(ExportScene scene, ExportLayout layout)
    {
        HashSet<string> touching = new HashSet<string>(scene.Shapes.Index.FindTouching(layout.VisibleArea), StringComparer.Ordinal);
        List<string> ids = new List<string>();
        foreach (Province province in scene.Map.Provinces)
        {
            if (touching.Contains(province.Id) && scene.Shapes.Has(province.Id))
            {
                ids.Add(province.Id);
            }
        }

        return ids;
    }

    // The shapes every layer copies: outlines, borders, rivers.
    private static void WriteDefinitions(StringBuilder svg, ExportScene scene, ExportSettings settings, ExportLayout layout, List<string> provinceIds, int decimals)
    {
        svg.Append("<defs>\n");
        for (int i = 0; i < provinceIds.Count; i++)
        {
            Province province = scene.Shapes.ProvinceOf(provinceIds[i]);
            svg.Append("<path id=\"").Append(OutlineId(i)).Append('"');
            SvgValueFields.WriteIdentity(svg, province.Id, province.Name);
            svg.Append(" fill-rule=\"evenodd\" d=\"");
            foreach (IReadOnlyList<Position> ring in scene.Shapes.OutlinesOf(provinceIds[i]))
            {
                AppendLine(svg, ring, decimals);
                svg.Append('Z');
            }

            svg.Append("\"/>\n");
        }

        double unitsPerPixel = 1.0 / layout.Viewport.Scale;
        svg.Append("<g id=\"wb-borders\" fill=\"none\" stroke=\"").Append(SvgText.Colour(MapPainter.BorderColour))
            .Append("\" stroke-width=\"").Append(SvgText.Number6(MapPainter.BorderPixels * unitsPerPixel))
            .Append("\" stroke-linejoin=\"round\" stroke-linecap=\"round\">\n");
        foreach (Border border in BordersOf(scene.Map, provinceIds))
        {
            svg.Append("<path d=\"");
            AppendLine(svg, scene.Map.FullLine(border), decimals);
            svg.Append("\"/>\n");
        }

        svg.Append("</g>\n");
        svg.Append("<g id=\"wb-rivers\" fill=\"none\" stroke=\"").Append(SvgText.Colour(FeaturePainter.RiverColour))
            .Append("\" stroke-width=\"").Append(SvgText.Number6(FeaturePainter.RiverPixels * unitsPerPixel))
            .Append("\" stroke-linejoin=\"round\" stroke-linecap=\"round\">\n");
        if (settings.ShowRivers)
        {
            foreach (River river in scene.Features.Rivers)
            {
                if (river.Line.Count >= 2)
                {
                    svg.Append("<path d=\"");
                    AppendLine(svg, river.Line, decimals);
                    svg.Append("\"><title>").Append(SvgText.Escape(river.Name)).Append("</title></path>\n");
                }
            }
        }

        svg.Append("</g>\n</defs>\n");
    }

    /// <summary>The ID of the i-th province outline in the file's definitions.</summary>
    /// <param name="index">The province's place in the list of provinces shown.</param>
    /// <returns>For example "wb-p12".</returns>
    internal static string OutlineId(int index)
    {
        return "wb-p" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    // Each border of the shown provinces, once (a border is shared by two
    // provinces; drawing it twice would make it darker where both overlap).
    private static List<Border> BordersOf(ProvinceMap map, List<string> provinceIds)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        List<Border> borders = new List<Border>();
        foreach (string provinceId in provinceIds)
        {
            foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    if (seen.Add(step.BorderId) && map.HasBorder(step.BorderId))
                    {
                        borders.Add(map.GetBorder(step.BorderId));
                    }
                }
            }
        }

        return borders;
    }

    // "M x y L x y x y ...": a line through the positions, in map units,
    // with as many decimals as the picture's size needs (SvgText.DecimalsFor).
    internal static void AppendLine(StringBuilder svg, IReadOnlyList<Position> line, int decimals)
    {
        for (int i = 0; i < line.Count; i++)
        {
            svg.Append(i == 0 ? "M" : i == 1 ? " L" : " ");
            svg.Append(SvgText.Number(line[i].X, decimals)).Append(' ').Append(SvgText.Number(line[i].Y, decimals));
        }
    }
}
