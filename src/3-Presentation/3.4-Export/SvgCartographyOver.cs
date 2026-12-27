// SvgCartographyOver.cs (subset 3.4 Export)
//
// WHAT: the second half of SvgCartographyWriter: what stands on top of the
// map: lines, symbols, the map's cities and the texts, with their fonts.

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>The part that writes lines, symbols and texts.</summary>
internal sealed partial class SvgCartographyWriter
{
    private readonly CartographyLetters letters = new CartographyLetters();

    // The drawings of symbols already written in the file.
    private readonly HashSet<string> written = new HashSet<string>(StringComparer.Ordinal);
    private readonly Dictionary<string, string> pictureIds = new Dictionary<string, string>(StringComparer.Ordinal);
    private int bentTexts;

    private ICityColouring? cityColours;
    private bool cityNames;
    private bool copied;

    /// <summary>Chooses how the drawings are written, before the first <see cref="WriteOver"/>.</summary>
    /// <param name="colours">The colours of the cities' dots at the date shown, or null.</param>
    /// <param name="names">True to write the cities' names.</param>
    /// <param name="severalLayers">True when several dates show the drawings: they are then written here, once, and copied.</param>
    public void PrepareOver(ICityColouring? colours, bool names, bool severalLayers)
    {
        cityColours = colours;
        cityNames = names;
        copied = severalLayers;
        if (severalLayers)
        {
            svg.Append("<defs><g id=\"wb-drawings\">\n");
            WriteDrawings();
            svg.Append("</g></defs>\n");
        }
    }

    /// <summary>Writes the drawings into a date's layer.</summary>
    public void WriteOver()
    {
        svg.Append("<g class=\"wb-drawings\" transform=\"").Append(SvgMapWriter.MapTransform(layout)).Append('"').Append(ClipField).Append(">\n");
        if (copied)
        {
            svg.Append("<use xlink:href=\"#wb-drawings\"/>\n");
        }
        else
        {
            WriteDrawings();
        }

        svg.Append("</g>\n");
    }

    /// <summary>Writes the title in a layer of its own, over every date.</summary>
    /// <param name="title">The title.</param>
    public void WriteTitle(PictureTitle title)
    {
        svg.Append("<g inkscape:groupmode=\"layer\" id=\"wb-title-layer\" inkscape:label=\"Title\" transform=\"")
            .Append(SvgMapWriter.MapTransform(layout)).Append("\">\n");
        WriteSymbols(new[] { title.Frame });
        WriteText(title.Words);
        svg.Append("</g>\n");
    }

    private void WriteDrawings()
    {
        foreach (DrawnLine line in sheet.Lines)
        {
            WriteStrokes(LineDrawings.For(line), Finest);
        }

        WriteSymbols(sheet.Symbols);
        foreach (City city in sheet.Towns)
        {
            WriteCity(city);
        }

        foreach (DrawnText text in sheet.Texts)
        {
            WriteText(text);
        }
    }

    private void WriteSymbols(IReadOnlyList<DrawnSymbol> symbols)
    {
        foreach (DrawnSymbol symbol in symbols)
        {
            if (symbol.PictureFile != null)
            {
                WritePicture(symbol);
                continue;
            }

            IReadOnlyList<InkStroke> strokes = SymbolDrawings.For(symbol.Kind, symbol.Variant);
            if (strokes.Count == 0)
            {
                continue;  // a kind of a newer app
            }

            double pixels = symbol.Size * layout.Viewport.Scale;
            if (pixels < CartographyPainter.SmallestPixels)
            {
                continue;  // too small to see: left out, as on screen
            }

            // One drawing for symbols of about the same size: twice as small, its lines must be bolder.
            int sizeClass = (int)Math.Floor(Math.Log2(pixels));
            pixels = Math.Pow(2, sizeClass + 0.5);
            string id = "wb-" + symbol.Kind + "-" + Whole(SymbolDrawings.VariantOf(symbol.Variant)) + "-" + Whole(sizeClass);
            if (written.Add(id))
            {
                // Lines as thick as on screen for a symbol of this size (CartographyPainter.PaintSymbol).
                double finest = InkPainter.FinestLine * Math.Clamp(pixels / 30, 0.45, 1) / pixels;
                svg.Append("<defs><g id=\"").Append(id).Append("\">\n");
                WriteStrokes(strokes, finest, 4);
                svg.Append("</g></defs>\n");
            }

            string size = SvgText.Number6(symbol.Size);
            svg.Append("<use xlink:href=\"#").Append(id).Append("\" transform=\"matrix(").Append(symbol.Mirrored ? "-" : "").Append(size)
                .Append(" 0 0 ").Append(size).Append(' ').Append(SvgText.Number(symbol.Place.X, decimals)).Append(' ')
                .Append(SvgText.Number(symbol.Place.Y, decimals)).Append(")\"/>\n");
        }
    }

