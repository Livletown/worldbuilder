// LegendLayout.cs (subset 3.4 Export)
//
// WHAT: where each piece of an exported legend goes: the white box, the
// title and the date, the coloured squares with their names and counts,
// or a number attribute's gradient bar. It looks like the window's legend
// box (LegendBox, subset 3.3) and sits in the same place: the lower-left
// corner of the map.
//
// WHY A LAYOUT FIRST, THEN DRAWING: SVG and PNG draw the legend in two
// different ways (text in a file, pixels in an image), but it must be the
// same legend. So the positions are worked out once, here, and
// SvgLayerWriter and PngMapPainter only copy them. Positions are in
// SCREEN pixels of the pretend screen (see ExportLayout.cs).
//
// The legend's CONTENT comes from the model (MapLegend, subset 1.3), as on
// screen. A long list stops after MostLines lines with "... and N more";
// "(no value)" is always kept, last. On a low picture (a wide, flat map)
// fewer lines are shown, so the box always fits inside the picture.
//
// Widths are measured with the app's font. An SVG viewer may use another
// font (SvgMapWriter.FontFamilies); the gap before the counts column leaves
// room for a slightly wider one [inferred].

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Export;

/// <summary>Which end of a text its position gives.</summary>
public enum TextAnchor
{
    /// <summary>The position is the text's left end.</summary>
    Start,

    /// <summary>The position is the text's right end (numbers in a column line up on the right).</summary>
    End,
}

/// <summary>One line of text in a legend.</summary>
/// <param name="X">The left end (or the right end, see Anchor), in screen pixels.</param>
/// <param name="Top">The top of the line, in screen pixels.</param>
/// <param name="Text">The words.</param>
/// <param name="Size">The font size, in screen pixels.</param>
/// <param name="Bold">True for bold (the title).</param>
/// <param name="Faint">True for the paler grey of notes and counts.</param>
/// <param name="Anchor">Which end X gives.</param>
public sealed record LegendText(double X, double Top, string Text, double Size, bool Bold, bool Faint, TextAnchor Anchor);

/// <summary>One coloured square in a legend.</summary>
/// <param name="X">Left edge, in screen pixels.</param>
/// <param name="Y">Top edge, in screen pixels.</param>
/// <param name="Colour">Its colour, or null for "no value" (the map's grey).</param>
public sealed record LegendSquare(double X, double Y, MapColour? Colour);

/// <summary>The gradient bar of a number attribute.</summary>
/// <param name="X">Left edge, in screen pixels.</param>
/// <param name="Y">Top edge, in screen pixels.</param>
/// <param name="Low">The colour at the left end.</param>
/// <param name="High">The colour at the right end.</param>
public sealed record LegendGradient(double X, double Y, MapColour Low, MapColour High);

/// <summary>Where each piece of an exported legend goes (see the file header).</summary>
public sealed class LegendLayout
{
    /// <summary>Most coloured lines shown; the rest are summed up in one line.</summary>
    public const int MostLines = 30;

    /// <summary>The side of a coloured square, in screen pixels.</summary>
    public const double SquareSide = 14;

    /// <summary>The size of the gradient bar, in screen pixels.</summary>
    public const double GradientWidth = 200;

    /// <summary>The height of the gradient bar, in screen pixels.</summary>
    public const double GradientHeight = 14;

    /// <summary>The font size of ordinary lines, in screen pixels.</summary>
    public const double TextSize = 12;

    /// <summary>The font size of the title, in screen pixels.</summary>
    public const double TitleSize = 13;

    private const double Padding = 8;
    private const double LineHeight = 19;

    private readonly List<LegendText> texts = new List<LegendText>();
    private readonly List<LegendSquare> squares = new List<LegendSquare>();

    private LegendLayout()
    {
    }

    /// <summary>The white box's left edge, in screen pixels.</summary>
    public double BoxX { get; private set; }

    /// <summary>The white box's top edge, in screen pixels.</summary>
    public double BoxY { get; private set; }

    /// <summary>The white box's width, in screen pixels.</summary>
    public double BoxWidth { get; private set; }

    /// <summary>The white box's height, in screen pixels.</summary>
    public double BoxHeight { get; private set; }

