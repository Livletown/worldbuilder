// StripeExportTests.cs
//
// WHAT: striped provinces in exported pictures (format 1.11, the project
// owner's request after 0.20.0: "exports skip the stripes... not good").
// A province in two larger groups of an overlapping family is filled in
// SVG with a pattern of both colours (one pattern per colour mix), and a
// PNG shows both colours inside it, as the screen does.

using System.Collections.Generic;
using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

public sealed class StripeExportTests
{
    private static readonly MapColour Green = new MapColour(0x1E, 0xA0, 0x3C);
    private static readonly MapColour Yellow = new MapColour(0xF0, 0xD0, 0x20);

    // The export map with a family: the area Léon lies in Brittany (green,
    // main) and Armorica (yellow); every province is in Léon.
    private static ExportScene StripedScene(ExportTestMap map)
    {
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", ExportTestMap.Red, "lv-area", "gr-brittany", otherParentIds: new[] { "gr-armorica" }),
                new ProvinceGroup("gr-brittany", "Brittany", Green, "lv-region", null),
                new ProvinceGroup("gr-armorica", "Armorica", Yellow, "lv-region", null),
            },
            overlapping: true);
        Assert.True(map.Editor.Execute(new CreateAttributeCommand(family)).WasDone);
        List<string> all = new List<string>();
        foreach (Model.Geometry.Province province in map.Editor.Map.Provinces)
        {
            all.Add(province.Id);
        }

        Assert.True(map.Editor.Execute(new SetAttributeValueCommand("at-geo", all, AttributeValue.FromGroup("gr-leon"))).WasDone);
        return new ExportScene(map.Editor.Map, new ProvinceShapes(map.Editor.Map), map.Features, map.Editor.Timed, "at-geo", "lv-region");
    }

    [AvaloniaFact]
    public void An_svg_fills_striped_provinces_with_one_shared_pattern()
    {
        ExportTestMap map = new ExportTestMap();
        ExportScene scene = StripedScene(map);
        string svg = SvgMapWriter.Write(scene, ExportTestMap.Settings(ExportFormat.Svg) with { AllDates = false }, null);

        Assert.Single(Regex.Matches(svg, "<pattern "));
        Assert.Contains("patternTransform=\"rotate(-45)\"", svg);
        Assert.Contains("fill=\"" + SvgText.Colour(Green) + "\"", svg);
        Assert.Contains("fill=\"" + SvgText.Colour(Yellow) + "\"", svg);
        int provinces = map.Editor.Map.Provinces.Count;
        Assert.Equal(provinces, Regex.Matches(svg, "fill=\"url\\(#wb-stripes0-0\\)\"").Count);  // every province
        System.Xml.Linq.XDocument.Parse(svg);  // still well-formed
        string folder = System.IO.Path.Combine(MapImages.RepositoryFolder(), "artifacts", "visual-tests");
        System.IO.Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "export-stripes-0.20.1.svg"), svg);  // to look at
    }

    [AvaloniaFact]
    public void A_png_shows_both_colours_inside_a_striped_province()
    {
        ExportScene scene = StripedScene(new ExportTestMap());
        ExportSettings settings = ExportTestMap.Settings(ExportFormat.Png) with { ShowLegend = false, ShowCities = false, ShowRivers = false };
        using (RenderTargetBitmap picture = PngMapPainter.Paint(scene, settings, null))
        {
            MapImages.Save(picture, "export-stripes-0.20.1.png");
            bool greenSeen = false;
            bool yellowSeen = false;
            for (int x = 0; x < picture.PixelSize.Width; x += 2)
            {
                for (int y = 0; y < picture.PixelSize.Height; y += 2)
                {
                    Avalonia.Media.Color pixel = MapImages.PixelAt(picture, x, y);
                    greenSeen |= pixel.G > 120 && pixel.R < 90 && pixel.B < 120;
                    yellowSeen |= pixel.R > 180 && pixel.G > 160 && pixel.B < 120;
                }
            }

            Assert.True(greenSeen, "the main region's colour");
            Assert.True(yellowSeen, "the other region's colour, in stripes");
        }
    }
}