    // The user's own picture: written once at width 1, standing on (0, 0), then copied.
    private void WritePicture(DrawnSymbol symbol)
    {
        string file = symbol.PictureFile!;
        if (ownPictures == null || !ownPictures.Bytes.TryGetValue(file, out byte[]? bytes))
        {
            return;  // its file was not found: nothing to show, as on screen
        }

        if (!pictureIds.TryGetValue(file, out string? id))
        {
            id = "wb-own-" + Whole(pictureIds.Count);
            pictureIds.Add(file, id);
            string type = file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "png" : "jpeg";
            svg.Append("<defs><image id=\"").Append(id).Append("\" x=\"-0.5\" y=\"-1\" width=\"1\" height=\"1\" preserveAspectRatio=\"none\" xlink:href=\"data:image/")
                .Append(type).Append(";base64,").Append(Convert.ToBase64String(bytes)).Append("\"/></defs>\n");
        }

        svg.Append("<use xlink:href=\"#").Append(id).Append("\" transform=\"matrix(").Append(symbol.Mirrored ? "-" : "").Append(SvgText.Number6(symbol.Size))
            .Append(" 0 0 ").Append(SvgText.Number6(symbol.Size * symbol.PictureHeight)).Append(' ').Append(SvgText.Number(symbol.Place.X, decimals)).Append(' ')
            .Append(SvgText.Number(symbol.Place.Y, decimals)).Append(")\"/>\n");
    }

    // A dot and a name, as CartographyPainter.PaintCity.
    private void WriteCity(City city)
    {
        double unit = sheet.Unit;
        double centreY = city.Position.Y + (unit * 0.13);
        double radius = Math.Max(unit * 0.055, 1.5 / layout.Viewport.Scale);
        svg.Append("<circle cx=\"").Append(SvgText.Number(city.Position.X, decimals)).Append("\" cy=\"").Append(SvgText.Number(centreY, decimals))
            .Append("\" r=\"").Append(SvgText.Number6(radius)).Append("\" fill=\"").Append(SvgText.Colour(cityColours?.CityColourOf(city.Id) ?? palette.Paper))
            .Append("\" stroke=\"").Append(ink).Append("\" stroke-width=\"").Append(SvgText.Number6(radius * 0.45)).Append("\"/>\n");
        if (cityNames && city.Name.Length > 0)
        {
            double size = unit * CartographyPainter.CityNameSize;
            double left = city.Position.X + (unit * FeatureDrawings.TownSize * 0.56);
            double middle = left + (letters.Lay(city.Name, LetterStyle.Italic, 0, 0).Length * size / 2);
            WriteText(new DrawnText("", city.Name, LetterStyle.Italic, new Position(middle, centreY - (size * 0.2)), size, 0, 0, 0, ExtraFields.None));
        }
    }

