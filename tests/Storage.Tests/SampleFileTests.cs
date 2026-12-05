// SampleFileTests.cs
//
// WHAT: every sample map in samples/ must open without problems, and saving
// it again must give exactly the same text. This also proves the writer's
// output is stable: same map, same file, on Windows and on macOS.

using System.Collections.Generic;
using System.IO;

using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class SampleFileTests
{
    public static IEnumerable<object[]> SampleFiles()
    {
        foreach (string path in Directory.GetFiles(TestMaps.SamplesFolder, "*.map.json"))
        {
            yield return new object[] { Path.GetFileName(path) };
        }
    }

    [Fact]
    public void There_is_at_least_one_sample()
    {
        Assert.NotEmpty(SampleFiles());
    }

    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void Sample_opens_and_saves_back_to_the_same_text(string fileName)
    {
        // Line ends are normalised in case git turned "\n" into "\r\n" on Windows.
        string text = File.ReadAllText(Path.Combine(TestMaps.SamplesFolder, fileName)).Replace("\r\n", "\n");
        Map map = MapJsonReader.Read(text);
        Assert.Equal(text, MapJsonWriter.Write(map));
    }

    [Fact]
    public void Two_kingdoms_sample_has_the_expected_content()
    {
        string text = File.ReadAllText(Path.Combine(TestMaps.SamplesFolder, "two-kingdoms.map.json"));
        Map map = MapJsonReader.Read(text);
        Assert.Equal(7, map.Points.Count);
        Assert.Equal(8, map.Borders.Count);
        Assert.Equal(2, map.Recipes.Count);
        Assert.Equal("Côte-d'Estval", map.Provinces[1].Name);
        Assert.Equal(2, map.Provinces[0].Rings.Count); // outer edge + lake
        Assert.Equal("river", map.FindRecipe("bd-river")!.StyleName);
    }
}
