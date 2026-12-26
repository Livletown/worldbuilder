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
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>Makes PNG pictures of the map (see the file header).</summary>
public static class PngMapPainter
{
    /// <summary>The colour of the legend's text: the same dark grey as the window's legend box.</summary>
    public static readonly Color TextColour = Color.FromRgb(0x1E, 0x22, 0x26);

    /// <summary>The paler colour of the legend's notes and counts.</summary>
    public static readonly Color FaintTextColour = Color.FromRgb(0x6A, 0x6E, 0x72);

    /// <summary>The legend box's background: nearly opaque white, as on screen.</summary>
    public static readonly Color LegendBackground = Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF);

    /// <summary>The legend box's edge.</summary>
    public static readonly Color LegendEdge = Color.FromRgb(0xC8, 0xCD, 0xD2);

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
        CartographySheet? sheet = scene.CartographyAt(settings, dateId);
        ExportLayout layout = ExportLayout.For(scene, settings, sheet);
        IProvinceColouring colouring = scene.ColouringAt(dateId);
        RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(layout.Width, layout.Height));
        Size screen = new Size(layout.ScreenPixelsWide, layout.ScreenPixelsHigh);
        using (DrawingContext context = picture.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateScale(layout.Zoom, layout.Zoom)))
        {
            MapPainter painter = new MapPainter { Colouring = colouring, PixelRatio = layout.Zoom, Look = scene.Look, Substates = scene.SubstatesAt(dateId) };
            if (sheet == null)
            {
                PaintMapAndFeatures(context, painter, scene, settings, layout);
            }
            else
            {
                // The same order as on screen: paper, the pale map, drawings, names.
                CartographyPainter cartography = new CartographyPainter(sheet);
                cartography.PaintUnder(context, layout.Viewport, screen);
                painter.OnPaper = true;
                using (context.PushOpacity(sheet.Look.MapStrength / 100))
                {
                    PaintMapAndFeatures(context, painter, scene, settings, layout);
                }

                cartography.PaintOver(context, layout.Viewport, screen, colouring as ICityColouring, settings.ShowCityNames);
            }

            // Without the map's colours, its names go too, as on screen.
            if (sheet == null || sheet.Look.MapStrength > 0)
            {
                painter.PaintNames(context, scene.Shapes, layout.Viewport, screen);
            }

            if (settings.ShowLegend)
            {
                LegendLayout legend = LegendLayout.For(scene.LegendAt(dateId), scene.DateLabel(dateId), layout.ScreenPixelsHigh);
                PaintLegend(context, legend);
            }
        }

        return picture;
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

    // Draws a laid-out legend: the box, the gradient, the squares, then the texts.
    private static void PaintLegend(DrawingContext context, LegendLayout legend)
    {
        Rect box = new Rect(legend.BoxX, legend.BoxY, legend.BoxWidth, legend.BoxHeight);
        context.DrawRectangle(new SolidColorBrush(LegendBackground), new Pen(new SolidColorBrush(LegendEdge), 1), box, 4, 4);
        if (legend.Gradient != null)
        {
            LinearGradientBrush gradient = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
            };
            gradient.GradientStops.Add(new GradientStop(ToColour(legend.Gradient.Low), 0));
            gradient.GradientStops.Add(new GradientStop(ToColour(legend.Gradient.High), 1));
            context.DrawRectangle(gradient, null, new Rect(legend.Gradient.X, legend.Gradient.Y, LegendLayout.GradientWidth, LegendLayout.GradientHeight));
        }

        Pen squareEdge = new Pen(new SolidColorBrush(MapPainter.BorderColour), 1);
        foreach (LegendSquare square in legend.Squares)
        {
            Color fill = square.Colour == null ? AttributeColouring.NoValueColour : ToColour(square.Colour.Value);
            context.DrawRectangle(new SolidColorBrush(fill), squareEdge, new Rect(square.X, square.Y, LegendLayout.SquareSide, LegendLayout.SquareSide));
        }

        IBrush ink = new SolidColorBrush(TextColour);
        IBrush faintInk = new SolidColorBrush(FaintTextColour);
        foreach (LegendText text in legend.Texts)
        {
            FormattedText drawn = LegendLayout.MakeText(text.Text, text.Size, text.Bold, text.Faint ? faintInk : ink);
            double left = text.Anchor == TextAnchor.End ? text.X - drawn.Width : text.X;
            context.DrawText(drawn, new Point(left, text.Top));
        }
    }

    private static Color ToColour(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }
}
