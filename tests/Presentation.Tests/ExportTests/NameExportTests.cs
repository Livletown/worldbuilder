// NameExportTests.cs
//
// WHAT: the map's look in exported pictures (0.19.0): an SVG writes each
// region's name as text along a path and the borders between values, a
// map with the default look exports as before, and a PNG draws the names
// (its pixels differ from the same picture without them).
// WHY: an exported picture must match what the window shows.

using System.Collections.Generic;
using System.Xml.Linq;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Labels;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

public sealed class NameExportTests
{
    private static readonly MapLook Named = MapLook.Default with { ShowNames = true, Borders = BorderDisplay.ValuesOnly, SmallestPixels = 4 };

    [AvaloniaFact]
    public void An_svg_writes_names_along_paths_and_the_borders_between_values()
    {
        ExportTestMap map = new ExportTestMap();
        ExportScene scene = map.Scene();
        ExportScene named = new ExportScene(scene.Map, scene.Shapes, scene.Features, scene.Timed, scene.AttributeId, scene.LevelId) { Look = Named };

        string svg = SvgMapWriter.Write(named, ExportTestMap.Settings(ExportFormat.Svg) with { AllDates = false }, null);

        XDocument document = XDocument.Parse(svg);
        List<string> texts = new List<string>();
        foreach (XElement element in document.Descendants())
        {
            if (element.Name.LocalName == "textPath")
            {
                texts.Add(element.Value);
            }
        }

        // At the start, only the first province has a value (Breton).
        Assert.Equal(new[] { "BRETON" }, texts);
        Assert.Contains("xlink:href=\"#wb-name-0-0\"", svg);
        Assert.DoesNotContain("<use xlink:href=\"#wb-borders\"", svg);
    }

    [AvaloniaFact]
    public void The_default_look_exports_as_before()
    {
        ExportTestMap map = new ExportTestMap();

        string svg = SvgMapWriter.Write(map.Scene(), ExportTestMap.Settings(ExportFormat.Svg), null);

        Assert.DoesNotContain("textPath", svg);
        Assert.Contains("<use xlink:href=\"#wb-borders\"/>", svg);
    }

    [AvaloniaFact]
    public void A_png_draws_the_names()
    {
        ExportTestMap map = new ExportTestMap();
        ExportScene plain = map.Scene();
        ExportScene named = new ExportScene(plain.Map, plain.Shapes, plain.Features, plain.Timed, plain.AttributeId, plain.LevelId) { Look = Named };
        ExportSettings settings = ExportTestMap.Settings(ExportFormat.Png) with { ShowLegend = false, ShowCities = false, ShowRivers = false };

        using (RenderTargetBitmap with = PngMapPainter.Paint(named, settings, null))
        using (RenderTargetBitmap without = PngMapPainter.Paint(plain, settings, null))
        {
            MapImages.Save(with, "export-names-0.19.0.png");
            int differing = 0;
            for (int x = 0; x < with.PixelSize.Width; x += 4)
            {
                for (int y = 0; y < with.PixelSize.Height; y += 4)
                {
                    if (!MapImages.Near(MapImages.PixelAt(with, x, y), MapImages.PixelAt(without, x, y)))
                    {
                        differing++;
                    }
                }
            }

            Assert.True(differing > 50, "only " + differing + " sampled pixels differ");
        }
    }
}
