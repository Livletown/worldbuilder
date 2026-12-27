// LegendStyle.cs (subset 3.4 Export)
//
// WHAT: how an exported legend looks: its colours, its lettering, its sizes,
// and the place it is kept in. There are two looks: the ordinary white card,
// and old paper with a scribe's letters for a picture that shows the
// Cartography layer (a white card there looks like a label stuck on a museum
// piece).
//
// The old letters are IM Fell English, one of the fonts the layer's own texts
// use. Its small letters are lower than the app's, so every size is larger.

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>How an exported legend looks (see the file header).</summary>
public sealed record LegendStyle
{
    /// <summary>The ordinary look: a nearly opaque white card with the app's font, as on screen.</summary>
    public static readonly LegendStyle Card = new LegendStyle
    {
        Letters = FontFamily.Default,
        SvgFamilies = null,
        BoldTitle = true,
        TextSize = 12,
        TitleSize = 13,
        Padding = 8,
        LineHeight = 19,
        Background = Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF),
        Edge = Color.FromRgb(0xC8, 0xCD, 0xD2),
        Text = Color.FromRgb(0x1E, 0x22, 0x26),
        FaintText = Color.FromRgb(0x6A, 0x6E, 0x72),
        OnPaper = false,
    };

    /// <summary>The font of every line.</summary>
    public required FontFamily Letters { get; init; }

    /// <summary>The font's names in an SVG file, or null for those of the whole picture.</summary>
    public required string? SvgFamilies { get; init; }

    /// <summary>True when the title is bold (the old font has no bold letters: its title is larger instead).</summary>
    public required bool BoldTitle { get; init; }

    /// <summary>The font size of ordinary lines, in screen pixels.</summary>
    public required double TextSize { get; init; }

    /// <summary>The font size of the title.</summary>
    public required double TitleSize { get; init; }

    /// <summary>The empty space inside the box's edge.</summary>
    public required double Padding { get; init; }

    /// <summary>From the top of a line to the top of the next one.</summary>
    public required double LineHeight { get; init; }

    /// <summary>The box's colour.</summary>
    public required Color Background { get; init; }

    /// <summary>The colour of the box's edge.</summary>
    public required Color Edge { get; init; }

    /// <summary>The colour of names and of the title.</summary>
    public required Color Text { get; init; }

    /// <summary>The paler colour of notes and counts.</summary>
    public required Color FaintText { get; init; }

    /// <summary>True for the look on old paper: square corners and a second, thinner line inside the edge.</summary>
    public required bool OnPaper { get; init; }

    /// <summary>The square of provinces without a value.</summary>
    public Color NoValue { get; init; } = AttributeColouring.NoValueColour;

    /// <summary>The look for a picture.</summary>
    /// <param name="paperLook">The look of the Cartography layer in the picture, or null when it is off.</param>
    /// <returns>Old paper in the layer's own colours, or the ordinary card.</returns>
    public static LegendStyle For(CartographyLook? paperLook)
    {
        if (paperLook == null)
        {
            return Card;
        }

        InkPalette palette = new InkPalette(paperLook);
        return new LegendStyle
        {
            Letters = CartographyLetters.TypefaceOf(LetterStyle.Roman).FontFamily,
            SvgFamilies = "'IM FELL English', 'IM Fell English'",
            BoldTitle = false,
            TextSize = 14.5,
            TitleSize = 19,
            Padding = 13,
            LineHeight = 21,
            Background = palette.Paper,
            Edge = palette.Ink,
            Text = palette.Ink,

            // Paler by mixing in a third of paper.
            FaintText = Mix(palette.Ink, palette.Paper, 0.33),
            OnPaper = true,
        };
    }

    /// <summary>The part of the picture a legend is kept in, in screen pixels.</summary>
    /// <param name="layout">The picture's layout.</param>
    /// <param name="frame">The box inside the frame of the Cartography layer, in map units; null when there is no frame.</param>
    /// <returns>The picture without its margin; with a framed layer, the inside of the frame.</returns>
    public static Rect RoomIn(ExportLayout layout, BoundingBox? frame)
    {
        ArgumentNullException.ThrowIfNull(layout);
        const double Margin = ExportLayout.MarginPixels;
        Rect all = new Rect(Margin, Margin, Math.Max(layout.ScreenPixelsWide - (2 * Margin), 1), Math.Max(layout.ScreenPixelsHigh - (2 * Margin), 1));
        if (frame is not BoundingBox inner)
        {
            return all;
        }

        Position corner = layout.Viewport.ToScreen(new Position(inner.MinX, inner.MinY));
        Position opposite = layout.Viewport.ToScreen(new Position(inner.MaxX, inner.MaxY));
        Rect framed = new Rect(corner.X, corner.Y, opposite.X - corner.X, opposite.Y - corner.Y).Deflate(Margin).Intersect(all);

        // Only a corner of the map in the picture: the frame may be outside it, or leave no room.
        return framed.Width < 100 || framed.Height < 50 ? all : framed;
    }

    /// <summary>How wide a text is drawn, in screen pixels.</summary>
    /// <param name="text">The words.</param>
    /// <param name="size">The font size.</param>
    /// <param name="bold">True for bold.</param>
    /// <returns>The width.</returns>
    public double Measure(string text, double size, bool bold)
    {
        return MakeText(text, size, bold, Brushes.Black).Width;
    }

    /// <summary>The drawable text of a legend line.</summary>
    /// <param name="text">The words.</param>
    /// <param name="size">The font size.</param>
    /// <param name="bold">True for bold.</param>
    /// <param name="brush">Its colour.</param>
    /// <returns>The text, ready to draw.</returns>
    public FormattedText MakeText(string text, double size, bool bold, IBrush brush)
    {
        Typeface typeface = new Typeface(Letters, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal);
        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, size, brush);
    }

    /// <summary>How far the foot of the letters lies below the top of their line, compared with the font size.</summary>
    /// <returns>About 0.8 for ordinary fonts [inferred]; measured for the old one, whose file is in the picture.</returns>
    public double FootOfLetters()
    {
        return OnPaper ? MakeText("X", 100, false, Brushes.Black).Baseline / 100 : 0.8;
    }

    private static Color Mix(Color first, Color second, double share)
    {
        return Color.FromRgb(Between(first.R, second.R, share), Between(first.G, second.G, share), Between(first.B, second.B, share));
    }

    private static byte Between(byte first, byte second, double share)
    {
        return (byte)Math.Round(first + ((second - first) * share));
    }
}
