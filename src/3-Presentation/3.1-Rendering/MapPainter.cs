// MapPainter.cs
//
// WHAT: draws one picture of the map: the background, an optional
// background image to trace over (step 4), every visible province filled
// with its colour and outlined (PaintMap), and a thicker outline round the
// province under the cursor (PaintHighlight).
//
// Tracing: the image is drawn under the provinces, and FillOpacity makes
// the province colours see-through so the image shows below them.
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
//
// Lone lines (step 6b, LoneLines.cs) are drawn last on the map sheet, in
// their own colour and twice as thick, with a dot on each loose end.
//
// Since 0.19.0 the map's look (MapLook, subset 1.8) decides which borders
// are drawn (MapPainterBorders.cs) and whether the names of regions are
// written (PaintNames, NameLabels.cs).
//
// Striped provinces (format 1.11, overlapping groups) are drawn by
// MapPainterStripes.cs. A second map mode, looked at while painting
// (0.45.0), is drawn by MapPainterReference.cs. Flags that fill the
// provinces of states (0.51.0) are drawn by MapPainterFlags.cs.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Draws the map into an Avalonia drawing context (see the file header).</summary>
public sealed partial class MapPainter
{
    /// <summary>The colour behind the map (where there is no province).</summary>
    public static readonly Color BackgroundColour = Color.FromRgb(0xE9, 0xEE, 0xF2);

    /// <summary>The colour of borders.</summary>
    public static readonly Color BorderColour = Color.FromRgb(0x3C, 0x3C, 0x44);

    /// <summary>Border width on screen, in pixels, whatever the zoom.</summary>
    public const double BorderPixels = 1.0;

    /// <summary>The colour of lone lines (lines that belong to no province yet).</summary>
    public static readonly Color LoneLineColour = Color.FromRgb(0xE0, 0x7B, 0x00);

    /// <summary>Width of lone lines on screen, in pixels.</summary>
    public const double LoneLinePixels = 2.0;

    /// <summary>Radius of the dot on a loose end, in pixels.</summary>
    public const double LooseEndPixels = 4.0;

    /// <summary>Width of the outline round the province under the cursor, in pixels.</summary>
    public const double HighlightPixels = 3.0;

    // One brush per colour, made once: the same few colours are used
    // thousands of times per picture.
    private readonly Dictionary<Color, IBrush> brushes = new Dictionary<Color, IBrush>();
    private double fillOpacity = 1.0;

    /// <summary>How names and borders look (the open map's look; the default look draws every province border and no names).</summary>
    public MapLook Look { get; set; } = MapLook.Default;

    /// <summary>The names of regions, kept between pictures (see NameLabels.cs).</summary>
    public NameLabels Names { get; } = new NameLabels();

    /// <summary>The colouring used for fills (the current map mode).</summary>
    public IProvinceColouring Colouring { get; set; } = new DistinctColouring();

    /// <summary>The width of each stripe of a striped province (overlapping groups, format 1.11), in screen pixels.</summary>
    public double StripePixels { get; set; } = UsualStripePixels;

    /// <summary>The usual stripe width in screen pixels (also used by the SVG export, so pictures match the screen).</summary>
    public const double UsualStripePixels = 8;

    /// <summary>An image drawn under the provinces, to trace over, or null for none.</summary>
    public IImage? BackgroundImage { get; set; }

    /// <summary>Where the background image lies before its turn, in map units (its top-left corner and size).</summary>
    public Rect BackgroundImageArea { get; set; }

    /// <summary>The background image's turn round the centre of its area, in degrees, clockwise (0.43.0; 0 for none).</summary>
    public double BackgroundImageAngle { get; set; }

    /// <summary>
    /// True (the default): the background image is drawn. False: it is
    /// hidden for now, without being removed from the map (after 0.15.0,
    /// the project owner's request "option to hide the background").
    /// </summary>
    public bool ShowBackgroundImage { get; set; } = true;

    /// <summary>What the parts without a province are painted with on the screen, or null for <see cref="BackgroundColour"/> (pictures of the map).</summary>
    public IBrush? EmptyBrush { get; set; }

    /// <summary>The colour of provinces without a value on the screen, or null for <see cref="AttributeColouring.NoValueColour"/> (pictures of the map).</summary>
    public Color? NoValueColour { get; set; }

    /// <summary>
    /// How opaque province fills are, from 0 (invisible, only borders) to 1
    /// (solid, the default). Lower it to see a background image through the map.
    /// </summary>
    public double FillOpacity
    {
        get { return fillOpacity; }
        set
        {
            fillOpacity = value;

            // Each opacity gives new colours: forget the old brushes, or
            // dragging the slider would keep thousands of unused ones.
            brushes.Clear();
        }
    }

    /// <summary>
    /// How many real pixels one screen pixel covers (1 on screen). An
    /// exported picture (step 11, ExportLayout) is drawn on a pretend screen
    /// and enlarged; this tells the painter, so borders keep enough detail
    /// for the enlarged picture (DetailLevels: error under half a REAL pixel).
    /// </summary>
    public double PixelRatio { get; set; } = 1.0;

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
        context.FillRectangle(EmptyBrush ?? BrushOf(BackgroundColour), new Rect(size));
        LastDrawnCount = 0;
        if (BackgroundImage != null && ShowBackgroundImage)
        {
            // The turn round the image's centre, then map to screen (Avalonia
            // matrices apply the LEFT one first).
            Point middle = BackgroundImageArea.Center;
            Matrix turn = Matrix.CreateTranslation(-middle.X, -middle.Y)
                * Matrix.CreateRotation(BackgroundImageAngle * Math.PI / 180.0)
                * Matrix.CreateTranslation(middle.X, middle.Y);
            using (context.PushClip(new Rect(size)))
            using (context.PushTransform(turn * MapToScreen(viewport)))
            {
                context.DrawImage(BackgroundImage, BackgroundImageArea);
            }
        }

