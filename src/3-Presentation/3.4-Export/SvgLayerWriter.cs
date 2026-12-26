// SvgLayerWriter.cs (subset 3.4 Export)
//
// WHAT: writes ONE date's layer of an SVG file (see SvgMapWriter.cs for
// the whole file): the provinces in that date's colours and with that
// date's values, copies of the shared borders and rivers, the cities, and
// the legend. Since 0.19.0 also the map's look: borders between values and
// the names of regions (SvgNameWriter.cs).
//
// WHY "xlink:href": the copies point at their shape with xlink:href, the
// older spelling that every program reads (Inkscape, browsers, Illustrator);
// the newer plain "href" is not read by older versions [inferred].
//
// WHY INKSCAPE LAYERS: a group marked inkscape:groupmode="layer" shows as a
// layer in Inkscape's Layers panel (named by inkscape:label), which can be
// shown or hidden with one click. Other programs (browsers, Illustrator)
// treat it as an ordinary group, so the file still opens everywhere. Only
// the date shown in the app is visible when the file is opened.
//
// Cities and the legend are written in screen pixels of the pretend screen
// inside a "scale(Zoom)" group, exactly like the PNG (see ExportLayout.cs),
// so both formats look the same.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Writes one date's layer of an SVG file (see the file header).</summary>
public static class SvgLayerWriter
{
    /// <summary>Writes one layer.</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="settings">The extras and whether values are stored.</param>
    /// <param name="layout">The picture's layout.</param>
    /// <param name="provinceIds">The provinces shown, in the order of their outlines in the definitions.</param>
    /// <param name="fields">The data fields to store (empty: none).</param>
    /// <param name="dateId">The layer's date, or null for the starting values.</param>
    /// <param name="index">The layer's number (gives it a unique ID).</param>
    /// <param name="visible">True for the layer shown when the file is opened.</param>
    /// <param name="cartography">Writes the drawings of the Cartography layer, or null when it is off.</param>
    internal static void WriteLayer(StringBuilder svg, ExportScene scene, ExportSettings settings, ExportLayout layout,
        IReadOnlyList<string> provinceIds, IReadOnlyList<SvgValueField> fields, string? dateId, int index, bool visible, SvgCartographyWriter? cartography)
    {
        ArgumentNullException.ThrowIfNull(svg);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(fields);
        string label = scene.DateLabel(dateId);
        svg.Append("<g inkscape:groupmode=\"layer\" id=\"wb-layer").Append(index.ToString(CultureInfo.InvariantCulture))
            .Append("\" inkscape:label=\"").Append(SvgText.EscapeAttribute(label.Length > 0 ? label : "Map")).Append('"');
        if (dateId != null)
        {
            svg.Append(" data-wb-date-id=\"").Append(SvgText.EscapeAttribute(dateId)).Append('"');
        }

        svg.Append(" style=\"display:").Append(visible ? "inline" : "none").Append("\">\n");
        IProvinceColouring colouring = scene.ColouringAt(dateId);
        AttributeBook book = scene.BookAt(dateId);

        // The map part, in map units.
        svg.Append("<g transform=\"").Append(SvgMapWriter.MapTransform(layout)).Append('"');
        if (cartography != null)
        {
            // Pale, so that the paper shows through, as on screen.
            svg.Append(" opacity=\"").Append(SvgText.Number6(cartography.Look.MapStrength / 100)).Append('"');
        }

        svg.Append(">\n");
        // The look (0.19.0) may hide or fade province borders: then each
        // province is outlined in its own colour to close seams, as on screen.
        IRegionNaming? naming = colouring as IRegionNaming;
        BorderDisplay display = naming == null ? BorderDisplay.AllProvinces : scene.Look.Borders;
        string seamWidth = SvgText.Number6(MapPainter.BorderPixels / layout.Viewport.Scale);

        // A province in several larger groups (format 1.11) is striped, as on screen.
        IStripedColouring? striped = colouring as IStripedColouring;
        SvgStripes stripes = new SvgStripes(index, MapPainter.UsualStripePixels / layout.Viewport.Scale);
        for (int i = 0; i < provinceIds.Count; i++)
        {
            Province province = scene.Shapes.ProvinceOf(provinceIds[i]);
            string outline = "#" + SvgMapWriter.OutlineId(i);
            string fill = SvgText.Colour(colouring.ColourOf(province));
            IReadOnlyList<Color>? stripeColours = striped?.StripesOf(province);
            string paint = stripeColours == null ? fill : stripes.FillOf(stripeColours);
            svg.Append("<use xlink:href=\"").Append(outline)
                .Append("\" fill=\"").Append(paint).Append('"');
            if (display == BorderDisplay.ValuesOnly)
            {
                svg.Append(" stroke=\"").Append(fill).Append("\" stroke-width=\"").Append(seamWidth).Append('"');
            }
            if (fields.Count > 0)
            {
                // The ID and name again, so a click on a province in
                // Inkscape shows which province holds these values.
                SvgValueFields.WriteIdentity(svg, province.Id, province.Name);
                SvgValueFields.WriteValues(svg, fields, book, province.Id);
            }

            svg.Append("/>\n");
        }

        stripes.WriteDefinitions(svg);
        int decimals = SvgText.DecimalsFor(layout.Viewport.Scale * layout.Zoom);
        if (display == BorderDisplay.AllProvinces)
        {
            svg.Append("<use xlink:href=\"#wb-borders\"/>\n");
        }
        else
        {
            if (display == BorderDisplay.FaintProvinces)
            {
                svg.Append("<use xlink:href=\"#wb-borders\" opacity=\"").Append(SvgText.Number6(MapPainter.FaintAlpha / 255.0)).Append("\"/>\n");
            }

            SvgNameWriter.WriteValueBorders(svg, scene, naming!, provinceIds, layout, decimals);
        }

        if (naming != null && scene.Look.LargerGroupBorders)
        {
            SvgNameWriter.WriteLargerGroupBorders(svg, scene, naming, provinceIds, layout, decimals);
        }

        bool inkFeatures = cartography != null && cartography.Look.InkFeatures;
        if (!inkFeatures)
        {
            svg.Append("<use xlink:href=\"#wb-rivers\"/>\n");
        }

        if (cartography != null)
        {
            // The drawings stand on the map; the names of regions are written over them.
            svg.Append("</g>\n");
            cartography.WriteOver();
            svg.Append("<g transform=\"").Append(SvgMapWriter.MapTransform(layout)).Append("\">\n");
        }

        // Without the map's colours, its names go too, as on screen.
        if (naming != null && (cartography == null || cartography.Look.MapStrength > 0))
        {
            // As on screen (MapPainterSubstates.cs): the map mode's names, paler when substates are named over them.
            MapLook substateLook = MapPainter.SubstateLookOf(scene.Look);
            IRegionNaming? substates = scene.SubstatesAt(dateId);
            List<PlacedLabel> substateNames = substates == null
                ? new List<PlacedLabel>()
                : NameLabels.Place(scene.Shapes, substates, substateLook);
            MapLook upperLook = substateNames.Count > 0 ? MapPainter.UpperLookOf(scene.Look) : scene.Look;
            SvgNameWriter.WriteNames(svg, NameLabels.Place(scene.Shapes, naming, upperLook), upperLook, layout, "wb-name-", index, decimals);
            SvgNameWriter.WriteNames(svg, substateNames, substateLook, layout, "wb-substate-", index, decimals);
        }

        svg.Append("</g>\n");

        // Cities and legend, in screen pixels of the pretend screen.
        svg.Append("<g transform=\"scale(").Append(SvgText.Number6(layout.Zoom)).Append(")\" font-family=\"")
            .Append(SvgMapWriter.FontFamilies).Append("\">\n");
        if (settings.ShowCities && !inkFeatures)
        {
            WriteCities(svg, scene, settings, layout, fields, book, colouring as ICityColouring);
        }

        if (settings.ShowLegend)
        {
            WriteLegend(svg, LegendLayout.For(scene.LegendAt(dateId), label, layout.ScreenPixelsHigh), index);
        }

        svg.Append("</g>\n</g>\n");
    }

