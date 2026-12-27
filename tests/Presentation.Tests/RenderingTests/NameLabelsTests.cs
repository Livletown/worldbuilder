// NameLabelsTests.cs
//
// WHAT: tests of the names of regions on the map and of the borders
// between values (0.19.0): names appear only when the look asks for them
// and not in hidden map modes, are made again after a change of values,
// small ones are skipped when zoomed out, borders inside one value vanish
// with "values only", and the picture matches the export.
// Also writes artifacts/visual-tests/names-on-the-map.png (and a version
// with faint province borders, and the same map as an SVG) to look at.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class NameLabelsTests
{
    private static readonly (string Id, string Name, MapColour Colour, Position Seed)[] Religions =
    {
        ("ch-catholic", "Catholic", new MapColour(0xC9, 0xC6, 0xBA), new Position(-700, 200)),
        ("ch-orthodox", "Orthodox", new MapColour(0xC8, 0x5C, 0xC0), new Position(500, 500)),
        ("ch-insular", "Insular", new MapColour(0xB9, 0xC2, 0x5A), new Position(-200, -800)),
        ("ch-tengri", "Tengri", new MapColour(0x6E, 0x96, 0xD8), new Position(800, -500)),
        ("ch-ashari", "Ash'ari", new MapColour(0x7C, 0xC8, 0x6A), new Position(-100, 1000)),
    };

    // An island cut into provinces, each given the religion of the nearest seed.
    internal static MapEditor ReligionIsland()
    {
        MapEditor editor = new MapEditor();
        IslandSettings settings = new IslandSettings { Radius = 1400, Provinces = 160, Seed = 4, Elongation = 0.3 };
        IslandPlan plan = IslandPlanner.Plan(editor.Map, new Position(0, 0), settings, 2);
        Assert.True(editor.Execute(new AddIslandsCommand(plan)).WasDone);

        List<CategoryChoice> choices = new List<CategoryChoice>();
        foreach ((string id, string name, MapColour colour, Position _) in Religions)
        {
            choices.Add(new CategoryChoice(id, name, colour));
        }

        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-religion", "Religion", choices))).WasDone);
        Dictionary<string, List<string>> byReligion = new Dictionary<string, List<string>>();
        foreach (Province province in editor.Map.Provinces)
        {
            Position centre = CentreOf(editor.Map, province);
            string best = Religions[0].Id;
            double bestDistance = double.MaxValue;
            foreach ((string id, string _, MapColour _, Position seed) in Religions)
            {
                double distance = Math.Pow(centre.X - seed.X, 2) + Math.Pow(centre.Y - seed.Y, 2);
                if (distance < bestDistance)
                {
                    best = id;
                    bestDistance = distance;
                }
            }

            if (!byReligion.TryGetValue(best, out List<string>? ids))
            {
                ids = new List<string>();
                byReligion.Add(best, ids);
            }

            ids.Add(province.Id);
        }

        foreach (KeyValuePair<string, List<string>> group in byReligion)
        {
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-religion", group.Value, AttributeValue.FromChoice(group.Key))).WasDone);
        }

        return editor;
    }

    internal static Position CentreOf(ProvinceMap map, Province province)
    {
        List<Position> outline = map.FullLine(map.GetBorder(province.Rings[0].Steps[0].BorderId));
        foreach (BorderStep step in province.Rings[0].Steps)
        {
            outline.AddRange(map.FullLine(map.GetBorder(step.BorderId)));
        }

        BoundingBox box = BoundingBox.Around(outline);
        return new Position((box.MinX + box.MaxX) / 2, (box.MinY + box.MaxY) / 2);
    }

    private static (MapPainter Painter, ProvinceShapes Shapes, Viewport Viewport) Setup(MapEditor editor, MapLook look)
    {
        MapPainter painter = new MapPainter
        {
            Colouring = new AttributeColouring(() => editor.Attributes, "at-religion"),
            Look = look,
        };
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, 1200, 900, 20);
        return (painter, shapes, viewport);
    }

    private static RenderTargetBitmap Picture(MapPainter painter, ProvinceShapes shapes, Viewport viewport)
    {
        RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(1200, 900));
        using (DrawingContext context = picture.CreateDrawingContext())
        {
            painter.PaintMap(context, shapes, viewport, new Size(1200, 900));
            painter.PaintNames(context, shapes, viewport, new Size(1200, 900));
        }

        return picture;
    }

    [AvaloniaFact]
    public void Each_region_gets_its_name_written_and_the_picture_is_saved()
    {
        MapEditor editor = ReligionIsland();
        MapLook look = MapLook.Default with { ShowNames = true, Borders = BorderDisplay.ValuesOnly };
        (MapPainter painter, ProvinceShapes shapes, Viewport viewport) = Setup(editor, look);

        using (RenderTargetBitmap picture = Picture(painter, shapes, viewport))
        {
            MapImages.Save(picture, "names-on-the-map.png");
        }

        Assert.InRange(painter.Names.Count, 5, 40);
        Assert.True(painter.Names.LastDrawnCount >= 5, "the five large regions are named");

        // The same in an SVG, to compare (names as text along paths).
        ExportScene scene = new ExportScene(editor.Map, shapes, editor.Features, editor.Timed, "at-religion", null) { Look = look };
        string svg = SvgMapWriter.Write(scene, ExportSettings.Default with { Format = ExportFormat.Svg, Width = 1200, ShowLegend = false }, null);
        Assert.Contains("CATHOLIC</textPath>", svg);
        string folder = System.IO.Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests");
        System.IO.Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "names-on-the-map.svg"), svg);

        painter.Look = look with { Borders = BorderDisplay.FaintProvinces, Shape = LabelShape.Straight, Bold = false, Italic = true };
        using (RenderTargetBitmap picture = Picture(painter, shapes, viewport))
        {
            MapImages.Save(picture, "names-on-the-map-faint.png");
        }
    }

    [AvaloniaFact]
    public void No_names_when_switched_off_or_in_a_hidden_map_mode()
    {
        MapEditor editor = ReligionIsland();
        (MapPainter painter, ProvinceShapes shapes, Viewport viewport) = Setup(editor, MapLook.Default);

        using (Picture(painter, shapes, viewport))
        {
            Assert.Equal(0, painter.Names.LastDrawnCount);
        }

        painter.Look = MapLook.Default with { ShowNames = true, HiddenModes = new List<string> { "at-religion" } };
        using (Picture(painter, shapes, viewport))
        {
            Assert.Equal(0, painter.Names.LastDrawnCount);
        }
    }

    [AvaloniaFact]
    public void Names_follow_a_change_of_values()
    {
        MapEditor editor = ReligionIsland();
        (MapPainter painter, ProvinceShapes shapes, Viewport viewport) = Setup(editor, MapLook.Default with { ShowNames = true });
        using (Picture(painter, shapes, viewport))
        {
        }

        int before = painter.Names.Count;
        List<string> all = new List<string>();
        foreach (Province province in editor.Map.Provinces)
        {
            all.Add(province.Id);
        }

        Assert.True(editor.Execute(new SetAttributeValueCommand("at-religion", all, AttributeValue.FromChoice("ch-catholic"))).WasDone);
        using (Picture(painter, shapes, viewport))
        {
        }

        Assert.True(before > 1);
        Assert.Equal(1, painter.Names.Count);
    }

    [AvaloniaFact]
    public void Small_names_are_skipped_when_zoomed_out()
    {
        MapEditor editor = ReligionIsland();
        (MapPainter painter, ProvinceShapes shapes, Viewport viewport) = Setup(editor, MapLook.Default with { ShowNames = true, SmallestPixels = 40 });
        viewport.ZoomAt(new Position(600, 450), 0.2);
        using (Picture(painter, shapes, viewport))
        {
            Assert.Equal(0, painter.Names.LastDrawnCount);
        }
    }

    [AvaloniaFact]
    public void Values_only_hides_the_borders_inside_one_value()
    {
        MapEditor editor = ReligionIsland();
        (MapPainter painter, ProvinceShapes shapes, Viewport viewport) = Setup(editor, MapLook.Default);

        // The middle of the border with the most points between two provinces of
        // the same religion. Not simply the first one found: the borders come in
        // the order of their random IDs, and the middle of a short one may touch
        // the coast or a border between two religions, which is still drawn.
        Position? inner = null;
        int mostPoints = 0;
        foreach (Border border in editor.Map.Borders)
        {
            IReadOnlyCollection<string> sides = shapes.ProvincesUsing(border.Id);
            List<string> list = new List<string>(sides);
            if (list.Count == 2 && editor.Attributes.ValueOf("at-religion", list[0])!.ChoiceId == editor.Attributes.ValueOf("at-religion", list[1])!.ChoiceId)
            {
                List<Position> line = editor.Map.FullLine(border);
                if (line.Count > mostPoints)
                {
                    mostPoints = line.Count;
                    inner = line[line.Count / 2];
                }
            }
        }

        Assert.NotNull(inner);
        Position screen = viewport.ToScreen(inner!.Value);
        int x = (int)Math.Round(screen.X);
        int y = (int)Math.Round(screen.Y);
        Color all;
        using (RenderTargetBitmap picture = Picture(painter, shapes, viewport))
        {
            all = Darkest(picture, x, y);
        }

        painter.Look = MapLook.Default with { Borders = BorderDisplay.ValuesOnly };
        Color valuesOnly;
        using (RenderTargetBitmap picture = Picture(painter, shapes, viewport))
        {
            valuesOnly = Darkest(picture, x, y);
        }

        Assert.True(Brightness(all) < Brightness(valuesOnly) - 40, "all " + all + ", values only " + valuesOnly);
    }

    // The darkest pixel around a point (a border may fall between two pixels).
    private static Color Darkest(Bitmap picture, int x, int y)
    {
        Color darkest = MapImages.PixelAt(picture, x, y);
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Color seen = MapImages.PixelAt(picture, x + dx, y + dy);
                if (Brightness(seen) < Brightness(darkest))
                {
                    darkest = seen;
                }
            }
        }

        return darkest;
    }

    private static int Brightness(Color colour)
    {
        return colour.R + colour.G + colour.B;
    }
}
