// SvgFlagReader.cs
//
// WHAT: turns an SVG file (a flag drawn in Inkscape, or found online) into
// a picture the screen can draw (an Avalonia DrawingImage), for the flags
// of states (format 1.20, spec 2.6). It reads the SIMPLE PART of SVG that
// flags are made of:
//   - shapes: rect, circle, ellipse, line, polyline, polygon, path;
//   - groups (g), nested svg and "a" links, drawn as groups;
//   - fill, stroke, stroke-width, opacity, fill-opacity, stroke-opacity,
//     fill-rule, written as attributes or in a style="..." attribute, and
//     passed from a group to what is inside it;
//   - transform (translate, scale, rotate, skewX, skewY, matrix);
//   - the size from viewBox, else from width and height.
// NOT drawn (left out, the rest of the flag is still shown): text, embedded
// pictures (image), "use" copies, clipping and masks, patterns, filters,
// CSS style sheets (<style>). A gradient is drawn in the colour of its first
// stop, so a shaded flag keeps roughly its colours.
//
// WHY OUR OWN READER: the usual library for SVG in Avalonia apps (Svg.Skia)
// depends on the SVG.NET library, licensed MS-PL, which the Free Software
// Foundation lists as incompatible with the GPL; the repository accepts
// only GPL-compatible packages (CLAUDE.md). Flags are simple drawings, so
// this small reader covers almost all of them [inferred: most flags on
// Wikimedia Commons are made of rectangles, paths and circles].
//
// WHY SAFE AGAINST STRANGE FILES: a map can come from a friend. The reader
// refuses DTDs (no "billion laughs" entity bombs, no reading of other files
// through external entities: XmlResolver is null), stops after 20,000
// elements, and any error simply means "not a picture" (null).
//
// The colours, numbers and transforms are read in SvgFlagStyle.cs.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Reads simple SVG flags (see the file header).</summary>
public static class SvgFlagReader
{
    /// <summary>Most elements read in one file; a larger file is refused (it is no simple flag).</summary>
    public const int MostElements = 20000;

    /// <summary>
    /// Reads an SVG file into a picture whose size is the SVG's viewBox (or
    /// its width and height).
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The picture, or null when the bytes are not a readable SVG with a size.</returns>
    public static DrawingImage? Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        XElement root;
        try
        {
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using MemoryStream stream = new MemoryStream(bytes);
            using XmlReader reader = XmlReader.Create(stream, settings);
            root = XDocument.Load(reader).Root!;
        }
        catch (XmlException)
        {
            return null;
        }

        if (root == null || root.Name.LocalName != "svg")
        {
            return null;
        }

        Rect? box = ViewBoxOf(root);
        if (box == null)
        {
            return null;
        }

        Dictionary<string, XElement> byId = new Dictionary<string, XElement>(StringComparer.Ordinal);
        int count = 0;
        foreach (XElement element in root.DescendantsAndSelf())
        {
            count++;
            string? id = (string?)element.Attribute("id");
            if (id != null)
            {
                byId[id] = element;
            }
        }

        if (count > MostElements)
        {
            return null;
        }

        DrawingGroup drawing = new DrawingGroup();
        ReadChildren(root, SvgPaintState.Start, byId, drawing);
        return new DrawingImage(drawing) { Viewbox = box.Value };
    }

    // The area the picture shows: viewBox="minX minY width height", else
    // width and height (from 0, 0). Null when there is no usable size.
    private static Rect? ViewBoxOf(XElement root)
    {
        string? viewBox = (string?)root.Attribute("viewBox");
        if (viewBox != null)
        {
            List<double> numbers = SvgFlagStyle.Numbers(viewBox);
            if (numbers.Count == 4 && numbers[2] > 0 && numbers[3] > 0)
            {
                return new Rect(numbers[0], numbers[1], numbers[2], numbers[3]);
            }

            return null;
        }

        double? width = SvgFlagStyle.Length((string?)root.Attribute("width"));
        double? height = SvgFlagStyle.Length((string?)root.Attribute("height"));
        if (width == null || height == null || width <= 0 || height <= 0)
        {
            return null;
        }

        return new Rect(0, 0, width.Value, height.Value);
    }

    // Reads every child of a group (or of the root) into the drawing.
    private static void ReadChildren(XElement parent, SvgPaintState inherited, Dictionary<string, XElement> byId, DrawingGroup into)
    {
        foreach (XElement child in parent.Elements())
        {
            Drawing? drawn = ReadElement(child, inherited, byId);
            if (drawn != null)
            {
                into.Children.Add(drawn);
            }
        }
    }

    // One element: a group or a shape, with its own transform and opacity.
    private static Drawing? ReadElement(XElement element, SvgPaintState inherited, Dictionary<string, XElement> byId)
    {
        SvgPaintState state = inherited.With(element, byId);
        if (state.Hidden)
        {
            return null;
        }

        DrawingGroup group = new DrawingGroup();
        string name = element.Name.LocalName;
        if (name == "g" || name == "svg" || name == "a")
        {
            ReadChildren(element, state, byId, group);
        }
        else
        {
            Geometry? shape = ShapeOf(element, state.EvenOdd);
            if (shape == null)
            {
                return null;  // not a shape this reader draws (text, image, defs...)
            }

            group.Children.Add(new GeometryDrawing { Geometry = shape, Brush = state.FillBrush(), Pen = state.StrokePen() });
        }

        Matrix? transform = SvgFlagStyle.Transform((string?)element.Attribute("transform"));
        if (transform != null)
        {
            group.Transform = new MatrixTransform(transform.Value);
        }

        group.Opacity = state.OwnOpacity;
        return group;
    }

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
