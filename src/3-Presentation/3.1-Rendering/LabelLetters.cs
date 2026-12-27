// LabelLetters.cs
//
// WHAT: the letters of the names on the map, in one font: for each letter,
// its outline as a shape (a Geometry) and how wide it is. The shapes are
// made once at a fixed size (100 units) and kept; the names are then made
// of these shapes moved, turned and scaled into place (NameLabels.cs).
//
// WHY LETTER BY LETTER: a name that follows a curve must turn each letter
// on its own, as on the project owner's Crusader Kings example. Drawing
// letters as shapes (not as text) also lets each one get an outline, which
// keeps the name readable on any colour of the map.
//
// Known limit [inferred]: letters placed one by one lose "kerning" (the
// small adjustments between pairs such as "AV"); with the default letter
// spacing this is hardly visible.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The letters of one font, as shapes, kept once made (see the file header).</summary>
internal sealed class LabelLetters
{
    /// <summary>The size letters are made at; a name of font size S scales them by S / 100.</summary>
    public const double MadeSize = 100;

    private readonly Typeface typeface;
    private readonly double capitalMiddle;
    private readonly Dictionary<string, Letter> letters = new Dictionary<string, Letter>(StringComparer.Ordinal);

    /// <summary>Prepares the letters of a look's font (nothing is made until asked).</summary>
    /// <param name="look">The look: font name, bold, italic.</param>
    public LabelLetters(MapLook look)
        : this(TypefaceOf(look))
    {
    }

    /// <summary>Prepares the letters of a font (nothing is made until asked).</summary>
    /// <param name="typeface">The font.</param>
    public LabelLetters(Typeface typeface)
    {
        this.typeface = typeface;

        // Half the height of the capitals above the baseline: letters are
        // moved up by it, so the name's path runs through their middle.
        // Measured on the letter "H": from its top to the baseline.
        double capitalHeight = 0.7 * MadeSize;
        FormattedText sample = new FormattedText("H", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, MadeSize, Brushes.Black);
        Geometry? outline = sample.BuildGeometry(new Point(0, 0));
        if (outline != null && outline.Bounds.Height > 0)
        {
            capitalHeight = sample.Baseline - outline.Bounds.Top;
        }

        capitalMiddle = capitalHeight / 2;
    }

    /// <summary>Half the height of the capitals, for letters of size 100.</summary>
    public double CapitalMiddle
    {
        get { return capitalMiddle; }
    }

    /// <summary>The letters of one look: the usual ones, and the slanted ones for names always in italic (vassals, format 1.33).</summary>
    /// <param name="Usual">The look's own letters.</param>
    /// <param name="Italic">The same font in italic (the same letters when the look is already in italic).</param>
    public sealed record Pair(LabelLetters Usual, LabelLetters Italic)
    {
        /// <summary>Prepares the letters of a look (nothing is made until asked).</summary>
        /// <param name="look">The look.</param>
        /// <returns>The two sets of letters.</returns>
        public static Pair For(MapLook look)
        {
            LabelLetters usual = new LabelLetters(look);
            return new Pair(usual, look.Italic ? usual : new LabelLetters(look with { Italic = true }));
        }

        /// <summary>The letters for one region's name.</summary>
        /// <param name="naming">The map mode.</param>
        /// <param name="key">The region's key.</param>
        /// <returns>The italic letters when the map mode asks for them there, otherwise the usual ones.</returns>
        public LabelLetters Of(IRegionNaming naming, string key)
        {
            return naming.IsItalicRegion(key) ? Italic : Usual;
        }
    }

    private static Typeface TypefaceOf(MapLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        FontFamily family = new FontFamily(look.FontFamily);
        return new Typeface(family, look.Italic ? FontStyle.Italic : FontStyle.Normal, look.Bold ? FontWeight.Bold : FontWeight.Normal);
    }

    /// <summary>One letter: its outline at size 100, centred on its middle, and its width.</summary>
    /// <param name="Shape">The outline (null for a space or a letter the font cannot draw).</param>
    /// <param name="Width">How far the next letter starts, at size 100.</param>
    public sealed record Letter(Geometry? Shape, double Width);

    /// <summary>Splits a text into its letters, as the reader sees them (an accented letter stays one).</summary>
    /// <param name="text">The text.</param>
    /// <returns>The letters, in order.</returns>
    public static List<string> Split(string text)
    {
        List<string> parts = new List<string>();
        TextElementEnumerator walker = StringInfo.GetTextElementEnumerator(text);
        while (walker.MoveNext())
        {
            parts.Add(walker.GetTextElement());
        }

        return parts;
    }

    /// <summary>A letter's outline and width (made the first time, then kept).</summary>
    /// <param name="letter">One letter, as given by <see cref="Split"/>.</param>
    /// <returns>The letter.</returns>
    public Letter Get(string letter)
    {
        if (!letters.TryGetValue(letter, out Letter? made))
        {
            FormattedText text = new FormattedText(letter, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, MadeSize, Brushes.Black);
            double width = text.WidthIncludingTrailingWhitespace;

            // The text's top-left corner, placed so that the letter's middle
            // (half its width, half the capitals' height) is at (0, 0).
            Geometry? shape = string.IsNullOrWhiteSpace(letter) ? null : text.BuildGeometry(new Point(-width / 2, capitalMiddle - text.Baseline));
            made = new Letter(shape, width);
            letters.Add(letter, made);
        }

        return made;
    }

    /// <summary>How wide a text is when written, divided by its font size (letter spacing included).</summary>
    /// <param name="text">The text, already in capitals if wanted.</param>
    /// <param name="letterSpacing">Extra space between letters, as a share of the font size.</param>
    /// <returns>The width per unit of font size, for example 5.2.</returns>
    public double WidthPerSize(string text, double letterSpacing)
    {
        List<string> parts = Split(text);
        double width = 0;
        foreach (string part in parts)
        {
            width += Get(part).Width / MadeSize;
        }

        return width + (letterSpacing * Math.Max(0, parts.Count - 1));
    }
}
