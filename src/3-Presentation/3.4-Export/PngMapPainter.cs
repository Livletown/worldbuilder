// PngMapPainter.cs (subset 3.4 Export)
//
// WHAT: makes a PNG picture of the map at one date, in one map mode:
//   1. works out the picture's size (ExportLayout);
//   2. draws, on a pretend screen enlarged Zoom times, exactly what the
//      window draws: provinces and borders (MapPainter), then rivers and
//      cities (FeaturePainter), then (0.19.0) the names of regions, then
//      the legend in the lower-left corner;
//   3. turns the pixels into the bytes of a .png file.
//
// WHY THE SCREEN'S OWN PAINTERS: an exported picture must match what the
// user sees in the app. Reusing MapPainter and FeaturePainter (subset 3.1)
// guarantees it, and any later change to how the map looks reaches the
// export for free.
//
// Memory: the picture is held whole in memory while it is drawn, 4 bytes
// per pixel (a 4,000 by 3,000 picture takes 48 MB). The widest picture is
// limited by ExportSettings.LargestWidth.

using System;
using System.IO;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Makes PNG pictures of the map (see the file header).</summary>
public static class PngMapPainter
{
    /// <summary>Makes the bytes of a .png file of the map at one date.</summary>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="settings">The width, the area and the extras (the SVG-only settings are ignored).</param>
    /// <param name="dateId">The date shown, or null for the starting values.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Export(ExportScene scene, ExportSettings settings, string? dateId)
    {
        using (RenderTargetBitmap picture = Paint(scene, settings, dateId))
        using (MemoryStream bytes = new MemoryStream())
        {
            picture.Save(bytes, new PngBitmapEncoderOptions());
            return bytes.ToArray();
        }
    }

    /// <summary>Draws the picture (the caller must dispose it: it holds the pixels).</summary>
    /// <param name="scene">What the picture is made from.</param>
    /// <param name="settings">The width, the area and the extras.</param>
    /// <param name="dateId">The date shown, or null for the starting values.</param>
    /// <returns>The picture.</returns>
    public static RenderTargetBitmap Paint(ExportScene scene, ExportSettings settings, string? dateId)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(settings);
        scene = CartographerPicture.Prepare(scene, settings, dateId);
        CartographySheet? sheet = scene.CartographyAt(settings, dateId);
        ExportLayout layout = ExportLayout.For(scene, settings, sheet);
        IProvinceColouring colouring = scene.ColouringAt(dateId);
        RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(layout.Width, layout.Height));
        Size screen = new Size(layout.ScreenPixelsWide, layout.ScreenPixelsHigh);
        using (DrawingContext context = picture.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateScale(layout.Zoom, layout.Zoom)))
        {
            MapPainter painter = new MapPainter { Colouring = colouring, PixelRatio = layout.Zoom, Look = scene.Look, Substates = scene.SubstatesAt(dateId), NoValueColour = scene.NoValueColour, Conquests = scene.Conquests };
            if (sheet == null)
            {
                PaintMapAndFeatures(context, painter, scene, settings, layout);
                painter.PaintFronts(context, layout.Viewport, screen);
                painter.PaintNames(context, scene.Shapes, layout.Viewport, screen);
            }
            else
            {
                PaintOnPaper(context, painter, scene, settings, layout, sheet);
            }

            if (settings.ShowLegend)
            {
                LegendPainter.Paint(context, scene.LegendIn(layout, sheet?.Look, sheet?.Inner, dateId));
            }
        }

        return picture;
    }

    // The map with the Cartography layer, in the same order as on screen: paper, the pale map, drawings, names.
    private static void PaintOnPaper(DrawingContext context, MapPainter painter, ExportScene scene, ExportSettings settings, ExportLayout layout, CartographySheet sheet)
    {
        Size screen = new Size(layout.ScreenPixelsWide, layout.ScreenPixelsHigh);
        CartographyPainter cartography = new CartographyPainter(sheet) { OwnPictures = scene.OwnPictures };
        cartography.PaintUnder(context, layout.Viewport, screen);
        if (settings.CartographerStyle)
        {
            AgedEdges.Paint(context, screen);
        }

        painter.OnPaper = true;
        using (ClipToFrame(context, sheet, layout))
        {
            using (context.PushOpacity(sheet.Look.MapStrength / 100))
            {
                PaintMapAndFeatures(context, painter, scene, settings, layout);
            }

            cartography.PaintOver(context, layout.Viewport, screen, painter.Colouring as ICityColouring, settings.ShowCityNames);

            // Without the map's colours, its names go too, as on screen.
            if (sheet.Look.MapStrength > 0)
            {
                painter.PaintFronts(context, layout.Viewport, screen);
                painter.PaintNames(context, scene.Shapes, layout.Viewport, screen);
            }
        }

        if (scene.Title != null)
        {
            cartography.PaintTitle(context, layout.Viewport, screen, scene.Title.Frame, scene.Title.Words);
        }
    }

    // On a sheet planned in advance the map may be larger than the frame: what sticks out is cut.
    private static DrawingContext.PushedState? ClipToFrame(DrawingContext context, CartographySheet sheet, ExportLayout layout)
    {
        if (sheet.Plan == null || sheet.Look.Frame == FrameChoice.None)
        {
            return null;
        }

        Position corner = layout.Viewport.ToScreen(new Position(sheet.Plan.Inner.MinX, sheet.Plan.Inner.MinY));
        Position opposite = layout.Viewport.ToScreen(new Position(sheet.Plan.Inner.MaxX, sheet.Plan.Inner.MaxY));
        return context.PushClip(new Rect(corner.X, corner.Y, opposite.X - corner.X, opposite.Y - corner.Y));
    }

    // Provinces, then rivers and cities, unless the Cartography layer draws those in ink.
    private static void PaintMapAndFeatures(DrawingContext context, MapPainter painter, ExportScene scene, ExportSettings settings, ExportLayout layout)
    {
        Size screen = new Size(layout.ScreenPixelsWide, layout.ScreenPixelsHigh);
        painter.PaintMap(context, scene.Shapes, layout.Viewport, screen);
        if (!painter.OnPaper || !scene.Cartography.Look.InkFeatures)
        {
            FeaturePainter.Paint(context, ShownFeatures(scene.Features, settings), layout.Viewport, screen,
                painter.Colouring as ICityColouring, settings.ShowCityNames);
        }
    }

    /// <summary>The rivers and cities the settings ask for (the others are left out).</summary>
    /// <param name="features">All rivers and cities.</param>
    /// <param name="settings">Which are drawn.</param>
    /// <returns>A set with only the drawn ones.</returns>
    public static MapFeatures ShownFeatures(MapFeatures features, ExportSettings settings)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(settings);
        return new MapFeatures(
            settings.ShowRivers ? features.Rivers : new River[0],
            settings.ShowCities ? features.Cities : new City[0]);
    }
}
