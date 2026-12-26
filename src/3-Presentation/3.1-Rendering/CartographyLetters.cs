// CartographyLetters.cs
//
// WHAT: the texts of the Cartography layer: their three old fonts, and each
// letter's place along a straight or bent line.
//
// HOW A BENT TEXT IS LAID: on an arc of a circle. Bend 1 is half a circle
// (180 degrees), so an arc as long as the text has the radius
// length / (bend * pi). Each letter is turned to follow the arc.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Lays out the texts of the Cartography layer (see the file header).</summary>
public sealed class CartographyLetters
{
    private const string FontFolder = "avares://Worldbuilder.Presentation/Assets/Fonts";
    private const int MostKept = 3000;

    private readonly Dictionary<LetterStyle, LabelLetters> fonts = new Dictionary<LetterStyle, LabelLetters>();
    private readonly Dictionary<(string Text, LetterStyle Style, double Bend, double Spacing), LaidText> kept =
        new Dictionary<(string Text, LetterStyle Style, double Bend, double Spacing), LaidText>();

    /// <summary>The font of a lettering.</summary>
    /// <param name="style">The lettering.</param>
    /// <returns>The font, from the app's own files, so it is the same on every computer.</returns>
    public static Typeface TypefaceOf(LetterStyle style)
    {
        return style switch
        {
            LetterStyle.Gothic => new Typeface(new FontFamily(FontFolder + "#UnifrakturMaguntia")),
            LetterStyle.Italic => new Typeface(new FontFamily(FontFolder + "#IM FELL English"), FontStyle.Italic),
            _ => new Typeface(new FontFamily(FontFolder + "#IM FELL English")),
        };
    }

    /// <summary>The file of a lettering's font, inside the app.</summary>
    /// <param name="style">The lettering.</param>
    /// <returns>The address, for AssetLoader.</returns>
    public static Uri FileOf(LetterStyle style)
    {
        string name = style switch
        {
            LetterStyle.Gothic => "UnifrakturMaguntia-Book.ttf",
            LetterStyle.Italic => "IMFellEnglish-Italic.ttf",
            _ => "IMFellEnglish-Regular.ttf",
        };
        return new Uri(FontFolder + "/" + name);
    }

    /// <summary>Lays out a text at size 1, with its middle at (0, 0), not turned.</summary>
    /// <param name="text">The words.</param>
    /// <param name="style">The lettering.</param>
    /// <param name="bend">0 straight, 1 half a circle upwards, -1 half a circle downwards.</param>
    /// <param name="spacing">Extra space between letters, compared with their height.</param>
    /// <returns>The letters and the text's length.</returns>
    public LaidText Lay(string text, LetterStyle style, double bend, double spacing)
    {
        ArgumentNullException.ThrowIfNull(text);
        (string Text, LetterStyle Style, double Bend, double Spacing) key = (text, style, bend, spacing);
        if (!kept.TryGetValue(key, out LaidText? laid))
        {
            if (kept.Count >= MostKept)
            {
                kept.Clear();
            }

            laid = LayNew(text, style, bend, spacing);
            kept.Add(key, laid);
        }

        return laid;
    }

    /// <summary>The place and direction of a point of a bent line, whose middle is at (0, 0).</summary>
    /// <param name="along">How far from the middle, along the line.</param>
    /// <param name="length">The line's whole length.</param>
    /// <param name="bend">How much it is bent (see <see cref="Lay"/>).</param>
    /// <returns>The place, and the direction there as an angle (clockwise).</returns>
    public static (Point Place, double Angle) OnArc(double along, double length, double bend)
    {
        if (Math.Abs(bend) < 0.01 || length <= 0)
        {
            return (new Point(along, 0), 0);
        }

        double radius = length / (bend * Math.PI);  // negative for a line bent downwards
        double angle = along / radius;
        return (new Point(radius * Math.Sin(angle), radius * (1 - Math.Cos(angle))), angle);
    }

    private LaidText LayNew(string text, LetterStyle style, double bend, double spacing)
    {
        if (!fonts.TryGetValue(style, out LabelLetters? letters))
        {
            letters = new LabelLetters(TypefaceOf(style));
            fonts.Add(style, letters);
        }

        double length = letters.WidthPerSize(text, spacing);
        double along = -length / 2;
        List<PlacedLetter> placed = new List<PlacedLetter>();
        foreach (string part in LabelLetters.Split(text))
        {
            LabelLetters.Letter letter = letters.Get(part);
            double width = letter.Width / LabelLetters.MadeSize;
            if (letter.Shape != null)
            {
                (Point place, double angle) = OnArc(along + (width / 2), length, bend);
                Matrix where = Matrix.CreateScale(1 / LabelLetters.MadeSize, 1 / LabelLetters.MadeSize)
                    * Matrix.CreateRotation(angle)
                    * Matrix.CreateTranslation(place.X, place.Y);
                placed.Add(new PlacedLetter(letter.Shape, where));
            }

            along += width + spacing;
        }

        return new LaidText(placed, length, letters.CapitalMiddle / LabelLetters.MadeSize);
    }
}

/// <summary>A text ready to be drawn, at size 1.</summary>
public sealed class LaidText
{
    /// <summary>Keeps the letters of a text.</summary>
    /// <param name="letters">The letters, each with its place.</param>
    /// <param name="length">The text's length.</param>
    /// <param name="capitalMiddle">Half the height of its capitals.</param>
    internal LaidText(IReadOnlyList<PlacedLetter> letters, double length, double capitalMiddle)
    {
        CapitalMiddle = capitalMiddle;
        Letters = letters;
        Length = length;
    }

    /// <summary>The letters, each with its place.</summary>
    internal IReadOnlyList<PlacedLetter> Letters { get; }

    /// <summary>Half the height of its capitals at size 1: how far the letters' foot lies under the text's line.</summary>
    public double CapitalMiddle { get; }

    /// <summary>The text's length at size 1.</summary>
    public double Length { get; }
}