    // Each city the picture shows (as the PNG draws them): a square (in its value's colour in an attribute
    // map mode, as on screen: FeaturePainter) and its name beside it.
    private static void WriteCities(StringBuilder svg, ExportScene scene, ExportSettings settings, ExportLayout layout,
        IReadOnlyList<SvgValueField> fields, AttributeBook book, ICityColouring? cityColours)
    {
        BoundingBox area = layout.VisibleArea;
        foreach (City city in scene.Features.Cities)
        {
            Position at = city.Position;
            if (at.X < area.MinX || at.X > area.MaxX || at.Y < area.MinY || at.Y > area.MaxY)
            {
                continue;
            }

            Position centre = layout.Viewport.ToScreen(at);
            Color? fill = cityColours?.CityColourOf(city.Id);
            double half = fill == null ? FeaturePainter.CityHalfPixels : FeaturePainter.CityHalfPixels + 1;
            string edge = fill == null ? "#FFFFFF" : SvgText.Colour(FeaturePainter.CityColour);
            svg.Append("<rect x=\"").Append(SvgText.Number(centre.X - half)).Append("\" y=\"").Append(SvgText.Number(centre.Y - half))
                .Append("\" width=\"").Append(SvgText.Number(2 * half)).Append("\" height=\"").Append(SvgText.Number(2 * half))
                .Append("\" fill=\"").Append(SvgText.Colour(fill ?? FeaturePainter.CityColour))
                .Append("\" stroke=\"").Append(edge).Append("\" stroke-width=\"1.5\"");
            SvgValueFields.WriteIdentity(svg, city.Id, city.Name);
            SvgValueFields.WriteValues(svg, fields, book, city.Id);

            svg.Append("/>\n");
            if (settings.ShowCityNames && city.Name.Length > 0)
            {
                // Same place as on screen: right of the square, a little above its centre.
                double top = centre.Y - (FeaturePainter.NamePixels * 0.7);
                AppendText(svg, centre.X + FeaturePainter.CityHalfPixels + 3, top, city.Name, FeaturePainter.NamePixels,
                    false, SvgText.Colour(FeaturePainter.CityColour), TextAnchor.Start);
            }
        }
    }