    /// <summary>Every line of text.</summary>
    public IReadOnlyList<LegendText> Texts
    {
        get { return texts; }
    }

    /// <summary>Every coloured square.</summary>
    public IReadOnlyList<LegendSquare> Squares
    {
        get { return squares; }
    }

    /// <summary>The gradient bar of a number attribute, or null.</summary>
    public LegendGradient? Gradient { get; private set; }

    /// <summary>Lays out a legend in the lower-left corner of a picture.</summary>
    /// <param name="legend">What the legend says (from the model).</param>
    /// <param name="dateLabel">The date shown under the title, or "" for none.</param>
    /// <param name="screenHeight">The pretend screen's height (ExportLayout.ScreenPixelsHigh).</param>
    /// <returns>The positions.</returns>
    public static LegendLayout For(MapLegend legend, string dateLabel, double screenHeight)
    {
        ArgumentNullException.ThrowIfNull(legend);
        ArgumentNullException.ThrowIfNull(dateLabel);
        // First laid out with every line allowed; when the box is taller than
        // the picture, laid out again with fewer coloured lines.
        double room = screenHeight - (2 * ExportLayout.MarginPixels);
        LegendLayout layout = Build(legend, dateLabel, MostLines);
        if (layout.BoxHeight > room && legend.Entries.Count > 0)
        {
            // One line less for each line too many, and one more for the
            // "... and N more" line that then appears.
            int tooMany = (int)Math.Ceiling((layout.BoxHeight - room) / LineHeight);
            int shownBefore = Math.Min(MostLines, legend.Entries.Count);
            layout = Build(legend, dateLabel, Math.Max(1, shownBefore - tooMany - 1));
        }

        // Lower-left corner; never above the top margin.
        double top = Math.Max(ExportLayout.MarginPixels, screenHeight - ExportLayout.MarginPixels - layout.BoxHeight);
        layout.MoveTo(ExportLayout.MarginPixels, top);
        return layout;
    }

    // Lays out the legend from (0, 0), showing at most mostLines coloured lines.
    private static LegendLayout Build(MapLegend legend, string dateLabel, int mostLines)
    {
        LegendLayout layout = new LegendLayout();
        double y = Padding;
        double widest = 0;
        widest = Math.Max(widest, layout.AddLine(Padding, ref y, legend.Title.Length > 0 ? legend.Title : "Map", TitleSize, true, false));
        if (dateLabel.Length > 0)
        {
            widest = Math.Max(widest, layout.AddLine(Padding, ref y, dateLabel, TextSize, false, true));
        }

        if (legend.Note.Length > 0)
        {
            widest = Math.Max(widest, layout.AddLine(Padding, ref y, legend.Note, TextSize, false, true));
        }

        if (legend.Scale != null)
        {
            widest = Math.Max(widest, layout.AddGradient(legend, ref y));
        }

        widest = Math.Max(widest, layout.AddEntries(legend.Entries, mostLines, ref y));
        layout.BoxWidth = widest + (2 * Padding);

        // y is now the top of the line after the last one; a line of text
        // is about 1.3 times its font size high.
        layout.BoxHeight = y - LineHeight + (TextSize * 1.3) + Padding;
        return layout;
    }

    /// <summary>How wide a text is drawn by the app's font, in screen pixels.</summary>
    /// <param name="text">The words.</param>
    /// <param name="size">The font size.</param>
    /// <param name="bold">True for bold.</param>
    /// <returns>The width.</returns>
    public static double Measure(string text, double size, bool bold)
    {
        return MakeText(text, size, bold, Brushes.Black).Width;
    }

