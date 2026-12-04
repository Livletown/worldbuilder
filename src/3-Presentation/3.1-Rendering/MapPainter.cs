// MapPainter.cs
//
// WHAT: draws one picture of the map: the background, every visible
// province filled with its colour and outlined (PaintMap), and a thicker
// outline round the province under the cursor (PaintHighlight).
//
// WHY: kept apart from MapView (which handles the mouse) so that drawing
// can be tested and timed on its own, for example into an image.
//
// How it stays fast (design document, "Display" and "Level of detail"):
//   - only provinces whose box touches the visible part are drawn
//     (the spatial index answers this);
//   - borders are drawn with fewer positions when zoomed out (DetailLevels);
//   - shapes are prepared once (ProvinceShapes); drawing reuses them.
// Shapes are kept in map units; one transform (the viewport) moves and
// scales them all, so panning never rebuilds anything. The map and the
// highlight are separate so that MapView can redraw the highlight alone
// when the cursor moves (see MapView.cs).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using FantasyMap.Model.Geometry;

namespace FantasyMap.Presentation.Rendering;

/// <summary>Draws the map into an Avalonia drawing context (see the file header).</summary>
public sealed class MapPainter
{
    /// <summary>The colour behind the map (where there is no province).</summary>
    public static readonly Color BackgroundColour = Color.FromRgb(0xE9, 0xEE, 0xF2);

    /// <summary>The colour of borders.</summary>
    public static readonly Color BorderColour = Color.FromRgb(0x3C, 0x3C, 0x44);

    /// <summary>Border width on screen, in pixels, whatever the zoom.</summary>
    public const double BorderPixels = 1.0;

    /// <summary>Width of the outline round the province under the cursor, in pixels.</summary>
    public const double HighlightPixels = 3.0;

    // One brush per colour, made once: the same few colours are used
    // thousands of times per picture.
    private readonly Dictionary<Color, IBrush> brushes = new Dictionary<Color, IBrush>();

    /// <summary>The colouring used for fills (the current map mode).</summary>
    public IProvinceColouring Colouring { get; set; } = new DistinctColouring();

    /// <summary>How many provinces the last picture drew (for tests and speed reports).</summary>
    public int LastDrawnCount { get; private set; }

    /// <summary>Draws the map, then the highlight (both parts below, one after the other).</summary>
    /// <param name="context">Where to draw (given by Avalonia, or an image in tests).</param>
    /// <param name="shapes">The prepared provinces, or null for an empty view.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    /// <param name="highlightedId">The province to outline more thickly, or null.</param>
    public void Paint(DrawingContext context, ProvinceShapes? shapes, Viewport viewport, Size size, string? highlightedId)
    {
        PaintMap(context, shapes, viewport, size);
        PaintHighlight(context, shapes, viewport, size, highlightedId);
    }

    /// <summary>Draws the background and every visible province (fill and border).</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="shapes">The prepared provinces, or null for an empty view.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    public void PaintMap(DrawingContext context, ProvinceShapes? shapes, Viewport viewport, Size size)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        context.FillRectangle(BrushOf(BackgroundColour), new Rect(size));
        LastDrawnCount = 0;
        if (shapes == null)
        {
            return;
        }

        BoundingBox visible = viewport.VisibleMapBox(size.Width, size.Height);
        int level = DetailLevels.LevelFor(viewport.Scale);

        // Pens are given in map units because the transform below scales
        // them too; dividing by the scale keeps them 1 pixel wide on screen.
        Pen borderPen = new Pen(BrushOf(BorderColour), BorderPixels / viewport.Scale);
        using (context.PushClip(new Rect(size)))
        using (context.PushTransform(MapToScreen(viewport)))
        {
            foreach (string provinceId in shapes.Index.FindTouching(visible))
            {
                IBrush fill = BrushOf(Colouring.ColourOf(shapes.ProvinceOf(provinceId)));
                context.DrawGeometry(fill, borderPen, shapes.GeometryAt(provinceId, level));
                LastDrawnCount++;
            }
        }
    }

    /// <summary>Draws only the thick outline round one province (nothing if the ID is null or unknown).</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="shapes">The prepared provinces, or null.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    /// <param name="highlightedId">The province to outline, or null.</param>
    public void PaintHighlight(DrawingContext context, ProvinceShapes? shapes, Viewport viewport, Size size, string? highlightedId)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (shapes == null || highlightedId == null || !shapes.Has(highlightedId))
        {
            return;
        }

        int level = DetailLevels.LevelFor(viewport.Scale);
        Pen highlightPen = new Pen(BrushOf(BorderColour), HighlightPixels / viewport.Scale);
        using (context.PushClip(new Rect(size)))
        using (context.PushTransform(MapToScreen(viewport)))
        {
            context.DrawGeometry(null, highlightPen, shapes.GeometryAt(highlightedId, level));
        }
    }

    // The viewport as a matrix: scale both ways, then move by the offset.
    private static Matrix MapToScreen(Viewport viewport)
    {
        return new Matrix(viewport.Scale, 0, 0, viewport.Scale, viewport.OffsetX, viewport.OffsetY);
    }

    private IBrush BrushOf(Color colour)
    {
        if (!brushes.TryGetValue(colour, out IBrush? brush))
        {
            brush = new ImmutableSolidColorBrush(colour);
            brushes.Add(colour, brush);
        }

        return brush;
    }
}