        if (shapes == null)
        {
            return;
        }

        BoundingBox visible = viewport.VisibleMapBox(size.Width, size.Height);
        int level = DetailLevels.LevelFor(viewport.Scale * Math.Max(1.0, PixelRatio));

        // Pens are given in map units because the transform below scales
        // them too; dividing by the scale keeps them 1 pixel wide on screen.
        // The look may ask for faint or hidden province borders (MapPainterBorders.cs).
        BorderDisplay display = Colouring is IRegionNaming ? Look.Borders : BorderDisplay.AllProvinces;
        Pen? borderPen = ProvincePen(display, viewport);
        using (context.PushClip(new Rect(size)))
        using (context.PushTransform(MapToScreen(viewport)))
        {
            PaintFlags(context, shapes, visible, level);  // MapPainterFlags.cs
            foreach (string provinceId in shapes.Index.FindTouching(visible))
            {
                PaintProvince(context, shapes, provinceId, borderPen, visible, level, viewport);
                LastDrawnCount++;
            }

            if (display != BorderDisplay.AllProvinces)
            {
                PaintValueBorders(context, shapes, (IRegionNaming)Colouring, visible, level, viewport);
            }

            if (Look.LargerGroupBorders && Colouring is IRegionNaming naming)
            {
                PaintLargerGroupBorders(context, shapes, naming, visible, level, viewport);
            }

            PaintReferenceBorders(context, shapes, visible, level, viewport);  // a second map mode (MapPainterReference.cs)
        }
    }

    // A colour of the map mode as the screen shows it: only "no value" follows the theme.
    private Color Shown(Color colour)
    {
        return colour == AttributeColouring.NoValueColour ? NoValueColour ?? colour : colour;
    }

    // Draws one province: its fill (colour, stripes, second map mode's
    // colour) and its border. A flag, if any, is already there (PaintFlags).
    private void PaintProvince(DrawingContext context, ProvinceShapes shapes, string provinceId, Pen? borderPen,
        BoundingBox visible, int level, Viewport viewport)
    {
        Province province = shapes.ProvinceOf(provinceId);
        Geometry outline = shapes.GeometryAt(provinceId, level);
        if (HasFlagFill(provinceId))
        {
            if (borderPen != null)
            {
                context.DrawGeometry(null, borderPen, outline);
            }

            return;
        }

        Color colour = WithOpacity(Shown(Colouring.ColourOf(province)));
        IBrush fill = BrushOf(colour);
        Pen? pen = borderPen ?? SeamPen(colour, viewport);
        IReadOnlyList<Color>? stripes = (Colouring as IStripedColouring)?.StripesOf(province);
        if (ReferenceBlends)
        {
            PaintBlendedProvince(context, province, outline, colour, borderPen, stripes, visible, viewport);  // MapPainterReference.cs
        }
        else if (stripes == null)
        {
            context.DrawGeometry(fill, pen, outline);
        }
        else
        {
            context.DrawGeometry(fill, null, outline);
            PaintStripes(context, outline, visible, stripes, StripePixels / viewport.Scale);
            context.DrawGeometry(null, pen, outline);
        }
    }

    /// <summary>Writes the names of regions on top of the map, when the look shows them in the shown map mode.</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="shapes">The prepared provinces, or null.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    public void PaintNames(DrawingContext context, ProvinceShapes? shapes, Viewport viewport, Size size)
    {
        PaintNamesAndSubstates(context, shapes, viewport, size);  // MapPainterSubstates.cs
    }

    /// <summary>Draws the lone lines and their loose ends on top of the map (see the file header).</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="lone">The lone lines, or null for none.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    public void PaintLoneLines(DrawingContext context, LoneLines? lone, Viewport viewport, Size size)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (lone == null || lone.Lines.Count == 0)
        {
            return;
        }

        // Drawn in screen pixels (each position converted), so the width and
        // the dots keep their size at every zoom. Lone lines are few, so
        // converting them one by one costs nothing noticeable.
        IBrush brush = BrushOf(LoneLineColour);
        Pen pen = new Pen(brush, LoneLinePixels);
        using (context.PushClip(new Rect(size)))
        {
            foreach (IReadOnlyList<Position> line in lone.Lines)
            {
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    Position a = viewport.ToScreen(line[i]);
                    Position b = viewport.ToScreen(line[i + 1]);
                    context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
                }
            }

            foreach (Position end in lone.LooseEnds)
            {
                Position at = viewport.ToScreen(end);
                context.DrawEllipse(brush, null, new Point(at.X, at.Y), LooseEndPixels, LooseEndPixels);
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

    // The colour with FillOpacity applied (alpha 0 = invisible, 255 = solid).
    private Color WithOpacity(Color colour)
    {
        double opacity = Math.Clamp(FillOpacity, 0.0, 1.0);
        byte alpha = (byte)Math.Round(colour.A * opacity);
        return Color.FromArgb(alpha, colour.R, colour.G, colour.B);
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
