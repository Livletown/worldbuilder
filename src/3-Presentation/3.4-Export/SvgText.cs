// SvgText.cs (subset 3.4 Export)
//
// WHAT: small helpers for writing SVG text safely:
//   - Number: a number written the same way on every computer ("12.5",
//     never "12,5" on a French computer), rounded to 2 decimals;
//   - Escape: a user's words made safe inside the file ("<" and "&" would
//     otherwise break it; invisible control characters are not allowed in
//     XML at all and are dropped);
//   - Colour: a colour as "#RRGGBB";
//   - NameFor: an attribute's name turned into the name of an SVG data
//     field, for example "Culture" -> "data-culture".
//
// WHY: an SVG file is XML text. One unescaped "<" in a province's name, or
// a comma as decimal sign, and Inkscape or a browser refuses the file.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Export;

/// <summary>Helpers for writing SVG text safely (see the file header).</summary>
public static class SvgText
{
    /// <summary>A number in the file's way: a dot as decimal sign, at most 2 decimals.</summary>
    /// <param name="value">The number.</param>
    /// <returns>For example "12.5", "-3", "0.07".</returns>
    public static string Number(double value)
    {
        return Number(value, 2);
    }

    /// <summary>A number with up to 6 decimals (for line widths and scales, which can be small).</summary>
    /// <param name="value">The number.</param>
    /// <returns>For example "0.012346".</returns>
    public static string Number6(double value)
    {
        return Number(value, 6);
    }

    /// <summary>A number in the file's way: a dot as decimal sign, at most the given decimals.</summary>
    /// <param name="value">The number.</param>
    /// <param name="decimals">The most decimals kept, from 0 to 6.</param>
    /// <returns>For example Number(12.345, 1) is "12.3".</returns>
    public static string Number(double value, int decimals)
    {
        int kept = Math.Clamp(decimals, 0, 6);
        double rounded = Math.Round(value, kept, MidpointRounding.AwayFromZero);

        // -0.001 rounds to "-0"; writing "0" is tidier and means the same.
        if (rounded == 0)
        {
            rounded = 0;
        }

        return rounded.ToString("0." + new string('#', kept), CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// How many decimals map positions need so that rounding moves nothing by
    /// more than a tenth of a picture pixel.
    /// </summary>
    /// <param name="picturePixelsPerUnit">How many picture pixels one map unit covers.</param>
    /// <returns>From 1 to 6. Example: 0.5 pixels per unit needs 1 decimal; 50 needs 3.</returns>
    public static int DecimalsFor(double picturePixelsPerUnit)
    {
        // A tenth of a pixel is 0.1 / p map units; d decimals round by at
        // most 0.5 * 10^-d, so 10^-d <= 0.1 / p is enough: d >= log10(10 p).
        double needed = Math.Ceiling(Math.Log10(Math.Max(picturePixelsPerUnit, 1e-9) * 10));
        return (int)Math.Clamp(needed, 1, 6);
    }

    /// <summary>A user's words made safe inside SVG text or an attribute's quotes.</summary>
    /// <param name="text">The words.</param>
    /// <returns>The words with &amp;, &lt;, &gt;, quotes escaped and control characters dropped.
    /// Example: "Fish &amp; Chips" becomes "Fish &amp;amp; Chips".</returns>
    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder safe = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            switch (c)
            {
                case '&':
                    safe.Append("&amp;");
                    break;
                case '<':
                    safe.Append("&lt;");
                    break;
                case '>':
                    safe.Append("&gt;");
                    break;
                case '"':
                    safe.Append("&quot;");
                    break;
                case '\'':
                    safe.Append("&apos;");
                    break;
                default:
                    // XML 1.0 forbids control characters other than tab and
                    // line breaks, and the "non-characters" FFFE and FFFF.
                    if ((c < ' ' && c != '\t' && c != '\n' && c != '\r') || c == '￾' || c == '￿')
                    {
                        break;
                    }

                    safe.Append(c);
                    break;
            }
        }

        return safe.ToString();
    }

    /// <summary>A colour as "#RRGGBB" (its see-through part is ignored).</summary>
    /// <param name="colour">The colour.</param>
    /// <returns>For example "#1F6FC5".</returns>
    public static string Colour(Color colour)
    {
        return "#" + colour.R.ToString("X2", CultureInfo.InvariantCulture)
            + colour.G.ToString("X2", CultureInfo.InvariantCulture)
            + colour.B.ToString("X2", CultureInfo.InvariantCulture);
    }

    /// <summary>A model colour as "#RRGGBB".</summary>
    /// <param name="colour">The colour.</param>
    /// <returns>For example "#1F6FC5".</returns>
    public static string Colour(MapColour colour)
    {
        return Colour(Color.FromRgb(colour.Red, colour.Green, colour.Blue));
    }

    /// <summary>
    /// The name of an SVG data field for a user's words, different from every name already taken.
    /// Letters and digits are kept (in small letters), anything else becomes "-".
    /// </summary>
    /// <param name="words">For example "Culture" or "Geography: Region".</param>
    /// <param name="taken">Names already used; the new name is added to it.</param>
    /// <returns>For example "data-culture", "data-geography-region", or "data-culture-2" when "data-culture" is taken.</returns>
    public static string NameFor(string words, ISet<string> taken)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(taken);
        StringBuilder name = new StringBuilder("data-");
        bool lastWasDash = true;
        foreach (char c in words)
        {
            // Only plain letters and digits: some programs refuse other
            // characters in names, even ones XML allows [inferred].
            bool plain = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
            if (plain)
            {
                name.Append(char.ToLowerInvariant(c));
                lastWasDash = false;
            }
            else if (!lastWasDash)
            {
                name.Append('-');
                lastWasDash = true;
            }
        }

        string result = name.ToString().TrimEnd('-');
        if (result == "data")
        {
            result = "data-attribute";
        }

        string unique = result;
        for (int n = 2; taken.Contains(unique); n++)
        {
            unique = result + "-" + n.ToString(CultureInfo.InvariantCulture);
        }

        taken.Add(unique);
        return unique;
    }
}
