// MapColour.cs
//
// WHAT: a colour as three numbers from 0 to 255 (red, green, blue), written
// in files as "#rrggbb" (for example "#3a7bd5"), like colours on web pages.
//
// WHY OUR OWN TYPE: the model (set 1) must not use the screen toolkit
// (Avalonia), which has its own colour type. The screen turns a MapColour
// into its own colour when it draws (subset 3.1).
//
// WHY PLAIN ARITHMETIC IN Blend: the rules (CLAUDE.md, rule 7) ask for
// identical results on Windows and macOS; whole-number rounding of simple
// sums gives exactly that.

using System;
using System.Globalization;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// A colour (red, green, blue, each 0 to 255).
/// Example: <c>MapColour.TryParse("#ff8000", out MapColour orange)</c> gives 255, 128, 0.
/// </summary>
/// <param name="Red">Red, 0 to 255.</param>
/// <param name="Green">Green, 0 to 255.</param>
/// <param name="Blue">Blue, 0 to 255.</param>
public readonly record struct MapColour(byte Red, byte Green, byte Blue)
{
    /// <summary>Reads a colour written "#rrggbb" (six hexadecimal digits, upper or lower case).</summary>
    /// <param name="text">For example "#3a7bd5".</param>
    /// <param name="colour">The colour read, or black when the text is not valid.</param>
    /// <returns>True when the text is a valid colour.</returns>
    public static bool TryParse(string? text, out MapColour colour)
    {
        colour = new MapColour(0, 0, 0);
        if (text == null || text.Length != 7 || text[0] != '#')
        {
            return false;
        }

        // NumberStyles.AllowHexSpecifier: the digits 0-9 and a-f only, no sign or spaces.
        bool ok = int.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value);
        if (!ok)
        {
            return false;
        }

        colour = new MapColour((byte)((value >> 16) & 0xFF), (byte)((value >> 8) & 0xFF), (byte)(value & 0xFF));
        return true;
    }

    /// <summary>Writes the colour as "#rrggbb" in lower case, for example "#3a7bd5".</summary>
    /// <returns>The colour as text.</returns>
    public string ToHex()
    {
        return "#" + Red.ToString("x2", CultureInfo.InvariantCulture)
            + Green.ToString("x2", CultureInfo.InvariantCulture)
            + Blue.ToString("x2", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A colour part of the way from one colour to another (for number
    /// attributes: low values get the first colour, high values the second).
    /// </summary>
    /// <param name="from">The colour at 0.</param>
    /// <param name="to">The colour at 1.</param>
    /// <param name="amount">How far, from 0 to 1 (values outside are clamped).</param>
    /// <returns>The mixed colour. Example: black to white at 0.5 gives 128, 128, 128.</returns>
    public static MapColour Blend(MapColour from, MapColour to, double amount)
    {
        double t = amount;
        if (double.IsNaN(t) || t < 0)
        {
            t = 0;
        }
        else if (t > 1)
        {
            t = 1;
        }

        return new MapColour(Mix(from.Red, to.Red, t), Mix(from.Green, to.Green, t), Mix(from.Blue, to.Blue, t));
    }

    // One channel: a straight line from "a" to "b", rounded to the nearest
    // whole number (halves away from zero, the same on every computer).
    private static byte Mix(byte a, byte b, double t)
    {
        double value = a + ((b - a) * t);
        return (byte)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
