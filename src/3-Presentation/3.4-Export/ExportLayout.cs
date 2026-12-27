// ExportLayout.cs (subset 3.4 Export)
//
// WHAT: the size of an exported picture and where the map lies on it:
//   - the part of the map shown (the whole map, or the box asked for);
//   - the picture's width (as asked) and height (to fit that part);
//   - Zoom: how many picture pixels stand for one SCREEN pixel;
//   - a Viewport (subset 3.1) on a pretend screen Zoom times smaller.
//
// WHY A PRETEND SCREEN: on screen, borders are 1 pixel wide, rivers 2.5,
// city names 12 pixels high and the legend about 250 pixels wide. On a
// picture 4,000 pixels wide those would look tiny. So the picture is drawn
// as if it were a screen of ScreenWidth pixels (about 1,500, a usual
// window) and then enlarged Zoom times: everything keeps the proportions
// the user sees in the app, and the screen's own drawing code is reused
// unchanged. Example: a 4,000-pixel picture has Zoom 2.67, so borders are
// 2.67 pixels wide and names 32 pixels high.

using System;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>The size of an exported picture and where the map lies on it (see the file header).</summary>
public sealed class ExportLayout
{
    /// <summary>The width of the pretend screen a picture is drawn on, in pixels (see the file header).</summary>
    public const double ScreenWidth = 1500;

    /// <summary>
    /// The lowest picture allowed, in pixels: a very wide, flat map still
    /// gets a strip high enough to be seen (and to hold a short legend).
    /// </summary>
    public const int SmallestHeight = 50;

    /// <summary>Empty space kept round the map, in screen pixels.</summary>
    public const double MarginPixels = 12;

    private ExportLayout(int width, int height, double zoom, BoundingBox mapArea, Viewport viewport)
    {
        Width = width;
        Height = height;
        Zoom = zoom;
        MapArea = mapArea;
        Viewport = viewport;
    }

    /// <summary>The picture's width in pixels.</summary>
    public int Width { get; }

    /// <summary>The picture's height in pixels.</summary>
    public int Height { get; }

    /// <summary>How many picture pixels stand for one screen pixel (at least 1).</summary>
    public double Zoom { get; }

    /// <summary>The part of the map shown, in map units.</summary>
    public BoundingBox MapArea { get; }

    /// <summary>
    /// Everything the picture really shows, in map units: the area asked
    /// for plus the margin round it (and any band left beside a capped map).
    /// Provinces and cities touching it are drawn, in SVG as in PNG.
    /// </summary>
    public BoundingBox VisibleArea
    {
        get { return Viewport.VisibleMapBox(ScreenPixelsWide, ScreenPixelsHigh); }
    }

    /// <summary>Pan and zoom on the pretend screen (Width / Zoom by Height / Zoom pixels).</summary>
    public Viewport Viewport { get; }

    /// <summary>The pretend screen's width (picture width divided by Zoom).</summary>
    public double ScreenPixelsWide
    {
        get { return Width / Zoom; }
    }

    /// <summary>The pretend screen's height (picture height divided by Zoom).</summary>
    public double ScreenPixelsHigh
    {
        get { return Height / Zoom; }
    }

    /// <summary>Works out the layout of a picture.</summary>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="settings">The width, the area, and which extras are drawn.</param>
    /// <param name="sheet">The Cartography layer in the picture (its frame needs room), or null.</param>
    /// <returns>The layout. A map with nothing on it gives a square of the asked width.</returns>
    public static ExportLayout For(ExportScene scene, ExportSettings settings, CartographySheet? sheet = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(settings);
        BoundingBox area = sheet?.Plan != null
            ? sheet.Outer!.Value
            : settings.Area ?? sheet?.Outer ?? WholeMap(scene, settings);
        return Around(area, settings.Width);
    }

    /// <summary>The layout of a picture of one part of the map.</summary>
    /// <param name="area">The part shown, in map units.</param>
    /// <param name="askedWidth">The picture's width in pixels, before it is brought within the limits.</param>
    /// <returns>The layout.</returns>
    internal static ExportLayout Around(BoundingBox area, int askedWidth)
    {
        int width = Math.Clamp(askedWidth, ExportSettings.SmallestWidth, ExportSettings.LargestWidth);
        double zoom = Math.Max(1.0, width / ScreenWidth);
        double areaWidth = Math.Max(area.MaxX - area.MinX, 1e-6);
        double areaHeight = Math.Max(area.MaxY - area.MinY, 1e-6);

        // The height that keeps the map's proportions at this width.
        double margin = MarginPixels * zoom;
        double mapPixelsPerUnit = (width - (2 * margin)) / areaWidth;
        int height = (int)Math.Ceiling((areaHeight * mapPixelsPerUnit) + (2 * margin));
        if (height > ExportSettings.LargestWidth)
        {
            // A very tall map: the height is capped, and the width shrinks to
            // keep the proportions (rather than a huge picture of empty bands).
            height = ExportSettings.LargestWidth;
            double fittedWidth = (areaWidth * (height - (2 * margin)) / areaHeight) + (2 * margin);
            width = Math.Max(ExportSettings.SmallestWidth, (int)Math.Ceiling(fittedWidth));
            zoom = Math.Max(1.0, width / ScreenWidth);
        }

        height = Math.Max(height, SmallestHeight);

        Viewport viewport = new Viewport();
        viewport.FitTo(area, width / zoom, height / zoom, MarginPixels);
        return new ExportLayout(width, height, zoom, area, viewport);
    }

    /// <summary>The box round every province, and the rivers and cities that will be drawn.</summary>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="settings">Which extras are drawn (a river that is not drawn does not widen the picture).</param>
    /// <returns>The box; 0 to 1,000 both ways when the map is empty.</returns>
    public static BoundingBox WholeMap(ExportScene scene, ExportSettings settings)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(settings);
        BoundingBox? box = scene.Shapes.MapBox();
        if (settings.ShowRivers)
        {
            foreach (River river in scene.Features.Rivers)
            {
                if (river.Line.Count > 0)
                {
                    box = Join(box, BoundingBox.Around(river.Line));
                }
            }
        }

        if (settings.ShowCities)
        {
            foreach (City city in scene.Features.Cities)
            {
                box = Join(box, new BoundingBox(city.Position.X, city.Position.Y, city.Position.X, city.Position.Y));
            }
        }

        return box ?? new BoundingBox(0, 0, 1000, 1000);
    }

    // The smallest box holding both (the first may be null: nothing yet).
    internal static BoundingBox Join(BoundingBox? first, BoundingBox second)
    {
        if (first == null)
        {
            return second;
        }

        BoundingBox a = first.Value;
        return new BoundingBox(
            Math.Min(a.MinX, second.MinX), Math.Min(a.MinY, second.MinY),
            Math.Max(a.MaxX, second.MaxX), Math.Max(a.MaxY, second.MaxY));
    }
}
