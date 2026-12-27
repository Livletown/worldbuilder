// CartographerExportTests.cs
//
// WHAT: checks pictures in the cartographer style (0.80.0): parchment, frame,
// title, decorated sea, in PNG and in SVG; the map's own drawings are kept and
// the map is not changed. Also writes pictures of the example world to look at
// (artifacts/visual-tests/cartographer-*.png and .svg).
// WHY: the project owner's request of 27 December 2026.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

/// <summary>Tests of CartographerPicture, AgedEdges and the pictures made with them.</summary>
public sealed class CartographerExportTests
{
    private static readonly ExportSettings Old = ExportTestMap.Settings(ExportFormat.Png, 1500) with { CartographerStyle = true, Title = "Armorica" };

    [AvaloniaFact]
    public void The_paper_is_parchment_and_browner_in_the_corners()
    {
        ExportScene scene = new ExportTestMap().Scene();
        using (RenderTargetBitmap picture = PngMapPainter.Paint(scene, Old with { SeaDecorations = false, ShowLegend = false }, null))
        {
            Color corner = MapImages.PixelAt(picture, 2, 2);
            Color middle = MapImages.PixelAt(picture, picture.PixelSize.Width / 2, 6);
            Assert.True(middle.R > middle.G && middle.G > middle.B, "parchment is yellowish: " + middle);
            Assert.True(corner.R < middle.R - 15, "the corner is browner: " + corner + " and " + middle);
        }

        // As on screen: the usual pale background.
        using (RenderTargetBitmap plain = PngMapPainter.Paint(scene, Old with { CartographerStyle = false }, null))
        {
            Assert.True(MapImages.Near(MapPainter.BackgroundColour, MapImages.PixelAt(plain, 2, 2)));
        }
    }

    [AvaloniaFact]
    public void The_map_is_not_changed_and_the_look_is_only_in_the_picture()
    {
        ExportScene scene = new ExportTestMap().Scene();
        ExportScene prepared = CartographerPicture.Prepare(scene, Old, null);
        Assert.Same(scene, CartographerPicture.Prepare(scene, Old with { CartographerStyle = false }, null));
        Assert.True(scene.Cartography.IsDefault);
        Assert.True(prepared.Cartography.Look.Shown);
        Assert.Equal(PaperChoice.Parchment, prepared.Cartography.Look.Paper);
        Assert.Same(scene.Map, prepared.Map);
    }

    [AvaloniaFact]
    public void The_title_stands_above_the_map_and_nothing_touches_the_legend()
    {
        ExportScene scene = new ExportTestMap().Scene();
        ExportScene prepared = CartographerPicture.Prepare(scene, Old, null);
        Assert.Equal("Armorica", prepared.Title!.Words.Text);
        Assert.True(prepared.Title.Words.Box.MaxY < 0, "the map starts at 0");
        Assert.Contains(prepared.Cartography.Drawings.OfType<DrawnSymbol>(), symbol => symbol.Kind == "compass");

        CartographySheet sheet = prepared.CartographyAt(Old, null)!;
        ExportLayout layout = ExportLayout.For(prepared, Old, sheet);
        LegendLayout legend = prepared.LegendIn(layout, sheet.Look, sheet.Inner, null);
        Position corner = layout.Viewport.ToMap(new Position(legend.BoxX, legend.BoxY));
        Position opposite = layout.Viewport.ToMap(new Position(legend.BoxX + legend.BoxWidth, legend.BoxY + legend.BoxHeight));
        BoundingBox box = new BoundingBox(corner.X, corner.Y, opposite.X, opposite.Y);
        Assert.DoesNotContain(prepared.Cartography.Drawings, drawing => drawing.Box.Touches(box));

        ExportScene bare = CartographerPicture.Prepare(scene, Old with { Title = " ", SeaDecorations = false }, null);
        Assert.Empty(bare.Cartography.Drawings);
        Assert.Null(bare.Title);
    }

    [AvaloniaFact]
    public void Drawings_of_a_shown_layer_are_kept_and_those_of_a_hidden_one_stay_hidden()
    {
        DrawnSymbol ship = new DrawnSymbol("dr-1", "old-ship", new Position(-60, 100), 30, 0, false, ExtraFields.None);
        CartographyLook look = CartographyLook.Default with { Shown = true, Paper = PaperChoice.White, Ink = InkChoice.Black, MapStrength = 30, Frame = FrameChoice.None };
        ExportScene shown = SceneWith(new CartographyBook(look, new[] { ship }));
        ExportScene prepared = CartographerPicture.Prepare(shown, Old with { Title = "" }, null);
        Assert.Same(ship, Assert.Single(prepared.Cartography.Drawings));  // the user drew the sea: nothing is added
        Assert.Equal(InkChoice.Black, prepared.Cartography.Look.Ink);
        Assert.Equal(30, prepared.Cartography.Look.MapStrength);
        Assert.Equal(PaperChoice.Parchment, prepared.Cartography.Look.Paper);
        Assert.Equal(FrameChoice.Ornate, prepared.Cartography.Look.Frame);

        ExportScene hidden = SceneWith(new CartographyBook(look with { Shown = false }, new[] { ship }));
        Assert.DoesNotContain(CartographerPicture.Prepare(hidden, Old, null).Cartography.Drawings, drawing => drawing.Id == "dr-1");
    }

