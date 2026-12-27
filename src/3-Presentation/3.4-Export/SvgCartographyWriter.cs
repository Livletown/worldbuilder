// SvgCartographyWriter.cs (subset 3.4 Export)
//
// WHAT: writes the Cartography layer in an SVG file, in two parts:
// the layer "Paper" under the dates (paper, sea, land, frame), and in each
// date's layer the drawings (lines, symbols, cities, texts). It follows CartographyPainter (3.1)
// step by step, so the file looks like the screen.
//
// WITH SEVERAL DATES the drawings are written once and copied ("use") in each
// date's layer, since they do not change with time. The coasts could, when provinces become water; the file shows those
// of the date shown in the app.
//
// EACH DRAWING OF A SYMBOL IS WRITTEN ONCE and copied ("use"): a forest of
// 2,000 trees holds at most 12 drawings of a tree.
//
// THE FONTS ARE INSIDE THE FILE, so browsers show the right letters.
// Inkscape ignores fonts inside a file [established: its documentation of
// @font-face says so]; there, the fonts must be installed on the computer.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Writes the Cartography layer of an SVG file (see the file header).</summary>
internal sealed partial class SvgCartographyWriter
{
    private readonly StringBuilder svg;
    private readonly CartographySheet sheet;
    private readonly InkPalette palette;
    private readonly ExportLayout layout;
    private readonly int decimals;
    private readonly string ink;
    private readonly PortraitPictures? ownPictures;

    /// <summary>Prepares the writing.</summary>
    /// <param name="svg">Where to write.</param>
    /// <param name="sheet">What the layer shows.</param>
    /// <param name="layout">The picture's layout.</param>
    /// <param name="decimals">How many decimals positions need.</param>
    /// <param name="ownPictures">The user's own pictures used as symbols, or null.</param>
    public SvgCartographyWriter(StringBuilder svg, CartographySheet sheet, ExportLayout layout, int decimals, PortraitPictures? ownPictures)
    {
        this.ownPictures = ownPictures;
        this.svg = svg;
        this.sheet = sheet;
        this.layout = layout;
        this.decimals = decimals;
        palette = new InkPalette(sheet.Look);
        ink = SvgText.Colour(palette.Ink);
    }

    /// <summary>What the layer shows.</summary>
    public CartographySheet Sheet
    {
        get { return sheet; }
    }

    /// <summary>The layer's look.</summary>
    public CartographyLook Look
    {
        get { return sheet.Look; }
    }

    /// <summary>The field that keeps a group inside the frame, for a sheet planned in advance; "" otherwise.</summary>
    public string ClipField
    {
        get { return sheet.Plan != null && sheet.Look.Frame != FrameChoice.None ? " clip-path=\"url(#wb-inner)\"" : ""; }
    }

    /// <summary>The same, for a group written in the pixels of the pretend screen (cities as squares).</summary>
    public string ScreenClipField
    {
        get { return ClipField.Replace("wb-inner", "wb-inner-screen", StringComparison.Ordinal); }
    }

    // The thinnest line, in map units: as on screen.
    private double Finest
    {
        get { return InkPainter.FinestLine / layout.Viewport.Scale; }
    }

    /// <summary>Writes the layer under the map: paper, sea, land, frame.</summary>
    /// <param name="legendShown">True when the picture has a legend, which needs a font too.</param>
    /// <param name="namesShown">True when the names of regions are written in the old letters.</param>
    /// <param name="title">The title written at the end (WriteTitle), which needs its font; or null.</param>
    public void WriteUnder(bool legendShown, bool namesShown, PictureTitle? title)
    {
        WriteFonts(legendShown, namesShown, title);
        WritePaper();
        svg.Append("<g inkscape:groupmode=\"layer\" id=\"wb-paper-layer\" inkscape:label=\"Paper\" transform=\"")
            .Append(SvgMapWriter.MapTransform(layout)).Append("\">\n");
        BoundingBox all = layout.VisibleArea;
        svg.Append("<rect ").Append(BoxFields(all)).Append(" fill=\"url(#wb-paper)\"/>\n");
        if (sheet.Inner is BoundingBox inner)
        {
            // Without a frame the sea simply fades out, so nothing is cut.
            bool framed = sheet.Look.Frame != FrameChoice.None;
            if (framed)
            {
                svg.Append("<clipPath id=\"wb-inner\"><rect ").Append(BoxFields(inner)).Append("/></clipPath>\n");
                Position corner = layout.Viewport.ToScreen(new Position(inner.MinX, inner.MinY));
                Position opposite = layout.Viewport.ToScreen(new Position(inner.MaxX, inner.MaxY));
                svg.Append("<clipPath id=\"wb-inner-screen\"><rect ").Append(BoxFields(new BoundingBox(corner.X, corner.Y, opposite.X, opposite.Y)))
                    .Append("/></clipPath>\n");
                svg.Append("<g clip-path=\"url(#wb-inner)\">\n");
            }

            WriteSea(all);
            svg.Append("<use xlink:href=\"#wb-land\" fill=\"url(#wb-paper)\" stroke=\"").Append(ink).Append("\" stroke-width=\"")
                .Append(SvgText.Number6(Math.Max(sheet.Unit * CoastDrawings.CoastWidth, Finest))).Append("\"/>\n");
            if (framed)
            {
                svg.Append("</g>\n");
            }

            WriteStrokes(sheet.Frame, Finest);
        }

        svg.Append("</g>\n");
    }

