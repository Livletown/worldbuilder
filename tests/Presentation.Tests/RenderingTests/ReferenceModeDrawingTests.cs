// ReferenceModeDrawingTests.cs
//
// WHAT: tests of the second map mode drawn over the shown one (0.45.0,
// MapPainterReference.cs): its borders appear only between its different
// values (not inside one value), its colours are laid over the fills at the
// chosen strength, nothing changes when no second mode is chosen, and the
// names of its regions are placed. Also writes
// artifacts/visual-tests/second-map-mode.png to look at: religions painted,
// terrain shown as a second mode (borders, names, a light blend).
// WHY: these are the promises the project owner asked for ("paint some
// attributes while looking at other attributes that are already fixed").

using System.Collections.Generic;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class ReferenceModeDrawingTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);
    private static readonly MapColour Green = new MapColour(0, 160, 0);

    // Three provinces side by side (borders at x = 100 and x = 200): the
    // first two are Hills, the third is Plains.
    private static AttributeColouring Terrain(ProvinceMap map)
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeCategory("at-terrain", "Terrain",
            new[] { new CategoryChoice("ch-hills", "Hills", Red), new CategoryChoice("ch-plains", "Plains", Green) }));
        book = book.WithValue("at-terrain", map.FindProvinceAt(new Position(50, 50))!, AttributeValue.FromChoice("ch-hills"))
            .WithValue("at-terrain", map.FindProvinceAt(new Position(150, 50))!, AttributeValue.FromChoice("ch-hills"))
            .WithValue("at-terrain", map.FindProvinceAt(new Position(250, 50))!, AttributeValue.FromChoice("ch-plains"));
        return new AttributeColouring(() => book, "at-terrain");
    }

    // True when some pixel near a vertical line of the map (x in map units) has the second mode's border colour.
    private static bool PurpleNear(Bitmap image, Viewport viewport, double mapX)
    {
        Position top = viewport.ToScreen(new Position(mapX - 8, 10));
        Position bottom = viewport.ToScreen(new Position(mapX + 8, 90));
        for (int x = (int)top.X; x <= (int)bottom.X; x++)
        {
            for (int y = (int)top.Y; y <= (int)bottom.Y; y++)
            {
                Color c = MapImages.PixelAt(image, x, y);
                if (c.R > 100 && c.R < 180 && c.G < 80 && c.B > 130)
                {
                    return true;
                }
            }
        }

        return false;
    }

    [AvaloniaFact]
    public void Borders_of_the_second_mode_are_drawn_only_between_its_values()
    {
        ProvinceMap map = DemoMap.Build(3, 1);
        ProvinceShapes shapes = new ProvinceShapes(map);
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 600, 200, 10);
        MapPainter painter = new MapPainter();

        // No second mode: no purple anywhere.
        using (RenderTargetBitmap plain = MapImages.Paint(painter, shapes, viewport, 600, 200))
        {
            Assert.False(PurpleNear(plain, viewport, 200));
        }

        painter.Reference = Terrain(map);
        using (RenderTargetBitmap image = MapImages.Paint(painter, shapes, viewport, 600, 200))
        {
            Assert.True(PurpleNear(image, viewport, 200));   // Hills | Plains
            Assert.False(PurpleNear(image, viewport, 100));  // Hills | Hills

            // The fills are the shown mode's own: no blend by default.
            Position inside = viewport.ToScreen(new Position(50, 50));
            Color fill = painter.Colouring.ColourOf(map.GetProvince(map.FindProvinceAt(new Position(50, 50))!));
            Assert.True(MapImages.Near(fill, MapImages.PixelAt(image, (int)inside.X, (int)inside.Y)));
        }

        // Borders switched off: none drawn.
        painter.ReferenceBorders = false;
        using (RenderTargetBitmap hidden = MapImages.Paint(painter, shapes, viewport, 600, 200))
        {
            Assert.False(PurpleNear(hidden, viewport, 200));
        }
    }

    [AvaloniaFact]
    public void The_second_mode_colours_are_laid_over_at_the_chosen_strength()
    {
        ProvinceMap map = DemoMap.Build(3, 1);
        ProvinceShapes shapes = new ProvinceShapes(map);
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 600, 200, 10);
        MapPainter painter = new MapPainter { Reference = Terrain(map), ReferenceBorders = false, ReferenceOpacity = 0.5 };
        Province first = map.GetProvince(map.FindProvinceAt(new Position(50, 50))!);
        Color own = painter.Colouring.ColourOf(first);
        Assert.Equal(Color.FromRgb(150, 0, 50), MapPainter.Mix(Color.FromRgb(200, 0, 0), Color.FromRgb(0, 0, 200), 0.25));

        using (RenderTargetBitmap image = MapImages.Paint(painter, shapes, viewport, 600, 200))
        {
            Position inside = viewport.ToScreen(new Position(50, 50));
            Color seen = MapImages.PixelAt(image, (int)inside.X, (int)inside.Y);

            // Half the province's own colour, half red (200, 0, 0); 3 allowed for rounding.
            Assert.InRange(seen.R, (own.R + 200) / 2 - 3, (own.R + 200) / 2 + 3);
            Assert.InRange(seen.G, own.G / 2 - 3, own.G / 2 + 3);
            Assert.InRange(seen.B, own.B / 2 - 3, own.B / 2 + 3);
        }
    }

    [AvaloniaFact]
    public void The_names_of_the_second_mode_are_placed()
    {
        ProvinceMap map = DemoMap.Build(3, 1);
        ProvinceShapes shapes = new ProvinceShapes(map);
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 600, 200, 10);
        MapPainter painter = new MapPainter();
        using (RenderTargetBitmap image = new RenderTargetBitmap(new PixelSize(600, 200)))
        {
            using (DrawingContext context = image.CreateDrawingContext())
            {
                painter.PaintReferenceNames(context, shapes, viewport, new Size(600, 200));  // no second mode: nothing
                Assert.Equal(0, painter.ReferenceNames.Count);
                painter.Reference = Terrain(map);
                painter.PaintReferenceNames(context, shapes, viewport, new Size(600, 200));
            }
        }

        Assert.Equal(2, painter.ReferenceNames.Count);  // Hills and Plains
    }

    [AvaloniaFact]
    public void Picture_of_religions_with_terrain_as_the_second_mode()
    {
        MapEditor editor = NameLabelsTests.ReligionIsland();
        AttributeDefinition terrain = AttributeDefinition.MakeCategory("at-terrain", "Terrain", new[]
        {
            new CategoryChoice("ch-mountains", "Mountains", new MapColour(0x6B, 0x5B, 0x4B)),
            new CategoryChoice("ch-hills", "Hills", new MapColour(0xB8, 0x9C, 0x6A)),
            new CategoryChoice("ch-plains", "Plains", new MapColour(0x9C, 0xC8, 0x7A)),
        });
        Assert.True(editor.Execute(new CreateAttributeCommand(terrain)).WasDone);

        // Mountains in a band across the north, hills in the west, plains elsewhere.
        Dictionary<string, List<string>> byTerrain = new Dictionary<string, List<string>>
        {
            { "ch-mountains", new List<string>() }, { "ch-hills", new List<string>() }, { "ch-plains", new List<string>() },
        };
        foreach (Province province in editor.Map.Provinces)
        {
            Position centre = NameLabelsTests.CentreOf(editor.Map, province);
            string choice = centre.Y < -400 ? "ch-mountains" : centre.X < -300 ? "ch-hills" : "ch-plains";
            byTerrain[choice].Add(province.Id);
        }

        foreach (KeyValuePair<string, List<string>> group in byTerrain)
        {
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-terrain", group.Value, AttributeValue.FromChoice(group.Key))).WasDone);
        }

        MapPainter painter = new MapPainter
        {
            Colouring = new AttributeColouring(() => editor.Attributes, "at-religion"),
            Look = MapLook.Default with { ShowNames = true, Borders = BorderDisplay.FaintProvinces },
            Reference = new AttributeColouring(() => editor.Attributes, "at-terrain"),
            ReferenceOpacity = 0.25,
        };
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 1200, 900, 20);
        using (RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(1200, 900)))
        {
            using (DrawingContext context = picture.CreateDrawingContext())
            {
                painter.PaintMap(context, shapes, viewport, new Size(1200, 900));
                painter.PaintReferenceNames(context, shapes, viewport, new Size(1200, 900));
                painter.PaintNames(context, shapes, viewport, new Size(1200, 900));
            }

            MapImages.Save(picture, "second-map-mode.png");
        }

        Assert.InRange(painter.ReferenceNames.Count, 3, 20);
    }
}
