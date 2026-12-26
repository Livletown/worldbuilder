// InkPainter.cs
//
// WHAT: paints the strokes of subset 1.15 (InkStroke) with Avalonia, and
// keeps each symbol's shapes ready for the next time.
//
// WHY A CACHE: a forest is a few hundred trees made from 12 drawings.
// Preparing a drawing costs far more than stamping it, so each is prepared
// once. Neighbouring lines of the same width are joined in one shape, which
// the graphics library draws much faster than one line at a time.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Paints ink strokes (see the file header).</summary>
public sealed class InkPainter
{
    /// <summary>The thinnest line, in screen pixels: thinner ones would turn grey and vanish on a small symbol.</summary>
    public const double FinestLine = 0.5;

    private readonly Dictionary<(string Kind, int Variant), IReadOnlyList<PreparedInk>> prepared =
        new Dictionary<(string Kind, int Variant), IReadOnlyList<PreparedInk>>();

    // Brushes and pens of the last palette, by tone and by line width.
    private readonly Dictionary<InkTone, IBrush> brushes = new Dictionary<InkTone, IBrush>();
    private readonly Dictionary<(double Width, InkTone Tone), IPen> pens = new Dictionary<(double Width, InkTone Tone), IPen>();
    private InkPalette? palette;

    /// <summary>Sets the colours used from now on.</summary>
    /// <param name="colours">The palette.</param>
    public void Use(InkPalette colours)
    {
        ArgumentNullException.ThrowIfNull(colours);
        if (!ReferenceEquals(palette, colours))
        {
            palette = colours;
            brushes.Clear();
            pens.Clear();
        }
    }

    /// <summary>Paints one symbol.</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="kindId">Its kind.</param>
    /// <param name="variant">Its variant number.</param>
    /// <param name="foot">Where it stands, in the units of the context.</param>
    /// <param name="size">Its width, in the same units.</param>
    /// <param name="mirrored">True to flip it left to right.</param>
    /// <param name="finest">No line is drawn thinner than this, in the units of the context.</param>
    public void PaintSymbol(DrawingContext context, string kindId, int variant, Point foot, double size, bool mirrored, double finest)
    {
        ArgumentNullException.ThrowIfNull(context);
        Matrix place = new Matrix(mirrored ? -size : size, 0, 0, size, foot.X, foot.Y);
        using (context.PushTransform(place))
        {
            Paint(context, PreparedSymbol(kindId, variant), finest / size);
        }
    }

    /// <summary>Paints prepared strokes as they are.</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="shapes">The prepared strokes.</param>
    /// <param name="finest">No line is drawn thinner than this, in the strokes' units.</param>
    public void Paint(DrawingContext context, IReadOnlyList<PreparedInk> shapes, double finest = 0)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(shapes);
        foreach (PreparedInk shape in shapes)
        {
            context.DrawGeometry(
                shape.Fill == InkTone.None ? null : BrushOf(shape.Fill),
                shape.Width > 0 ? PenOf(Math.Max(shape.Width, finest), shape.Line) : null,
                shape.Geometry);
        }
    }

    /// <summary>Turns strokes into shapes ready to be drawn, joining neighbouring lines of the same width.</summary>
    /// <param name="strokes">The strokes, in painting order.</param>
    /// <returns>The shapes, in painting order.</returns>
    public static IReadOnlyList<PreparedInk> Prepare(IReadOnlyList<InkStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        List<PreparedInk> shapes = new List<PreparedInk>();
        int index = 0;
        while (index < strokes.Count)
        {
            InkStroke first = strokes[index];
            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext path = geometry.Open())
            {
                AddTo(path, first);
                index++;
                // Only pure lines are joined: filled shapes must cover each other in order.
                while (first.Fill == InkTone.None && index < strokes.Count
                    && strokes[index].Fill == InkTone.None && strokes[index].Width == first.Width && strokes[index].Line == first.Line)
                {
                    AddTo(path, strokes[index]);
                    index++;
                }
            }

            shapes.Add(new PreparedInk(geometry, first.Width, first.Fill, first.Line));
        }

        return shapes;
    }

    private IReadOnlyList<PreparedInk> PreparedSymbol(string kindId, int variant)
    {
        (string Kind, int Variant) key = (kindId, SymbolDrawings.VariantOf(variant));
        if (!prepared.TryGetValue(key, out IReadOnlyList<PreparedInk>? shapes))
        {
            shapes = Prepare(SymbolDrawings.For(kindId, variant));
            prepared.Add(key, shapes);
        }

        return shapes;
    }

    private static void AddTo(StreamGeometryContext path, InkStroke stroke)
    {
        IReadOnlyList<Position> points = stroke.Points;
        if (points.Count == 0)
        {
            return;
        }

        path.BeginFigure(new Point(points[0].X, points[0].Y), stroke.Fill != InkTone.None);
        for (int i = 1; i < points.Count; i++)
        {
            path.LineTo(new Point(points[i].X, points[i].Y));
        }

        path.EndFigure(stroke.Closed);
    }

    private IBrush BrushOf(InkTone tone)
    {
        if (!brushes.TryGetValue(tone, out IBrush? brush))
        {
            brush = new SolidColorBrush(palette!.ColourOf(tone)).ToImmutable();
            brushes.Add(tone, brush);
        }

        return brush;
    }

    private IPen PenOf(double width, InkTone tone)
    {
        if (!pens.TryGetValue((width, tone), out IPen? pen))
        {
            if (pens.Count > 200)
            {
                pens.Clear();  // many zooms give many widths: start again rather than grow for ever
            }

            pen = new Pen(new SolidColorBrush(palette!.LineColourOf(tone)), width, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round).ToImmutable();
            pens.Add((width, tone), pen);
        }

        return pen;
    }
}

/// <summary>Strokes ready to be drawn: a shape, its line width and its fill.</summary>
/// <param name="Geometry">The shape.</param>
/// <param name="Width">The line's width (0: none).</param>
/// <param name="Fill">The fill (None: only lines).</param>
/// <param name="Line">The colour of the line.</param>
public sealed record PreparedInk(StreamGeometry Geometry, double Width, InkTone Fill, InkTone Line);
