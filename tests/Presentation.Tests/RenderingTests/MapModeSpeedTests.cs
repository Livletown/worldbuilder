// MapModeSpeedTests.cs
//
// WHAT: the step 8 benchmark: on demo maps of 5,000 and 10,000 provinces,
// every province is placed in a three-level group family (area, region,
// empire) and given a category; then the time to switch map mode (new
// colouring + a whole-map picture) and to make the legend is measured.
// Since 0.73.0 also: a map where every province is a vassal striped with its
// overlord's colour (the slowest picture of states).
// The numbers go to artifacts/visual-tests/map-mode-speed.txt and the
// test output.
//
// WHY: the design document's test for step 8 is "switch modes on a
// 5,000-province map without delay". As in RendererSpeedTests.cs, the
// limits asserted are generous (build machines are slow); they only catch
// a disaster. The real numbers go in the step report.
//
// Every picture is disposed at once ("using"): each holds about 6 MB of
// memory outside .NET. The first version left them to the garbage
// collector, and the test process crashed now and then inside Skia while
// drawing (seen on Windows, macOS and Linux under load; crash report
// pointed at MapPainter.PaintMap called from this test).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

/// <summary>Speed of switching map modes on large maps.</summary>
public sealed class MapModeSpeedTests
{
    private const int Width = 1600;
    private const int Height = 1000;

