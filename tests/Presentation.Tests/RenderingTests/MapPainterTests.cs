// MapPainterTests.cs
//
// WHAT: draws maps into images with Skia and checks the pixels: each
// province shows its own colour, borders are drawn, hidden provinces are
// skipped, and an edited map shows the edit. Also writes
// artifacts/visual-tests/renderer.png to look at.
// WHY: these are the renderer's visible promises.

using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

/// <summary>Tests of MapPainter and DistinctColouring.</summary>
public sealed class MapPainterTests
{
    [AvaloniaFact]
    public void Each_province_is_filled_with_its_colour()
    {
        ProvinceMap map = DemoMap.Build(6, 4);
        ProvinceShapes shapes = new ProvinceShapes(map);
        MapPainter painter = new MapPainter();
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 600, 400, 10);
        RenderTargetBitmap image = MapImages.Paint(painter, shapes, viewport, 600, 400);
        MapImages.Save(image, "renderer.png");
        Assert.Equal(24, painter.LastDrawnCount);

        foreach (Province province in map.Provinces)
        {
            // A position well inside the province (from the model), on screen.
            Position inside = PolygonMath.InnerPosition(shapes.OutlinesOf(province.Id))!.Value;
            Position pixel = viewport.ToScreen(inside);
            Color seen = MapImages.PixelAt(image, (int)pixel.X, (int)pixel.Y);
            Assert.True(MapImages.Near(painter.Colouring.ColourOf(province), seen), $"{province.Id}: saw {seen}");
        }

        // A corner of the image is outside the map: background colour.
        Assert.True(MapImages.Near(MapPainter.BackgroundColour, MapImages.PixelAt(image, 1, 1)));
    }

    [AvaloniaFact]
    public void Borders_are_drawn_between_provinces()
    {
        ProvinceMap map = DemoMap.Build(2, 1);
        ProvinceShapes shapes = new ProvinceShapes(map);
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 400, 200, 10);
        RenderTargetBitmap image = MapImages.Paint(new MapPainter(), shapes, viewport, 400, 200);

        // Walk across the middle row: somewhere near x = 100 (the shared
        // border) a dark pixel must appear.
        Position left = viewport.ToScreen(new Position(80, 50));
        Position right = viewport.ToScreen(new Position(120, 50));
        bool foundDark = false;
        for (int x = (int)left.X; x <= (int)right.X; x++)
        {
            Color c = MapImages.PixelAt(image, x, (int)left.Y);
            foundDark |= c.R < 140 && c.G < 140 && c.B < 140;
        }

        Assert.True(foundDark);
    }

    [AvaloniaFact]
    public void Zoomed_in_only_visible_provinces_are_drawn()
    {
        ProvinceMap map = DemoMap.Build(20, 20);
        ProvinceShapes shapes = new ProvinceShapes(map);
        MapPainter painter = new MapPainter();
        Viewport viewport = new Viewport();
        viewport.FitTo(new BoundingBox(500, 500, 700, 700), 300, 300, 0);
        MapImages.Paint(painter, shapes, viewport, 300, 300);
        Assert.InRange(painter.LastDrawnCount, 4, 30);
    }

    [AvaloniaFact]
    public void An_edit_shows_up_after_the_update()
    {
        ProvinceMap map = DemoMap.Build(2, 1);
        ProvinceShapes shapes = new ProvinceShapes(map);
        MapPainter painter = new MapPainter();
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 400, 200, 10);
        string before = map.FindProvinceAt(new Position(50, 50))!;

        // Draw an island in the left province.
        ProvinceChanges changes = map.AddLine(new[]
        {
            new Position(35, 35), new Position(65, 35), new Position(65, 65), new Position(35, 65), new Position(35, 35),
        }, 0.5);
        shapes.Update(changes);
        string island = map.FindProvinceAt(new Position(50, 50))!;
        Assert.NotEqual(before, island);

        RenderTargetBitmap image = MapImages.Paint(painter, shapes, viewport, 400, 200);
        Position centre = viewport.ToScreen(new Position(50, 50));
        Color seen = MapImages.PixelAt(image, (int)centre.X, (int)centre.Y);
        Assert.True(MapImages.Near(painter.Colouring.ColourOf(map.GetProvince(island)), seen));
    }

    [AvaloniaFact]
    public void Colours_come_from_the_id_and_differ_between_provinces()
    {
        DistinctColouring colouring = new DistinctColouring();
        Province a = new Province("pv-a", "A", new[] { new ProvinceRing(new[] { new BorderStep("bd-1", false) }) });
        Province sameId = new Province("pv-a", "Other name", new[] { new ProvinceRing(new[] { new BorderStep("bd-2", false) }) });
        Assert.Equal(colouring.ColourOf(a), colouring.ColourOf(sameId));

        HashSet<Color> colours = new HashSet<Color>();
        foreach (Province province in DemoMap.Build(10, 10).Provinces)
        {
            colours.Add(colouring.ColourOf(province));
        }

        Assert.True(colours.Count > 90, $"only {colours.Count} different colours");

        // The FNV-1a reference value for "a" (from the algorithm's authors' test list).
        Assert.Equal(0xe40c292cu, DistinctColouring.Fnv1a("a"));
    }
}
