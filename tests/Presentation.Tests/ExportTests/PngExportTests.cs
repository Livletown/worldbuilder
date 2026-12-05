// PngExportTests.cs
//
// WHAT: checks the PNG export (step 11): the bytes are a real PNG of the
// asked width; provinces have their colour AT THE DATE asked; the legend
// box appears in the lower-left corner only when wanted; a picture larger
// than the screen keeps the screen's proportions (ExportLayout.Zoom).
// Also writes artifacts/visual-tests/export.png to look at.
// WHY: "For png, one picture" (the project owner, 5 December 2026); the
// picture must match what the window shows.

using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

/// <summary>Tests of PngMapPainter and ExportLayout.</summary>
public sealed class PngExportTests
{
    [AvaloniaFact]
    public void The_bytes_are_a_png_file()
    {
        ExportTestMap test = new ExportTestMap();
        byte[] bytes = PngMapPainter.Export(test.Scene(), ExportTestMap.Settings(ExportFormat.Png), null);

        // Every PNG file starts with these 8 bytes (the PNG standard, section 5.2).
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, bytes[0..8]);
    }

    [AvaloniaFact]
    public void Provinces_have_their_colour_at_the_date_asked()
    {
        ExportTestMap test = new ExportTestMap();
        ExportScene scene = test.Scene();
        ExportSettings settings = ExportTestMap.Settings(ExportFormat.Png) with { ShowLegend = false, ShowCities = false, ShowRivers = false };
        using (RenderTargetBitmap before = PngMapPainter.Paint(scene, settings, null))
        using (RenderTargetBitmap after = PngMapPainter.Paint(scene, settings, "dt-1066"))
        {
            Assert.Equal(800, before.PixelSize.Width);
            ExportLayout layout = ExportLayout.For(scene, settings);
            Assert.Equal(layout.Height, before.PixelSize.Height);
            Position inside = PolygonMath.InnerPosition(scene.Shapes.OutlinesOf(test.FirstProvince))!.Value;
            Position pixel = layout.Viewport.ToScreen(inside);
            Assert.True(MapImages.Near(Color.FromRgb(0xC8, 0x1E, 0x1E), MapImages.PixelAt(before, (int)pixel.X, (int)pixel.Y)));
            Assert.True(MapImages.Near(Color.FromRgb(0x1E, 0x3C, 0xC8), MapImages.PixelAt(after, (int)pixel.X, (int)pixel.Y)));
        }
    }

    [AvaloniaFact]
    public void The_legend_sits_in_the_lower_left_corner_only_when_wanted()
    {
        ExportTestMap test = new ExportTestMap();
        ExportScene scene = test.Scene();
        ExportSettings settings = ExportTestMap.Settings(ExportFormat.Png, 1200);
        ExportLayout layout = ExportLayout.For(scene, settings);
        LegendLayout legend = LegendLayout.For(scene.LegendAt(null), scene.DateLabel(null), layout.ScreenPixelsHigh);

        // A spot inside the legend box, right of its text: nearly white with the legend.
        int x = (int)((legend.BoxX + legend.BoxWidth - 3) * layout.Zoom);
        int y = (int)((legend.BoxY + 3) * layout.Zoom);
        using (RenderTargetBitmap with = PngMapPainter.Paint(scene, settings, null))
        using (RenderTargetBitmap without = PngMapPainter.Paint(scene, settings with { ShowLegend = false }, null))
        {
            MapImages.Save(with, "export.png");
            Color seen = MapImages.PixelAt(with, x, y);
            Assert.True(seen.R > 235 && seen.G > 235 && seen.B > 235, "saw " + seen);
            Assert.False(MapImages.Near(seen, MapImages.PixelAt(without, x, y)));
        }
    }

    [AvaloniaFact]
    public void A_wide_picture_is_a_zoomed_screen()
    {
        ExportTestMap test = new ExportTestMap();
        ExportLayout small = ExportLayout.For(test.Scene(), ExportTestMap.Settings(ExportFormat.Png, 1000));
        ExportLayout large = ExportLayout.For(test.Scene(), ExportTestMap.Settings(ExportFormat.Png, 3000));
        Assert.Equal(1.0, small.Zoom);
        Assert.Equal(2.0, large.Zoom);

        // The 4 x 3 demo map is 400 by 300 units: the height follows (about 3/4 of the width).
        Assert.InRange(large.Height, 2100, 2350);
        Assert.Equal(3000, large.Width);
    }

    [AvaloniaFact]
    public void A_very_tall_area_keeps_its_proportions_by_narrowing_the_picture()
    {
        ExportTestMap test = new ExportTestMap();
        ExportSettings settings = ExportTestMap.Settings(ExportFormat.Png, 4000) with { Area = new BoundingBox(0, 0, 100, 2000) };
        ExportLayout layout = ExportLayout.For(test.Scene(), settings);
        Assert.Equal(ExportSettings.LargestWidth, layout.Height);
        Assert.InRange(layout.Width, 500, 700);
    }

    [AvaloniaFact]
    public void Widths_out_of_range_are_brought_back()
    {
        ExportTestMap test = new ExportTestMap();
        Assert.Equal(ExportSettings.SmallestWidth, ExportLayout.For(test.Scene(), ExportTestMap.Settings(ExportFormat.Png, 5)).Width);
        Assert.Equal(ExportSettings.LargestWidth, ExportLayout.For(test.Scene(), ExportTestMap.Settings(ExportFormat.Png, 99999)).Width);
    }

    [AvaloniaFact]
    public void The_plain_map_mode_uses_each_province_s_own_colour()
    {
        ExportTestMap test = new ExportTestMap();
        ExportScene scene = test.Scene(plain: true);
        Assert.IsType<DistinctColouring>(scene.ColouringAt("dt-1066"));
        Assert.Equal("Provinces", scene.LegendAt(null).Title);
    }
}