    // One text, written at size 1 inside a transform, along an arc when it is bent.
    private void WriteText(DrawnText text)
    {
        LaidText laid = letters.Lay(text.Text, text.Style, text.Bend, text.Spacing);
        svg.Append("<g transform=\"translate(").Append(SvgText.Number(text.Place.X, decimals)).Append(' ').Append(SvgText.Number(text.Place.Y, decimals))
            .Append(") rotate(").Append(SvgText.Number6(text.Angle)).Append(") scale(").Append(SvgText.Number6(text.Size)).Append(")\">");
        bool bent = text.Bend != 0;
        string pathId = "wb-bend-" + Whole(bentTexts);
        if (bent)
        {
            bentTexts++;
            svg.Append("<path id=\"").Append(pathId).Append("\" fill=\"none\" d=\"");
            SvgMapWriter.AppendLine(svg, ArcOf(laid.Length, text.Bend), 4);
            svg.Append("\"/>");
        }

        // The letters' middle, not their foot, lies on the line: hence "dy".
        // The last letter's extra space is counted by SVG, not by the app.
        svg.Append("<text font-size=\"1\" text-anchor=\"middle\" font-family=\"").Append(FamilyOf(text.Style)).Append('"')
            .Append(text.Style == LetterStyle.Italic ? " font-style=\"italic\"" : "")
            .Append(" letter-spacing=\"").Append(SvgText.Number6(text.Spacing)).Append("\" dy=\"").Append(SvgText.Number6(laid.CapitalMiddle))
            .Append("\" dx=\"").Append(SvgText.Number6(text.Spacing / 2))
            .Append("\" fill=\"").Append(ink).Append("\" stroke=\"").Append(SvgText.Colour(palette.Paper)).Append("\" stroke-opacity=\"0.8\" stroke-width=\"")
            .Append(SvgText.Number6(CartographyPainter.LetterEdge)).Append("\" stroke-linejoin=\"round\" paint-order=\"stroke\">");
        string words = SvgText.Escape(text.Text);
        svg.Append(bent ? "<textPath xlink:href=\"#" + pathId + "\" startOffset=\"50%\">" + words + "</textPath>" : words);
        svg.Append("</text></g>\n");
    }

    // The arc of a bent text, a tenth longer at both ends so that no letter falls off it.
    private static List<Position> ArcOf(double length, double bend)
    {
        List<Position> arc = new List<Position>();
        for (int i = -30; i <= 30; i++)
        {
            (Point place, double _) = CartographyLetters.OnArc(length * 0.6 * i / 30, length, bend);
            arc.Add(new Position(place.X, place.Y));
        }

        return arc;
    }

    private static string FamilyOf(LetterStyle style)
    {
        return style == LetterStyle.Gothic ? "UnifrakturMaguntia" : "'IM FELL English', 'IM Fell English'";
    }

    // The fonts the texts use, inside the file (their free licence, the OFL, allows it).
    private void WriteFonts(bool legendShown, bool namesShown, PictureTitle? title)
    {
        HashSet<LetterStyle> used = new HashSet<LetterStyle>();
        if (legendShown)
        {
            used.Add(LetterStyle.Roman);  // LegendStyle.cs
        }

        if (title != null)
        {
            used.Add(title.Words.Style);
        }

        if (namesShown)
        {
            used.Add(LetterStyle.Roman);
            used.Add(LetterStyle.Italic);
        }

        foreach (DrawnText text in sheet.Texts)
        {
            used.Add(text.Style);
        }

        if (sheet.Towns.Count > 0)
        {
            used.Add(LetterStyle.Italic);
        }

        if (used.Count == 0)
        {
            return;
        }

        svg.Append("<style>\n");
        foreach (LetterStyle style in new[] { LetterStyle.Roman, LetterStyle.Italic, LetterStyle.Gothic })
        {
            if (!used.Contains(style))
            {
                continue;
            }

            using (Stream file = AssetLoader.Open(CartographyLetters.FileOf(style)))
            using (MemoryStream bytes = new MemoryStream())
            {
                file.CopyTo(bytes);
                svg.Append("@font-face { font-family: '").Append(style == LetterStyle.Gothic ? "UnifrakturMaguntia" : "IM FELL English")
                    .Append("'; font-style: ").Append(style == LetterStyle.Italic ? "italic" : "normal")
                    .Append("; src: url(data:font/ttf;base64,").Append(Convert.ToBase64String(bytes.ToArray())).Append("); }\n");
            }
        }

        svg.Append("</style>\n");
    }
}