    [AvaloniaFact]
    public void Switching_map_modes_is_fast_on_5000_and_10000_provinces()
    {
        using IDisposable speedLock = SpeedTestLock.Take();
        StringBuilder report = new StringBuilder();
        report.AppendLine("Map mode speed (" + DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            + ", " + Environment.OSVersion + ", image " + Width + "x" + Height + ", Skia on CPU)");
        Measure(100, 50, report);
        Measure(100, 100, report);

        string folder = Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "map-mode-speed.txt"), report.ToString());
        TestContext.Current.SendDiagnosticMessage(report.ToString());
    }

    private static void Measure(int columns, int rows, StringBuilder report)
    {
        ProvinceMap map = GridMap.Build(columns, rows);
        ProvinceShapes shapes = new ProvinceShapes(map);
        AttributeBook book = BuildBook(map);
        List<string> ids = new List<string>();
        foreach (Province province in map.Provinces)
        {
            ids.Add(province.Id);
        }

        MapPainter painter = new MapPainter();
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, Width, Height, 10);
        using (MapImages.Paint(painter, shapes, viewport, Width, Height))
        {
            // Warm-up picture, thrown away.
        }

        // Each switch: a new colouring, then a whole-map picture (what the
        // window does), then the legend of the new mode.
        List<MapModeEntry> modes = MapModeList.Build(book);
        Stopwatch watch = Stopwatch.StartNew();
        double slowestSwitch = 0;
        double slowestLegend = 0;
        foreach (MapModeEntry mode in modes)
        {
            watch.Restart();
            painter.Colouring = mode.AttributeId == null
                ? new DistinctColouring()
                : new AttributeColouring(() => book, mode.AttributeId, mode.LevelId);
            using (MapImages.Paint(painter, shapes, viewport, Width, Height))
            {
                slowestSwitch = Math.Max(slowestSwitch, watch.Elapsed.TotalMilliseconds);
            }

            watch.Restart();
            MapLegend legend = mode.AttributeId == null
                ? MapLegend.ForPlainProvinces(ids.Count)
                : MapLegend.For(book, mode.AttributeId, mode.LevelId, ids);
            slowestLegend = Math.Max(slowestLegend, watch.Elapsed.TotalMilliseconds);
            Assert.NotNull(legend);
        }

        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "{0} provinces, {1} modes: slowest switch (colouring + whole-map picture) {2:0} ms; slowest legend {3:0.0} ms",
            columns * rows, modes.Count, slowestSwitch, slowestLegend));

        Assert.Equal(5, modes.Count);
        Assert.True(slowestSwitch < 10000, $"switching took {slowestSwitch} ms");
        Assert.True(slowestLegend < 2000, $"the legend took {slowestLegend} ms");
    }

    [AvaloniaFact]
    public void A_map_of_10000_striped_vassals_is_drawn_without_long_delay()
    {
        using IDisposable speedLock = SpeedTestLock.Take();
        ProvinceMap map = GridMap.Build(100, 100);
        ProvinceShapes shapes = new ProvinceShapes(map);
        List<PoliticalState> states = new List<PoliticalState> { new PoliticalState("st-top", "Empire", Colour(3), null, null) };
        for (int i = 0; i < 1000; i++)
        {
            states.Add(new PoliticalState("st-" + i, "Vassal " + i, Colour(i + 7), "st-top", "lk-v"));
        }

        AttributeBook book = AttributeBook.Empty.WithNewAttribute(
            AttributeDefinition.MakeStates("at-s", "States", new[] { new LinkKind("lk-v", "Vassal", LinkColouring.OwnColourStriped, true) }, states));
        for (int i = 0; i < map.Provinces.Count; i++)
        {
            book = book.WithValue("at-s", map.Provinces[i].Id, AttributeValue.FromState("st-" + (i / 10)));
        }

        MapPainter painter = new MapPainter { Colouring = new AttributeColouring(() => book, "at-s", "depth-0") };
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, Width, Height, 10);
        using (MapImages.Paint(painter, shapes, viewport, Width, Height))
        {
            // Warm-up picture, thrown away.
        }

        Stopwatch watch = Stopwatch.StartNew();
        using (MapImages.Paint(painter, shapes, viewport, Width, Height))
        {
            watch.Stop();
        }

        File.WriteAllText(Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests", "striped-vassals-speed.txt"),
            watch.ElapsedMilliseconds + " ms for a whole-map picture of 10,000 striped provinces");
        Assert.True(watch.ElapsedMilliseconds < 10000, $"the picture took {watch.ElapsedMilliseconds} ms");
    }

    // A category "Terrain" (4 choices) and a family "Geography" (area of 10
    // provinces, region of 10 areas, empire of 10 regions); every province
    // has a value in both.
    private static AttributeBook BuildBook(ProvinceMap map)
    {
        List<CategoryChoice> choices = new List<CategoryChoice>();
        for (int i = 0; i < 4; i++)
        {
            choices.Add(new CategoryChoice("ch-" + i, "Terrain " + i, new MapColour((byte)(60 * i), 120, 200)));
        }

        int count = map.Provinces.Count;
        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        for (int e = 0; e * 1000 < count; e++)
        {
            groups.Add(new ProvinceGroup("gr-e" + e, "Empire " + e, Colour(e), "lv-empire", null));
        }

        for (int r = 0; r * 100 < count; r++)
        {
            groups.Add(new ProvinceGroup("gr-r" + r, "Region " + r, Colour(r + 7), "lv-region", "gr-e" + (r / 10)));
        }

        for (int a = 0; a * 10 < count; a++)
        {
            groups.Add(new ProvinceGroup("gr-a" + a, "Area " + a, Colour(a + 13), "lv-area", "gr-r" + (a / 10)));
        }

        AttributeDefinition geography = AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region"), new GroupLevel("lv-empire", "Empire") }, groups);
        AttributeBook book = AttributeBook.Empty
            .WithNewAttribute(AttributeDefinition.MakeCategory("at-terrain", "Terrain", choices))
            .WithNewAttribute(geography);
        for (int i = 0; i < count; i++)
        {
            string id = map.Provinces[i].Id;
            book = book.WithValue("at-terrain", id, AttributeValue.FromChoice("ch-" + (i % 4)))
                .WithValue("at-geo", id, AttributeValue.FromGroup("gr-a" + (i / 10)));
        }

        return book;
    }

    private static MapColour Colour(int n)
    {
        return new MapColour((byte)(37 * n % 256), (byte)(91 * n % 256), (byte)(53 * n % 256));
    }
}