    [AvaloniaFact]
    public void A_chosen_part_of_the_map_is_framed_and_cut_at_its_frame()
    {
        ExportScene scene = new ExportTestMap().Scene();
        ExportSettings settings = Old with { Area = new BoundingBox(20, 20, 80, 80), ShowLegend = false, Title = "", SeaDecorations = false };
        using (RenderTargetBitmap picture = PngMapPainter.Paint(scene, settings, null))
        {
            // The first province is red and goes on beyond the area: outside the frame there is only paper.
            Color outside = MapImages.PixelAt(picture, 3, picture.PixelSize.Height / 2);
            Color inside = MapImages.PixelAt(picture, picture.PixelSize.Width / 2, picture.PixelSize.Height / 2);
            Assert.True(outside.G > 130, "paper, saw " + outside);
            Assert.True(inside.R > inside.G + 60, "red, saw " + inside);
        }
    }

    [AvaloniaFact]
    public void An_svg_holds_the_same_things_and_is_well_formed()
    {
        ExportTestMap test = new ExportTestMap();
        ExportScene scene = new ExportScene(test.Editor.Map, new ProvinceShapes(test.Editor.Map), test.Features, test.Editor.Timed, test.Culture.Id, null)
        {
            Look = MapLook.Default with { ShowNames = true },
        };
        string svg = SvgMapWriter.Write(scene, Old with { Format = ExportFormat.Svg, Title = "Armorica & <Co>" }, null);
        XDocument.Parse(svg);
        Assert.Contains("wb-aged", svg);
        Assert.Contains("Armorica &amp; &lt;Co&gt;", svg);
        Assert.Contains(" opacity=\"0.62\" clip-path=\"url(#wb-inner)\"", svg);  // the pale map, cut at the frame
        Assert.DoesNotContain("avares:", svg);
        Assert.DoesNotContain("wb-aged", SvgMapWriter.Write(scene, Old with { CartographerStyle = false }, null));
    }

    [AvaloniaFact]
    public void Every_date_has_the_title_over_it_and_no_ship_under_its_legend()
    {
        ExportScene scene = new ExportTestMap().Scene();
        ExportSettings settings = Old with { Format = ExportFormat.Svg, AllDates = true };
        string svg = SvgMapWriter.Write(scene, settings, null);
        Assert.True(svg.IndexOf("wb-title-layer", StringComparison.Ordinal) > svg.LastIndexOf("wb-legend", StringComparison.Ordinal));
        ExportScene prepared = CartographerPicture.Prepare(scene, settings, null);
        CartographySheet sheet = prepared.CartographyAt(settings, null)!;
        ExportLayout layout = ExportLayout.For(prepared, settings, sheet);
        foreach (string? date in prepared.AllDateIds())
        {
            LegendLayout legend = prepared.LegendIn(layout, sheet.Look, sheet.Inner, date);
            Position corner = layout.Viewport.ToMap(new Position(legend.BoxX, legend.BoxY));
            Position opposite = layout.Viewport.ToMap(new Position(legend.BoxX + legend.BoxWidth, legend.BoxY + legend.BoxHeight));
            BoundingBox box = new BoundingBox(corner.X, corner.Y, opposite.X, opposite.Y);
            Assert.DoesNotContain(prepared.Cartography.Drawings, drawing => drawing.Box.Touches(box));
        }
    }

    [AvaloniaFact]
    public void The_user_s_waves_do_not_prevent_ships_but_a_drawn_title_prevents_another()
    {
        CartographyLook look = CartographyLook.Default with { Shown = true };
        DrawnSymbol waves = new DrawnSymbol("dr-1", "waves", new Position(-30, 100), 10, 0, false, ExtraFields.None);
        DrawnSymbol title = new DrawnSymbol("dr-2", "title", new Position(200, -60), 100, 0, false, ExtraFields.None);
        ExportScene prepared = CartographerPicture.Prepare(SceneWith(new CartographyBook(look, new[] { waves, title })), Old, null);
        Assert.True(prepared.Cartography.Drawings.Count > 2);
        Assert.Null(prepared.Title);
    }

    [AvaloniaFact]
    public void The_grid_knows_land_lakes_and_islands()
    {
        LandGrid grid = new LandGrid(new[] { Square(0, 100), Square(20, 80), Square(40, 60) }, new BoundingBox(-50, -50, 150, 150), 1);
        Assert.True(grid.IsLand(new Position(10, 50)));
        Assert.False(grid.IsLand(new Position(30, 50)), "a lake");
        Assert.True(grid.IsLand(new Position(50, 50)), "an island in the lake");
        Assert.False(grid.IsLand(new Position(-10, 50)));
        Assert.False(grid.IsLand(new Position(500, 50)), "outside the grid");
    }

