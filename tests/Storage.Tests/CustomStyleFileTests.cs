// CustomStyleFileTests.cs
//
// WHAT: tests of the "borderStyles" list of a map file (format 1.6, step
// 6c): custom styles are read and written back the same, every version is
// kept, files without the list look as before, and wrong styles are refused
// with a precise message.
//
// WHY: a friend who opens the map must get the same styles, and a file
// must never be silently damaged.

using System.Collections.Generic;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;
using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class CustomStyleFileTests
{
    private const string Styles = """
        "borderStyles": [
          { "name": "custom-1", "version": 1, "displayName": "Desert",
            "big": { "shape": "square", "pieceLength": 56, "maxDistance": 20, "cornerVariety": 11, "acuteShare": 0.18, "widestTurn": 45 },
            "small": { "shape": "none", "pieceLength": 14, "maxDistance": 5.5, "cornerVariety": 45, "acuteShare": 0, "widestTurn": 45 },
            "roundCorners": false,
            "fjords": { "chance": 0.6, "startsFrom": 0.4, "length": 3, "mouthWidth": 22, "bend": 35 } },
          { "name": "custom-1", "version": 2, "displayName": "Desert sand",
            "big": { "shape": "fewTurns", "pieceLength": 300, "maxDistance": 20, "cornerVariety": 0, "acuteShare": 0, "widestTurn": 45 },
            "small": { "shape": "smooth", "pieceLength": 10, "maxDistance": 2, "cornerVariety": 15, "acuteShare": 0, "widestTurn": 40 },
            "roundCorners": true,
            "twist": { "twist": 0.3, "changeAlongRiver": 1, "changeBetweenRivers": 0.3 } }
        ],
        """;

    private static string Triangle(string styles)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.6\",\n" + styles);
    }

    [Fact]
    public void Custom_styles_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Styles));
        Assert.Equal(2, map.Features.CustomStyles.Count);
        WalkStyle first = map.Features.FindCustomStyle("custom-1", 1)!;
        Assert.Equal("Desert", first.DisplayName);
        Assert.Equal(LayerShape.Square, first.Settings.Big.Shape);
        Assert.Equal(0.18, first.Settings.Big.AcuteShare);
        Assert.Equal(22, first.Settings.Fjords!.MouthWidth);
        Assert.Null(first.Settings.Twist);
        WalkStyle second = map.Features.NewestCustomStyles()[0];
        Assert.Equal(2, second.Version);
        Assert.Equal(LayerShape.FewTurns, second.Settings.Big.Shape);
        Assert.True(second.Settings.RoundCorners);
        Assert.Equal(0.3, second.Settings.Twist!.ChangeBetweenRivers);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"formatVersion\": \"1.18\"", saved);
        Assert.Contains("\"shape\": \"fewTurns\"", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_style_made_in_the_app_survives_saving()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new SaveCustomStyleCommand(null, "Marsh \"wet\"", WalkStyles.River));
        string saved = MapJsonWriter.Write(editor.ToDocument());
        Map again = MapJsonReader.Read(saved);
        WalkStyle style = again.Features.NewestCustomStyles()[0];
        Assert.Equal("Marsh \"wet\"", style.DisplayName);
        Assert.Equal(WalkStyles.River.Big, style.Settings.Big);
        Assert.Equal(WalkStyles.River.Small, style.Settings.Small);
        Assert.Equal(WalkStyles.River.Twist, style.Settings.Twist);
    }

    [Fact]
    public void A_file_without_custom_styles_saves_without_the_list()
    {
        Map map = MapJsonReader.Read(MinimalFiles.Triangle);
        Assert.Empty(map.Features.CustomStyles);
        Assert.DoesNotContain("\"borderStyles\"", MapJsonWriter.Write(map));
    }

    [Theory]
    [InlineData("\"shape\": \"square\"", "\"shape\": \"wavy\"", "must be none, smooth, square or fewTurns")]
    [InlineData("\"name\": \"custom-1\", \"version\": 1", "\"name\": \"fjords\", \"version\": 1", "named \"custom-\" and small letters or digits")]
    [InlineData("\"pieceLength\": 56", "\"pieceLength\": 0", "piece length")]
    [InlineData("\"version\": 2", "\"version\": 1", "listed twice")]
    [InlineData("\"chance\": 0.6", "\"chance\": 7", "fjord setting")]
    public void Wrong_styles_are_refused_with_a_clear_message(string original, string broken, string expected)
    {
        string file = Triangle(Styles.Replace(original, broken));
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(file));
        Assert.Contains(error.Problems, problem => problem.Contains(expected));
    }
}
