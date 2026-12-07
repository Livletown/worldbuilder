// SvgFlagStyle.cs
//
// WHAT: the small pieces of SVG that SvgFlagReader.cs needs read from text:
// numbers ("0 0 900 600"), lengths ("12px"), colours ("#c8102e", "red",
// "rgb(200,16,46)", a gradient's first stop), styles and transforms
// ("translate(10,0) rotate(45)"). How a shape is painted is in
// SvgPaintState.cs.
//
// WHY THE ORDER OF TRANSFORMS IS REVERSED: in SVG, "translate(10,0)
// rotate(45)" turns a point first and moves it after (the right-most
// transform acts first) [established: SVG 1.1, section 7.6]. Avalonia
// multiplies matrices so that "a * b" means "a, then b". So each new
// transform read from the left goes AFTER the ones on its right:
// total = next * total.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Reads numbers, lengths, colours and transforms of SVG text (see the file header).</summary>
public static class SvgFlagStyle
{
    // A number as SVG writes it: "-12", "3.5", ".5", "1e-3".
    private static readonly Regex NumberPattern = new Regex(@"[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?", RegexOptions.CultureInvariant);

    // One transform: a name and what is between its brackets.
    private static readonly Regex TransformPattern = new Regex(@"([a-zA-Z]+)\s*\(([^)]*)\)", RegexOptions.CultureInvariant);

    /// <summary>Every number in a text, in order. Example: "0,0 900 600" gives 0, 0, 900, 600.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The numbers (none when there are none).</returns>
    public static List<double> Numbers(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<double> numbers = new List<double>();
        foreach (Match match in NumberPattern.Matches(text))
        {
            if (double.TryParse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number))
            {
                numbers.Add(number);
            }
        }

