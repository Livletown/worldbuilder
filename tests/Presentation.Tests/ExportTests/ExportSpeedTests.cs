// ExportSpeedTests.cs
//
// WHAT: the step 11 benchmark: on the 5,000-province demo map with a
// category attribute and 100 history dates (each date changes 50
// provinces), it times a PNG 4,000 pixels wide and an SVG with every date
// as a layer and the values stored, and notes the files' sizes. The
// numbers go to artifacts/visual-tests/export-speed.txt and the test
// output. It also saves the PNG (export-5000.png) and the small test map
// as export.svg to look at.
//
// WHY: the owner's maps are about 5,000 provinces and 100 dates (project
// notes). As in the other speed tests, the limits asserted are generous;
// they only catch a disaster. The real numbers go in the step report.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

/// <summary>Speed and size of exports of a large map.</summary>
public sealed class ExportSpeedTests
{
    [AvaloniaFact]
    public void Exporting_5000_provinces_and_100_dates_takes_seconds_not_minutes()
    {
        using IDisposable speedLock = SpeedTestLock.Take();
        MapEditor editor = BuildLargeMap();
        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-culture", null);
        string shownDate = editor.Timed.Timeline.Dates[50].Id;

        Stopwatch watch = Stopwatch.StartNew();
        byte[] png = PngMapPainter.Export(scene, ExportSettings.Default, shownDate);
        double pngSeconds = watch.Elapsed.TotalSeconds;

        watch.Restart();
        byte[] svg = SvgMapWriter.Export(scene, ExportSettings.Default with { Format = ExportFormat.Svg }, shownDate);
        double svgSeconds = watch.Elapsed.TotalSeconds;

        StringBuilder report = new StringBuilder();
        report.AppendLine("Export speed (" + DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ", " + Environment.OSVersion + ")");
        report.AppendLine("5,000 provinces, 101 layers (starting values + 100 dates), one category attribute.");
        report.AppendLine(string.Format(CultureInfo.InvariantCulture, "PNG 4,000 px wide: {0:0.00} s, {1:0.0} MB", pngSeconds, png.Length / 1e6));
        report.AppendLine(string.Format(CultureInfo.InvariantCulture, "SVG every date, values stored: {0:0.00} s, {1:0.0} MB", svgSeconds, svg.Length / 1e6));
        string folder = Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "export-speed.txt"), report.ToString());
        File.WriteAllBytes(Path.Combine(folder, "export-5000.png"), png);
        TestContext.Current.SendDiagnosticMessage(report.ToString());

        Assert.InRange(pngSeconds, 0, 60);
        Assert.InRange(svgSeconds, 0, 120);
    }

    [AvaloniaFact]
    public void The_small_test_map_is_saved_as_an_svg_to_look_at()
    {
        ExportTestMap test = new ExportTestMap();
        string folder = Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "export.svg");
        File.WriteAllBytes(path, SvgMapWriter.Export(test.Scene(), ExportTestMap.Settings(ExportFormat.Svg, 1200), null));
        Assert.True(new FileInfo(path).Length > 1000);
    }

    // The demo map, a 5-choice culture, 100 dates; at each date 50 provinces change culture.
    private static MapEditor BuildLargeMap()
    {
        MapEditor editor = new MapEditor(DemoMap.Build(100, 50));
        List<CategoryChoice> choices = new List<CategoryChoice>();
        for (int i = 0; i < 5; i++)
        {
            choices.Add(new CategoryChoice("ch-" + i, "Culture " + i, new MapColour((byte)(40 * i), 120, (byte)(200 - (30 * i)))));
        }

        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-culture", "Culture", choices))).WasDone);
        List<string> all = new List<string>();
        foreach (Worldbuilder.Model.Geometry.Province province in editor.Map.Provinces)
        {
            all.Add(province.Id);
        }

        Assert.True(editor.Execute(new SetAttributeValueCommand("at-culture", all, AttributeValue.FromChoice("ch-0"))).WasDone);
        for (int d = 0; d < 100; d++)
        {
            string dateId = "dt-" + d;
            Assert.True(editor.Execute(new AddDateCommand(new HistoryDate(dateId, "Year " + (1000 + d), 1000 + d))).WasDone);
            editor.ShowDate(dateId);
            List<string> changed = all.GetRange((d * 50) % all.Count, 50);
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-culture", changed, AttributeValue.FromChoice("ch-" + ((d % 4) + 1)))).WasDone);
        }

        editor.ShowDate(null);
        return editor;
    }
}
