// FeatureFileTests.cs
//
// WHAT: rivers and cities in map files (format 1.4, step 7b): they are
// saved and read back the same (effects, width, recipe, fields from a newer
// app); files without them still open; the record of a carved channel is
// never written; and broken rivers or cities give clear messages.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class FeatureFileTests
{
    private const string Features = """
        "rivers": [
          { "id": "rv-aulne", "name": "Aulne", "line": [1, 1, 3, 2, 5, 1],
            "recipe": { "guide": [1, 1, 5, 1], "style": "river", "styleVersion": 1, "roughness": 0.4, "seed": 7 },
            "magnet": true, "split": false, "channel": true, "channelWidth": 0.5, "navigable": true }
        ],
        "cities": [ { "id": "ct-kemper", "name": "Kemper", "x": 2, "y": 3, "size": "large" } ],
        """;

    private static string Triangle(string features)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.5\",\n" + features);
    }

    [Fact]
    public void Rivers_and_cities_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Features));
        River river = map.Features.FindRiver("rv-aulne")!;
        Assert.Equal("Aulne", river.Name);
        Assert.Equal(new RiverEffects(true, false, true, 0.5), river.Effects);
        Assert.Equal(3, river.Line.Count);
        Assert.Equal("river", river.Recipe!.StyleName);
        Assert.Equal(7, river.Recipe.Seed);
        City city = map.Features.FindCity("ct-kemper")!;
        Assert.Equal(new Position(2, 3), city.Position);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"formatVersion\": \"1.13\"", saved);
        Assert.Contains("\"navigable\": true", saved); // a newer app's field on a river is kept
        Assert.Contains("\"size\": \"large\"", saved); // ... and on a city
        Assert.Contains("\"line\": [1, 1, 3, 2, 5, 1]", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_file_without_rivers_and_cities_opens_and_saves_without_them()
    {
        Map map = MapJsonReader.Read(MinimalFiles.Triangle);
        Assert.Empty(map.Features.Rivers);
        Assert.Empty(map.Features.Cities);
        string saved = MapJsonWriter.Write(map);
        Assert.DoesNotContain("\"rivers\"", saved);
        Assert.DoesNotContain("\"cities\"", saved);
    }

    [Fact]
    public void A_carved_channel_is_saved_as_its_effects_only()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new List<Position> { new(0, 0), new(100, 0), new(100, 100), new(0, 100), new(0, 0) }, 1));
        River river = new River("rv-fjord", "Fjord", new List<Position> { new(50, -20), new(50, 60) }, null, new RiverEffects(false, false, true, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);

        string saved = MapJsonWriter.Write(editor.ToDocument());
        Map reopened = MapJsonReader.Read(saved);
        Assert.True(reopened.Features.Rivers[0].Effects.Channel);
        Assert.Null(reopened.Features.Rivers[0].ShapingRecord);
        // The carved land is saved as ordinary shapes: the fjord stays water.
        Assert.Equal(saved, MapJsonWriter.Write(reopened));
    }

    [Theory]
    [InlineData("\"line\": [1, 1, 3, 2, 5, 1]", "\"line\": [1, 1]", "rivers[0].line: a river needs at least 2 positions.")]
    [InlineData("\"channelWidth\": 0.5", "\"channelWidth\": 0", "rivers[0].channelWidth: must be a number above 0.")]
    [InlineData("\"magnet\": true", "\"magnet\": 1", "rivers[0].magnet: must be true or false")]
    [InlineData("\"ct-kemper\"", "\"pv-1\"", "provinces[0] ('pv-1'): the ID is already used by cities[0] ('pv-1').")]
    [InlineData("\"ct-kemper\"", "\"rv-aulne\"", "cities ('rv-aulne'): the ID is already used by another river or city.")]
    [InlineData("\"x\": 2", "\"x\": \"two\"", "cities[0].x: must be a number")]
    [InlineData("\"styleVersion\": 1", "\"styleVersion\": 0", "rivers[0] ('rv-aulne'), recipe: the style version must be 1 or more.")]
    public void Broken_rivers_and_cities_give_clear_messages(string from, string to, string expected)
    {
        string text = Triangle(Features).Replace(from, to);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, problem => problem.StartsWith(expected, StringComparison.Ordinal));
    }
}