    /// <summary>The drawable text of a legend line, in the app's font (also used by PngMapPainter).</summary>
    /// <param name="text">The words.</param>
    /// <param name="size">The font size.</param>
    /// <param name="bold">True for bold.</param>
    /// <param name="brush">Its colour.</param>
    /// <returns>The text, ready to draw.</returns>
    public static FormattedText MakeText(string text, double size, bool bold, IBrush brush)
    {
        Typeface typeface = new Typeface(FontFamily.Default, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal);
        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, size, brush);
    }

    // Adds one line of text at the left, moves y down a line, and returns its width.
    private double AddLine(double x, ref double y, string text, double size, bool bold, bool faint)
    {
        texts.Add(new LegendText(x, y, text, size, bold, faint, TextAnchor.Start));
        y += LineHeight;
        return Measure(text, size, bold);
    }

    // The gradient bar, its two ends below it, and the values found on the map.
    private double AddGradient(MapLegend legend, ref double y)
    {
        NumberScale scale = legend.Scale!;
        Gradient = new LegendGradient(Padding, y, scale.LowColour, scale.HighColour);
        y += GradientHeight + 3;
        texts.Add(new LegendText(Padding, y, AttributeColours.FormatNumber(scale.Low), TextSize, false, false, TextAnchor.Start));
        texts.Add(new LegendText(Padding + GradientWidth, y, AttributeColours.FormatNumber(scale.High), TextSize, false, false, TextAnchor.End));
        y += LineHeight;
        string found = legend.SmallestValue == null
            ? "No province has a number yet."
            : "On the map: " + AttributeColours.FormatNumber(legend.SmallestValue.Value) + " to "
                + AttributeColours.FormatNumber(legend.LargestValue!.Value) + " (" + legend.NumberCount.ToString(CultureInfo.InvariantCulture) + " provinces)";
        return Math.Max(GradientWidth, AddLine(Padding, ref y, found, TextSize, false, true));
    }

    // The coloured lines (at most mostLines, plus "(no value)"): square, name,
    // and the count lined up on the right.
    private double AddEntries(IReadOnlyList<LegendEntry> entries, int mostLines, ref double y)
    {
        // Which lines are shown: the first MostLines, and "(no value)" always.
        List<LegendEntry> shown = new List<LegendEntry>();
        int hidden = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (i >= mostLines && entries[i].Colour != null)
            {
                hidden++;
            }
            else
            {
                shown.Add(entries[i]);
            }
        }

        double widestLabel = 0;
        double widestCount = 0;
        foreach (LegendEntry entry in shown)
        {
            widestLabel = Math.Max(widestLabel, Measure(entry.Label, TextSize, false));
            widestCount = Math.Max(widestCount, Measure(Count(entry), TextSize, false));
        }

        double labelX = Padding + SquareSide + 6;
        double countRight = labelX + widestLabel + 16 + widestCount;
        foreach (LegendEntry entry in shown)
        {
            if (entry.Colour == null && hidden > 0)
            {
                texts.Add(new LegendText(Padding, y, "... and " + hidden.ToString(CultureInfo.InvariantCulture) + " more", TextSize, false, true, TextAnchor.Start));
                y += LineHeight;
                hidden = 0;
            }

            squares.Add(new LegendSquare(Padding, y + 1, entry.Colour));
            texts.Add(new LegendText(labelX, y, entry.Label, TextSize, false, false, TextAnchor.Start));
            texts.Add(new LegendText(countRight, y, Count(entry), TextSize, false, true, TextAnchor.End));
            y += LineHeight;
        }

        if (hidden > 0)
        {
            texts.Add(new LegendText(Padding, y, "... and " + hidden.ToString(CultureInfo.InvariantCulture) + " more", TextSize, false, true, TextAnchor.Start));
            y += LineHeight;
        }

        return shown.Count == 0 ? 0 : countRight - Padding;
    }

    // Moves every piece by the same amount, so the box's corner lands at (left, top).
    private void MoveTo(double left, double top)
    {
        BoxX = left;
        BoxY = top;
        for (int i = 0; i < texts.Count; i++)
        {
            texts[i] = texts[i] with { X = texts[i].X + left, Top = texts[i].Top + top };
        }

        for (int i = 0; i < squares.Count; i++)
        {
            squares[i] = squares[i] with { X = squares[i].X + left, Y = squares[i].Y + top };
        }

        if (Gradient != null)
        {
            Gradient = Gradient with { X = Gradient.X + left, Y = Gradient.Y + top };
        }
    }

    private static string Count(LegendEntry entry)
    {
        return entry.ProvinceCount.ToString(CultureInfo.InvariantCulture);
    }
}
