// SvgPaintState.cs
//
// WHAT: how an SVG shape is painted (fill, stroke, opacities, fill rule),
// for the flag reader (SvgFlagReader.cs). As in SVG, a group passes its
// paint down to what is inside it, and each element's own attributes and
// style="..." win over what it got.

using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Worldbuilder.Presentation.Rendering;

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