    [AvaloniaFact]
    public void Odd_maps_can_be_exported()
    {
        MapEditor empty = new MapEditor(new ProvinceMap());
        MapEditor one = new MapEditor(GridMap.Build(1, 1));
        MapEditor flat = new MapEditor(GridMap.Build(40, 1));
        foreach (MapEditor editor in new[] { empty, one, flat })
        {
            ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, null, null);
            Assert.NotEmpty(PngMapPainter.Export(scene, Old, null));
            XDocument.Parse(SvgMapWriter.Write(scene, Old with { Area = new BoundingBox(5000, 5000, 6000, 5010) }, null));
        }
    }

    [AvaloniaFact]
    public void A_detailed_ocean_and_a_small_part_take_seconds()
    {
        using IDisposable speedLock = SpeedTestLock.Take();

        // One island with a wild coast of 40,000 points.
        List<Position> coast = new List<Position>();
        for (int i = 0; i < 40000; i++)
        {
            double angle = 2 * Math.PI * i / 40000;
            double reach = 1000 + (60 * Math.Sin(angle * 90)) + (6 * Math.Sin(angle * 2500));
            coast.Add(new Position(reach * Math.Cos(angle), reach * Math.Sin(angle)));
        }

        // The coast is two borders between two points, half and half.
        MapPoint[] ends = { new MapPoint("pt-1", coast[0]), new MapPoint("pt-2", coast[20000]) };
        Border[] borders =
        {
            new Border("bd-1", "pt-1", "pt-2", coast.GetRange(1, 19999)),
            new Border("bd-2", "pt-2", "pt-1", coast.GetRange(20001, 19999)),
        };
        ProvinceRing ring = new ProvinceRing(new[] { new BorderStep("bd-1", false), new BorderStep("bd-2", false) });
        ProvinceMap map = new ProvinceMap(ends, borders, new[] { new Province("pv-1", "Island", new[] { ring }) });
        MapEditor editor = new MapEditor(map);
        ExportScene scene = new ExportScene(map, new ProvinceShapes(map), editor.Features, editor.Timed, null, null);
        Stopwatch watch = Stopwatch.StartNew();
        PngMapPainter.Export(scene, Old, null);
        double whole = watch.Elapsed.TotalSeconds;
        watch.Restart();
        byte[] part = SvgMapWriter.Export(scene, Old with { Area = new BoundingBox(980, -20, 1020, 20) }, null);
        TestContext.Current.SendDiagnosticMessage("Coast of 40,000 points: whole " + whole + " s; small part " + watch.Elapsed.TotalSeconds + " s, " + (part.Length / 1e6) + " MB");
        Assert.InRange(whole, 0, 30);
        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 30);
    }

    private static List<Position> Square(double low, double high)
    {
        return new List<Position> { new Position(low, low), new Position(high, low), new Position(high, high), new Position(low, high) };
    }

    [AvaloniaFact]
    public void A_large_map_takes_seconds()
    {
        using IDisposable speedLock = SpeedTestLock.Take();
        MapEditor editor = new MapEditor(GridMap.Build(100, 50));
        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, null, null);
        Stopwatch watch = Stopwatch.StartNew();
        PngMapPainter.Export(scene, Old with { Width = 4000 }, null);
        TestContext.Current.SendDiagnosticMessage("Cartographer PNG of 5,000 provinces: " + watch.Elapsed.TotalSeconds + " s");
        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 60);
    }

    [AvaloniaFact]
    public void Pictures_of_the_example_world_to_look_at()
    {
        MapEditor editor = ExampleWorld.Build();
        editor.ShowDate(editor.Timed.Timeline.Dates[^1].Id);
        ExportSettings settings = Old with { Width = 2400, Title = "The Silver Sea" };
        foreach (bool ownLayer in new[] { false, true })
        {
            ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-states", null)
            {
                Look = editor.Look with { ShowNames = true },
                Characters = editor.Characters,
                Cartography = editor.Cartography.WithLook(editor.Cartography.Look with { Shown = ownLayer }),
            };
            string name = "cartographer-" + (ownLayer ? "own-drawings" : "plain");
            using (RenderTargetBitmap picture = PngMapPainter.Paint(scene, settings, editor.ShownDateId))
            {
                MapImages.Save(picture, name + ".png");
            }

            string folder = Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests");
            File.WriteAllBytes(Path.Combine(folder, name + ".svg"), SvgMapWriter.Export(scene, settings with { Format = ExportFormat.Svg, AllDates = false }, editor.ShownDateId));
            BoundingBox part = new BoundingBox(400, 300, 900, 650);
            using (RenderTargetBitmap picture = PngMapPainter.Paint(scene, settings with { Area = part }, editor.ShownDateId))
            {
                MapImages.Save(picture, name + "-part.png");
            }
        }
    }

    private static ExportScene SceneWith(CartographyBook book)
    {
        ExportTestMap test = new ExportTestMap();
        return new ExportScene(test.Editor.Map, new ProvinceShapes(test.Editor.Map), test.Features, test.Editor.Timed, test.Culture.Id, null) { Cartography = book };
    }
}
