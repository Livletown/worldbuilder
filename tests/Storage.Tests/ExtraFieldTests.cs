// ExtraFieldTests.cs
//
// WHAT: a file from a NEWER minor version (1.3, with fields this app does not
// know) opens, and saving it keeps every unknown field unchanged.
// WHY: a friend on an older app version must never delete your newer data.

using System.IO;

using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class ExtraFieldTests
{
    private static Map ReadFutureFile()
    {
        string text = File.ReadAllText(Path.Combine(TestMaps.TestFilesFolder, "future-minor-version.json"));
        return MapJsonReader.Read(text);
    }

    [Fact]
    public void Unknown_fields_are_kept_at_every_level()
    {
        Map map = ReadFutureFile();

        Assert.True(map.Extras.TryGet("realms", out string realms));
        Assert.Contains("Realm of Ash", realms);
        Assert.True(map.Points[0].Extras.TryGet("elevation", out string elevation));
        Assert.Equal("120", elevation);
        Assert.True(map.Borders[0].Extras.TryGet("kind", out _));
        Assert.True(map.FindRecipe("bd-bc")!.Extras.TryGet("peakHeight", out string peak));
        Assert.Equal("2.5", peak);
        Assert.True(map.Provinces[0].Extras.TryGet("population", out string population));
        Assert.Equal("null", population);
    }

    [Fact]
    public void Unknown_fields_survive_saving_and_reopening()
    {
        string saved = MapJsonWriter.Write(ReadFutureFile());
        Map reopened = MapJsonReader.Read(saved);

        Assert.Contains("\"elevation\": 120", saved);
        Assert.Contains("Vía Vetus", saved); // accents stay readable
        Assert.Contains("\"peakHeight\": 2.5", saved);
        Assert.True(reopened.Extras.TryGet("realms", out _));
        Assert.Equal(MapJsonWriter.Write(reopened), saved);
    }

    [Fact]
    public void Unknown_fields_inside_ring_steps_are_reported_not_lost()
    {
        string text = MinimalFiles.Triangle.Replace("{ \"border\": \"bd-ab\", \"reversed\": false }",
            "{ \"border\": \"bd-ab\", \"reversed\": false, \"note\": 1 }");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, p => p.Contains("provinces[0].rings[0][0].note"));
    }
}
