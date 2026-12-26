// RendererSpeedTests.cs
//
// WHAT: the renderer benchmark asked for by the design document (step 3):
// demo maps of 5,000 and 10,000 provinces, timed for preparing, drawing
// (whole map, then zoomed in), picking and updating after an edit.
// The numbers are written to artifacts/visual-tests/renderer-speed.txt and
// to the test output.
// WHY: the project owner needs fast drawing on a map of about 5,000 provinces. The limits
// asserted here are generous (build machines are slow and busy); they only
// catch a disaster. The real numbers go in the step report.
//
// Note: tests draw with Skia on the processor (CPU). The app on a laptop
// can use the graphics card, so it should be at least as fast (inferred).

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

/// <summary>Speed measurements of the renderer on large demo maps.</summary>
public sealed class RendererSpeedTests
{
    private const int Width = 1600;
    private const int Height = 1000;

    [AvaloniaFact]
    public void Renderer_is_fast_enough_on_5000_and_10000_provinces()
    {
        // Waits for any other speed test to finish (SpeedTestLock.cs).
        using IDisposable speedLock = SpeedTestLock.Take();
        StringBuilder report = new StringBuilder();
        report.AppendLine("Renderer speed (" + DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            + ", " + Environment.OSVersion + ", image " + Width + "x" + Height + ", Skia on CPU)");
        Measure(100, 50, report);
        Measure(100, 100, report);

        string folder = Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "renderer-speed.txt"), report.ToString());
        TestContext.Current.SendDiagnosticMessage(report.ToString());
    }

    private static void Measure(int columns, int rows, StringBuilder report)
    {
        Stopwatch watch = Stopwatch.StartNew();
        ProvinceMap map = GridMap.Build(columns, rows);
        double openMs = Lap(watch);

        ProvinceShapes shapes = new ProvinceShapes(map);
        double prepareMs = Lap(watch);

        MapPainter painter = new MapPainter();
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, Width, Height, 10);
        // Pictures are disposed at once (see MapModeSpeedTests.cs: left to
        // the garbage collector, they made the test process crash now and then).
        using RenderTargetBitmap whole = MapImages.Paint(painter, shapes, viewport, Width, Height);
        double firstWholeMs = Lap(watch);
        MapImages.Paint(painter, shapes, viewport, Width, Height).Dispose();
        double wholeMs = Lap(watch);
        int drawnWhole = painter.LastDrawnCount;
        if (columns * rows == 10000)
        {
            MapImages.Save(whole, "renderer-10000.png");
        }

        // Zoomed in on the middle (about 200 provinces visible), then panned.
        viewport.ZoomAt(new Position(Width / 2.0, Height / 2.0), 8);
        MapImages.Paint(painter, shapes, viewport, Width, Height).Dispose();
        Lap(watch);
        viewport.Pan(37, 21);
        MapImages.Paint(painter, shapes, viewport, Width, Height).Dispose();
        double zoomedMs = Lap(watch);
        int drawnZoomed = painter.LastDrawnCount;

        // 10,000 picks at spread-out positions.
        ProvincePicker picker = new ProvincePicker(shapes);
        int found = 0;
        for (int i = 0; i < 10000; i++)
        {
            Position p = new Position((i * 7.31) % (columns * GridMap.CellSize), (i * 3.17) % (rows * GridMap.CellSize));
            found += picker.FindAt(p) == null ? 0 : 1;
        }

        double pickMs = Lap(watch);

        // One edit (a line across a few provinces) and the partial update.
        ProvinceChanges changes = map.AddLine(new[] { new Position(1010, 1020), new Position(1290, 1270) }, 0.5);
        Lap(watch);
        int rebuilt = shapes.Update(changes);
        double updateMs = Lap(watch);

        report.AppendLine(string.Format(
            CultureInfo.InvariantCulture,
            "{0} provinces: build+check map {1:0} ms; prepare {2:0} ms; first whole-map picture {3:0} ms; " +
            "next whole-map picture {4:0} ms ({5} drawn); zoomed-in picture {6:0} ms ({7} drawn); " +
            "10,000 picks {8:0} ms; update after an edit {9:0.0} ms ({10} provinces rebuilt)",
            columns * rows, openMs, prepareMs, firstWholeMs, wholeMs, drawnWhole, zoomedMs, drawnZoomed, pickMs, updateMs, rebuilt));

        Assert.Equal(columns * rows, drawnWhole);
        Assert.True(drawnZoomed < drawnWhole / 4);
        Assert.True(found > 9000);
        Assert.False(changes.WasRefused);
        Assert.InRange(rebuilt, 1, 60);

        // Disaster limits only (see the file header).
        Assert.True(prepareMs < 20000, $"prepare took {prepareMs} ms");
        Assert.True(wholeMs < 10000, $"whole picture took {wholeMs} ms");
        Assert.True(zoomedMs < 5000, $"zoomed picture took {zoomedMs} ms");
        Assert.True(pickMs < 5000, $"picking took {pickMs} ms");
        Assert.True(updateMs < 2000, $"update took {updateMs} ms");
    }

    private static double Lap(Stopwatch watch)
    {
        double ms = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        return ms;
    }
}