        return numbers;
    }

    /// <summary>
    /// A length such as "12", "12px" or "30mm" as a number (the unit is left
    /// aside: a flag only needs the ratio of its width to its height, and
    /// both are written in the same unit). A percentage gives null.
    /// </summary>
    /// <param name="text">The text, or null.</param>
    /// <returns>The number, or null when missing, a percentage or not a number.</returns>
    public static double? Length(string? text)
    {
        if (text == null || text.Contains('%'))
        {
            return null;
        }

        Match match = NumberPattern.Match(text.Trim());
        if (!match.Success || match.Index != 0)
        {
            return null;
        }

        return double.TryParse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number)
            ? number
            : null;
    }

    /// <summary>A "transform" attribute as one matrix (see the file header), or null when there is none or none is understood.</summary>
    /// <param name="text">The attribute's text, or null.</param>
    /// <returns>The matrix, or null.</returns>
    public static Matrix? Transform(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        Matrix total = Matrix.Identity;
        bool any = false;
        foreach (Match match in TransformPattern.Matches(text))
        {
            Matrix? one = OneTransform(match.Groups[1].Value, Numbers(match.Groups[2].Value));
            if (one != null)
            {
                total = one.Value * total;
                any = true;
            }
        }

        return any ? total : null;
    }

    // One SVG transform function as a matrix (null when unknown or wrong).
    private static Matrix? OneTransform(string name, List<double> n)
    {
        switch (name)
        {
            case "matrix":
                return n.Count == 6 ? new Matrix(n[0], n[1], n[2], n[3], n[4], n[5]) : null;
            case "translate":
                return n.Count >= 1 ? Matrix.CreateTranslation(n[0], n.Count >= 2 ? n[1] : 0) : null;
            case "scale":
                return n.Count >= 1 ? Matrix.CreateScale(n[0], n.Count >= 2 ? n[1] : n[0]) : null;
            case "rotate":
                if (n.Count < 1)
                {
                    return null;
                }

                Matrix turn = Matrix.CreateRotation(n[0] * Math.PI / 180);
                if (n.Count >= 3)
                {
                    // rotate(a, cx, cy): move the centre to 0, turn, move back.
                    return Matrix.CreateTranslation(-n[1], -n[2]) * turn * Matrix.CreateTranslation(n[1], n[2]);
                }

                return turn;
            case "skewX":
                return n.Count >= 1 ? Matrix.CreateSkew(n[0] * Math.PI / 180, 0) : null;
            case "skewY":
                return n.Count >= 1 ? Matrix.CreateSkew(0, n[0] * Math.PI / 180) : null;
            default:
                return null;
        }
    }

    /// <summary>
    /// Reads a paint ("fill" or "stroke"). "none" gives a paint with no
    /// colour; "url(#id)" naming a gradient gives its first stop's colour;
    /// "currentColor" and unknown texts give null (keep the inherited paint).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="byId">The file's elements by ID (to find gradients).</param>
    /// <param name="isNone">True when the text is "none".</param>
    /// <returns>The colour, or null.</returns>
    public static Color? Paint(string text, Dictionary<string, XElement> byId, out bool isNone)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(byId);
        string trimmed = text.Trim();
        isNone = trimmed == "none" || trimmed == "transparent";
        if (isNone)
        {
            return null;
        }

        if (trimmed.StartsWith("url(", StringComparison.Ordinal))
        {
            return GradientColour(trimmed, byId);
        }

        return Colour(trimmed);
    }

    /// <summary>A colour: "#rgb", "#rrggbb", "#rrggbbaa", a name such as "red", or "rgb(200, 16, 46)".</summary>
    /// <param name="text">The text.</param>
    /// <returns>The colour, or null when it is not one.</returns>
    public static Color? Colour(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string trimmed = text.Trim();
        if (trimmed.Length == 9 && trimmed[0] == '#')
        {
            // CSS writes the opacity LAST (#rrggbbaa); Avalonia expects it first (#aarrggbb).
            trimmed = "#" + trimmed.Substring(7, 2) + trimmed.Substring(1, 6);
        }

        if (trimmed.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
        {
            return RgbColour(trimmed);
        }

        return Color.TryParse(trimmed, out Color colour) ? colour : null;
    }

    // "rgb(200, 16, 46)" or "rgb(78%, 6%, 18%)" (an "rgba" opacity is left out).
    private static Color? RgbColour(string text)
    {
        int open = text.IndexOf('(');
        int close = text.IndexOf(')');
        if (open < 0 || close < open)
        {
            return null;
        }

        string inside = text.Substring(open + 1, close - open - 1);
        List<double> parts = Numbers(inside);
        if (parts.Count < 3)
        {
            return null;
        }

        bool percent = inside.Contains('%');
        byte[] channels = new byte[3];
        for (int i = 0; i < 3; i++)
        {
            double value = percent ? parts[i] * 255 / 100 : parts[i];
            channels[i] = (byte)Math.Round(Math.Clamp(value, 0, 255));
        }

        return Color.FromRgb(channels[0], channels[1], channels[2]);
    }

    // "url(#flagRed)" naming a linear or radial gradient: its first stop's
    // colour (stops may also come from another gradient named by href).
    private static Color? GradientColour(string text, Dictionary<string, XElement> byId)
    {
        int hash = text.IndexOf('#');
        int close = text.IndexOf(')');
        if (hash < 0 || close < hash)
        {
            return null;
        }

        string id = text.Substring(hash + 1, close - hash - 1).Trim();
        for (int hops = 0; hops < 5 && byId.TryGetValue(id, out XElement? gradient); hops++)
        {
            foreach (XElement stop in gradient.Elements())
            {
                if (stop.Name.LocalName == "stop")
                {
                    string? stopColour = (string?)stop.Attribute("stop-color") ?? StyleValue((string?)stop.Attribute("style"), "stop-color");
                    return stopColour == null ? null : Colour(stopColour);
                }
            }

            // No stop of its own: follow href="#other" (or xlink:href).
            string? link = null;
            foreach (XAttribute attribute in gradient.Attributes())
            {
                if (attribute.Name.LocalName == "href")
                {
                    link = attribute.Value;
                }
            }

            if (link == null || !link.StartsWith('#'))
            {
                return null;
            }

            id = link.Substring(1);
        }

        return null;
    }

    /// <summary>One property of a style="a: b; c: d" text, or null. Example: StyleValue("fill:#fff; stroke:none", "fill") is "#fff".</summary>
    /// <param name="style">The style text, or null.</param>
    /// <param name="name">The property's name.</param>
    /// <returns>Its value, trimmed, or null when absent.</returns>
    public static string? StyleValue(string? style, string name)
    {
        if (style == null)
        {
            return null;
        }

        foreach (string part in style.Split(';'))
        {
            int colon = part.IndexOf(':');
            if (colon > 0 && part.Substring(0, colon).Trim() == name)
            {
                return part.Substring(colon + 1).Trim();
            }
        }

        return null;
    }
}