    // The laid-out legend: box, gradient, squares, texts (positions from
    // LegendLayout). The layer's number makes the gradient's ID unique.
    private static void WriteLegend(StringBuilder svg, LegendLayout legend, int layerIndex)
    {
        svg.Append("<g class=\"wb-legend\">\n");
        svg.Append("<rect x=\"").Append(SvgText.Number(legend.BoxX)).Append("\" y=\"").Append(SvgText.Number(legend.BoxY))
            .Append("\" width=\"").Append(SvgText.Number(legend.BoxWidth)).Append("\" height=\"").Append(SvgText.Number(legend.BoxHeight))
            .Append("\" rx=\"4\" fill=\"#FFFFFF\" fill-opacity=\"0.9\" stroke=\"").Append(SvgText.Colour(PngMapPainter.LegendEdge)).Append("\"/>\n");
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
                .Append("\" stroke=\"").Append(SvgText.Colour(MapPainter.BorderColour)).Append("\"/>\n");
        }

        foreach (LegendText text in legend.Texts)
        {
            string colour = SvgText.Colour(text.Faint ? PngMapPainter.FaintTextColour : PngMapPainter.TextColour);
            AppendText(svg, text.X, text.Top, text.Text, text.Size, text.Bold, colour, text.Anchor);
        }

        svg.Append("</g>\n");
    }

    // A line of text whose TOP is given (SVG places text by its baseline,
    // about 0.8 of the font size below the top for ordinary fonts [inferred]).
    private static void AppendText(StringBuilder svg, double x, double top, string text, double size, bool bold, string colour, TextAnchor anchor)
    {
        svg.Append("<text x=\"").Append(SvgText.Number(x)).Append("\" y=\"").Append(SvgText.Number(top + (size * 0.8)))
            .Append("\" font-size=\"").Append(SvgText.Number(size)).Append("\" fill=\"").Append(colour).Append('"');
        if (bold)
        {
            svg.Append(" font-weight=\"bold\"");
        }

        if (anchor == TextAnchor.End)
        {
            svg.Append(" text-anchor=\"end\"");
        }

        svg.Append('>').Append(SvgText.Escape(text)).Append("</text>\n");
    }
}
