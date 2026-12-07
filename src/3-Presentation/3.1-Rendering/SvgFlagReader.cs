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
// pictures (image), "use" copies and "symbol" definitions, "switch",
// clipping and masks, patterns, filters, CSS style sheets (<style>); a
// nested svg's own x, y, width, height and viewBox are ignored (it is drawn
// as a plain group). A gradient is drawn in the colour of its first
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
// through external entities: XmlResolver is null), refuses more than
// 20,000 elements, reads groups at most 64 deep, and any error simply
// means "not a picture" (null).
//
// The shapes are read in SvgFlagShapes.cs; colours, numbers and
// transforms in SvgFlagStyle.cs; paint in SvgPaintState.cs.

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
public static partial class SvgFlagReader
{
    /// <summary>Most elements read in one file; a larger file is refused (it is no simple flag).</summary>
    public const int MostElements = 20000;

    /// <summary>Deepest nesting of groups read; deeper elements are left out (a hostile file could otherwise exhaust the program's stack).</summary>
    public const int MostDepth = 64;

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
            XmlReaderSettings settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 20_000_000,
            };
            using MemoryStream stream = new MemoryStream(bytes);
            using XmlReader reader = XmlReader.Create(stream, settings);
            root = XDocument.Load(reader).Root!;
        }
        catch (XmlException)
        {
            return null;
        }

        try
        {
            return Build(root);
        }
        catch (Exception)
        {
            // Any other error while building the picture (a strange number,
            // a geometry Avalonia refuses) also means "not a picture".
            return null;
        }
    }

    // The picture of a loaded file's root element (null when it has no size or is too large).
    private static DrawingImage? Build(XElement? root)
    {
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
        ReadChildren(root, SvgPaintState.Start, byId, drawing, 1);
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
    // "depth" counts the groups around the children; past MostDepth nothing more is read.
    private static void ReadChildren(XElement parent, SvgPaintState inherited, Dictionary<string, XElement> byId, DrawingGroup into, int depth)
    {
        if (depth > MostDepth)
        {
            return;
        }

        foreach (XElement child in parent.Elements())
        {
            Drawing? drawn = ReadElement(child, inherited, byId, depth);
            if (drawn != null)
            {
                into.Children.Add(drawn);
            }
        }
    }

    // One element: a group or a shape, with its own transform and opacity.
    private static Drawing? ReadElement(XElement element, SvgPaintState inherited, Dictionary<string, XElement> byId, int depth)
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
            ReadChildren(element, state, byId, group, depth + 1);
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
}