    private void WriteSea(BoundingBox visible)
    {
        // The coastlines, used again for the ripples, the watercolour and the land.
        svg.Append("<defs><path id=\"wb-land\" fill-rule=\"evenodd\" stroke-linejoin=\"round\" d=\"");
        foreach (List<Position> ring in sheet.Coastlines)
        {
            SvgMapWriter.AppendLine(svg, ring, decimals);
            svg.Append('Z');
        }

        svg.Append("\"/></defs>\n");
        WriteStrokes(sheet.SeaDots, Finest);
        if (sheet.Look.Coast == CoastChoice.Ripples)
        {
            WriteRipples();
        }

        if (sheet.Look.Coloured)
        {
            foreach (double width in WaterWash.Widths)
            {
                WriteCoastPen(SvgText.Colour(palette.ColourOf(InkTone.Water)), width * sheet.Unit, WaterWash.Opacity);
            }
        }

        // With a part of the map only, the coasts of the rest would make the file many times larger.
        IReadOnlyList<InkStroke> coastStrokes = sheet.CoastStrokes;
        if (sheet.Plan != null)
        {
            coastStrokes = coastStrokes.Where(stroke => BoundingBox.Around(stroke.Points).Touches(visible)).ToList();
        }

        WriteStrokes(coastStrokes, Finest * CartographyPainter.SeaLines);
        WriteStrokes(sheet.WindLines, Finest * CartographyPainter.SeaLines);
        WriteSymbols(sheet.SeaWaves);
    }

    // As CartographyPainter.PaintRipples: ink, then a narrower pen of paper, nearer and nearer.
    private void WriteRipples()
    {
        double line = Math.Max(sheet.Unit * 0.012, Finest);
        foreach (double distance in CoastDrawings.RippleDistances())
        {
            double width = 2 * distance * sheet.Unit;
            WriteCoastPen(ink, width + line, 1);
            WriteCoastPen("url(#wb-paper)", width - line, 1);
        }
    }

    private void WriteCoastPen(string colour, double width, double opacity)
    {
        svg.Append("<use xlink:href=\"#wb-land\" fill=\"none\" stroke=\"").Append(colour).Append("\" stroke-width=\"")
            .Append(SvgText.Number6(width)).Append("\" stroke-opacity=\"").Append(SvgText.Number6(opacity)).Append("\"/>\n");
    }

    // The paper's texture, as a small picture repeated.
    private void WritePaper()
    {
        double side = CartographyPainter.PaperTile * sheet.Unit;
        using (Bitmap picture = PaperTexture.Make(palette.Paper, CartographyPainter.PaperStrength(sheet.Look)))
        using (MemoryStream bytes = new MemoryStream())
        {
            picture.Save(bytes, new PngBitmapEncoderOptions());
            svg.Append("<defs><pattern id=\"wb-paper\" patternUnits=\"userSpaceOnUse\" width=\"").Append(SvgText.Number6(side))
                .Append("\" height=\"").Append(SvgText.Number6(side)).Append("\"><image width=\"").Append(SvgText.Number6(side))
                .Append("\" height=\"").Append(SvgText.Number6(side)).Append("\" preserveAspectRatio=\"none\" xlink:href=\"data:image/png;base64,")
                .Append(Convert.ToBase64String(bytes.ToArray())).Append("\"/></pattern></defs>\n");
        }
    }

    // Strokes as paths; neighbouring lines of the same width become one path, as InkPainter joins them.
    private void WriteStrokes(IReadOnlyList<InkStroke> strokes, double finest, int places = -1)
    {
        int index = 0;
        while (index < strokes.Count)
        {
            InkStroke first = strokes[index];
            svg.Append("<path d=\"");
            do
            {
                SvgMapWriter.AppendLine(svg, strokes[index].Points, places < 0 ? decimals : places);
                svg.Append(strokes[index].Closed ? "Z" : "");
                index++;
            }
            while (first.Fill == InkTone.None && index < strokes.Count
                && strokes[index].Fill == InkTone.None && strokes[index].Width == first.Width && strokes[index].Line == first.Line);

            svg.Append("\" fill=\"").Append(first.Fill == InkTone.None ? "none" : SvgText.Colour(palette.ColourOf(first.Fill))).Append('"');
            if (first.Width > 0)
            {
                svg.Append(" stroke=\"").Append(SvgText.Colour(palette.LineColourOf(first.Line))).Append("\" stroke-width=\"").Append(SvgText.Number6(Math.Max(first.Width, finest)))
                    .Append("\" stroke-linecap=\"round\" stroke-linejoin=\"round\"");
            }

            svg.Append("/>\n");
        }
    }

    private static string BoxFields(BoundingBox box)
    {
        return "x=\"" + SvgText.Number6(box.MinX) + "\" y=\"" + SvgText.Number6(box.MinY) + "\" width=\"" + SvgText.Number6(box.MaxX - box.MinX)
            + "\" height=\"" + SvgText.Number6(box.MaxY - box.MinY) + "\"";
    }

    private static string Whole(int number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }
}
