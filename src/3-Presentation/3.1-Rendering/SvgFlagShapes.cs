// SvgFlagShapes.cs
//
// WHAT: another part of the SvgFlagReader class ("partial class"): turns
// one SVG shape element (rect, circle, ellipse, line, polyline, polygon,
// path) into an Avalonia geometry, its outline. Painting it is the reader's
// job (SvgFlagReader.cs).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The shapes part of the SVG flag reader (see the file header).</summary>
public static partial class SvgFlagReader
{
    // The outline of a shape element, or null when it is no shape (or a broken one).
    private static Geometry? ShapeOf(XElement element, bool evenOdd)
    {
        switch (element.Name.LocalName)
        {
            case "rect":
                return RectangleOf(element);
            case "circle":
                double radius = Number(element, "r");
                return radius > 0 ? new EllipseGeometry(new Rect(Number(element, "cx") - radius, Number(element, "cy") - radius, 2 * radius, 2 * radius)) : null;
            case "ellipse":
                double rx = Number(element, "rx");
                double ry = Number(element, "ry");
                return rx > 0 && ry > 0 ? new EllipseGeometry(new Rect(Number(element, "cx") - rx, Number(element, "cy") - ry, 2 * rx, 2 * ry)) : null;
            case "line":
                return PathOf("M " + Text(element, "x1") + " " + Text(element, "y1") + " L " + Text(element, "x2") + " " + Text(element, "y2"), false);
            case "polyline":
                return PointsPath((string?)element.Attribute("points"), false, evenOdd);
            case "polygon":
                return PointsPath((string?)element.Attribute("points"), true, evenOdd);
            case "path":
                string? data = (string?)element.Attribute("d");
                return data == null ? null : PathOf(data, evenOdd);
            default:
                return null;
        }
    }

    // A rectangle; rounded corners (rx, ry) are drawn as their radius.
    private static Geometry? RectangleOf(XElement element)
    {
        double width = Number(element, "width");
        double height = Number(element, "height");
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        Rect area = new Rect(Number(element, "x"), Number(element, "y"), width, height);
        double rx = Number(element, "rx");
        double ry = Number(element, "ry");
        if (rx <= 0 && ry <= 0)
        {
            return new RectangleGeometry(area);
        }

        // SVG: a missing radius takes the other one's value.
        return new RectangleGeometry(area, rx > 0 ? rx : ry, ry > 0 ? ry : rx);
    }

    // "points" of a polyline or polygon as a path: M x y L x y ... (Z when closed).
    private static Geometry? PointsPath(string? points, bool closed, bool evenOdd)
    {
        List<double> numbers = SvgFlagStyle.Numbers(points ?? "");
        if (numbers.Count < 4)
        {
            return null;
        }

        System.Text.StringBuilder data = new System.Text.StringBuilder("M");
        for (int i = 0; i + 1 < numbers.Count; i += 2)
        {
            data.Append(i == 0 ? " " : " L ");
            data.Append(numbers[i].ToString("R", CultureInfo.InvariantCulture)).Append(' ');
            data.Append(numbers[i + 1].ToString("R", CultureInfo.InvariantCulture));
        }

        if (closed)
        {
            data.Append(" Z");
        }

        return PathOf(data.ToString(), evenOdd);
    }

    // Avalonia reads SVG path data itself ("path markup", the same letters
    // M, L, H, V, C, S, Q, T, A, Z as SVG). The letters in front choose the
    // fill rule, as in WPF's path markup: "F0" even-odd (SVG
    // fill-rule="evenodd"), "F1" non-zero (SVG's default). A broken path
    // gives null.
    private static Geometry? PathOf(string data, bool evenOdd)
    {
        try
        {
            return Geometry.Parse((evenOdd ? "F0 " : "F1 ") + data);
        }
        catch (Exception problem) when (problem is FormatException || problem is InvalidDataException
            || problem is ArgumentException || problem is IndexOutOfRangeException || problem is InvalidOperationException)
        {
            return null;
        }
    }

    // A number attribute such as x="10" or x="10px"; 0 when missing or not a plain length (such as "50%").
    private static double Number(XElement element, string name)
    {
        return SvgFlagStyle.Length((string?)element.Attribute(name)) ?? 0;
    }

    // A number attribute as invariant text for path data ("0" when missing or wrong).
    private static string Text(XElement element, string name)
    {
        return Number(element, name).ToString("R", CultureInfo.InvariantCulture);
    }
}
