// SvgFlagStyle.cs
//
// WHAT: the small pieces of SVG that SvgFlagReader.cs needs read from text:
//   - SvgFlagStyle: numbers ("0 0 900 600"), lengths ("12px"), colours
//     ("#c8102e", "red", "rgb(200,16,46)", a gradient's first stop) and
//     transforms ("translate(10,0) rotate(45)");
//   - SvgPaintState: how a shape is painted (fill, stroke, opacities, fill
//     rule), passed down from a group to what is inside it, as SVG does.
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
using Avalonia.Media.Immutable;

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

/// <summary>
/// How an SVG shape is painted, passed down from groups (see the file header).
/// Fill and stroke colours are null for "no paint".
/// </summary>
/// <param name="Fill">The fill colour, or null for none.</param>
/// <param name="FillOpacity">The fill's opacity, 0 to 1.</param>
/// <param name="Stroke">The outline colour, or null for none.</param>
/// <param name="StrokeOpacity">The outline's opacity, 0 to 1.</param>
/// <param name="StrokeWidth">The outline's width.</param>
/// <param name="EvenOdd">True for fill-rule="evenodd".</param>
/// <param name="OwnOpacity">The element's own "opacity" (not passed down: a group's opacity applies once, to the whole group).</param>
/// <param name="Hidden">True for display="none" or visibility="hidden".</param>
public sealed record SvgPaintState(Color? Fill, double FillOpacity, Color? Stroke, double StrokeOpacity, double StrokeWidth, bool EvenOdd,
    double OwnOpacity, bool Hidden)
{
    /// <summary>SVG's starting paint: black fill, no outline, width 1, non-zero fill rule.</summary>
    public static readonly SvgPaintState Start = new SvgPaintState(Colors.Black, 1, null, 1, 1, false, 1, false);

    /// <summary>The paint of an element inside an element painted like this one: its own attributes and style win.</summary>
    /// <param name="element">The element.</param>
    /// <param name="byId">The file's elements by ID (for gradients).</param>
    /// <returns>The element's paint.</returns>
    public SvgPaintState With(XElement element, Dictionary<string, XElement> byId)
    {
        ArgumentNullException.ThrowIfNull(element);
        string? style = (string?)element.Attribute("style");
        SvgPaintState paint = this with { OwnOpacity = 1 };
        string? fill = Read(element, style, "fill");
        if (fill != null)
        {
            Color? colour = SvgFlagStyle.Paint(fill, byId, out bool none);
            paint = none ? paint with { Fill = null } : colour != null ? paint with { Fill = colour } : paint;
        }

        string? stroke = Read(element, style, "stroke");
        if (stroke != null)
        {
            Color? colour = SvgFlagStyle.Paint(stroke, byId, out bool none);
            paint = none ? paint with { Stroke = null } : colour != null ? paint with { Stroke = colour } : paint;
        }

        paint = paint with
        {
            FillOpacity = Fraction(Read(element, style, "fill-opacity")) ?? paint.FillOpacity,
            StrokeOpacity = Fraction(Read(element, style, "stroke-opacity")) ?? paint.StrokeOpacity,
            StrokeWidth = SvgFlagStyle.Length(Read(element, style, "stroke-width")) ?? paint.StrokeWidth,
            OwnOpacity = Fraction(Read(element, style, "opacity")) ?? 1,
        };
        string? rule = Read(element, style, "fill-rule");
        if (rule != null)
        {
            paint = paint with { EvenOdd = rule.Trim() == "evenodd" };
        }

        bool hidden = Read(element, style, "display")?.Trim() == "none" || Read(element, style, "visibility")?.Trim() == "hidden";
        return paint with { Hidden = hidden };
    }

    /// <summary>The fill as a brush, or null for no fill.</summary>
    /// <returns>A brush.</returns>
    public IBrush? FillBrush()
    {
        return Fill == null ? null : new ImmutableSolidColorBrush(Fill.Value, FillOpacity);
    }

    /// <summary>The outline as a pen, or null for no outline.</summary>
    /// <returns>A pen.</returns>
    public IPen? StrokePen()
    {
        if (Stroke == null || StrokeWidth <= 0)
        {
            return null;
        }

        return new ImmutablePen(new ImmutableSolidColorBrush(Stroke.Value, StrokeOpacity), StrokeWidth);
    }

    // A presentation property: the style="..." wins over the attribute, as in SVG.
    private static string? Read(XElement element, string? style, string name)
    {
        return SvgFlagStyle.StyleValue(style, name) ?? (string?)element.Attribute(name);
    }

    // An opacity between 0 and 1 ("0.5" or "50%"), or null when missing or wrong.
    private static double? Fraction(string? text)
    {
        if (text == null)
        {
            return null;
        }

        bool percent = text.Trim().EndsWith('%');
        double? number = SvgFlagStyle.Length(text.Replace("%", "", StringComparison.Ordinal));
        if (number == null)
        {
            return null;
        }

        return Math.Clamp(percent ? number.Value / 100 : number.Value, 0, 1);
    }
}
