// CharacterFileTests.cs
//
// WHAT: characters and marriages in map files (format 1.13): read and
// saved back the same; nothing written for a map without characters;
// fields and "sex" words from a newer app are kept; a broken family (a
// missing parent, someone their own ancestor, a marriage with one spouse)
// gives a clear message.

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class CharacterFileTests
{
    private const string Family = """
        "characters": [
          { "id": "ch-robert", "name": "Robert", "sex": "male", "born": 1032, "bornText": "c. 1032", "died": 1080, "title": "Duke" },
          { "id": "ch-adela", "name": "Adela", "sex": "female", "born": 1035.5 },
          { "id": "ch-hugh", "name": "Hugh", "father": "ch-robert", "mother": "ch-adela", "outOfWedlock": true,
            "adoptiveParents": ["ch-anna"], "notes": "Second son" },
          { "id": "ch-anna", "sex": "other" }
        ],
        "marriages": [ { "id": "mg-1", "spouses": ["ch-robert", "ch-adela"], "married": 1055, "divorced": 1070,
                         "divorcedText": "around 1070", "place": "Rouen" } ],
        """;

    private static string Triangle(string characters)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.13\",\n" + characters);
    }

    [Fact]
    public void Characters_and_marriages_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Family));
        CharacterBook book = map.Characters;
        Assert.Equal(4, book.Characters.Count);
        Character robert = book.Find("ch-robert")!;
        Assert.Equal(Sex.Male, robert.Sex);
        Assert.Equal(1032, robert.Birth.Number);
        Assert.Equal("c. 1032", robert.Birth.Shown);
        Assert.Equal(1080, robert.Death.Number);
        Assert.Equal(1035.5, book.Find("ch-adela")!.Birth.Number);
        Character hugh = book.Find("ch-hugh")!;
        Assert.Equal("ch-robert", hugh.FatherId);
        Assert.Equal("ch-adela", hugh.MotherId);
        Assert.True(hugh.OutOfWedlock);
        Assert.Equal(new[] { "ch-anna" }, hugh.AdoptiveParentIds);
        Assert.Equal("Second son", hugh.Notes);
        Marriage marriage = book.FindMarriage("mg-1")!;
        Assert.Equal("around 1070", marriage.Divorced.Shown);
        Assert.Equal(1070, marriage.Divorced.Number);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"title\": \"Duke\"", saved);     // a newer app's field on a character is kept
        Assert.Contains("\"place\": \"Rouen\"", saved);    // and on a marriage
        Assert.Contains("\"sex\": \"other\"", saved);      // a newer app's word for sex is kept
        Assert.Equal(Sex.Unknown, book.Find("ch-anna")!.Sex);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_sex_chosen_here_replaces_a_newer_apps_word()
    {
        Map map = MapJsonReader.Read(Triangle(Family));
        Character anna = map.Characters.Find("ch-anna")! with { Sex = Sex.Female };
        Map changed = new Map(map.Points, map.Borders, map.Recipes, map.Provinces, characters: map.Characters.WithChanged(anna));
        string saved = MapJsonWriter.Write(changed);
        Assert.DoesNotContain("\"other\"", saved);
        Assert.Equal(Sex.Female, MapJsonReader.Read(saved).Characters.Find("ch-anna")!.Sex);
    }

    [Fact]
    public void A_map_without_characters_writes_no_character_lists()
    {
        string saved = MapJsonWriter.Write(TestMaps.Triangle());
        Assert.DoesNotContain("\"characters\"", saved);
        Assert.DoesNotContain("\"marriages\"", saved);
    }

    [Theory]
    [InlineData("""{ "id": "ch-a", "father": "ch-nobody" }""", "does not exist")]
    [InlineData("""{ "id": "ch-a", "father": "ch-b" }, { "id": "ch-b", "father": "ch-a" }""", "own ancestor")]
    [InlineData("""{ "id": "ch-a", "born": 1050, "died": 1040 }""", "dies before being born")]
    [InlineData("""{ "id": "ch-a" }, { "id": "ch-a" }""", "same ID")]
    [InlineData("""{ "id": "ch-a", "born": "long ago" }""", "born")]
    [InlineData("""{ "id": "" }""", "must not be empty")]
    public void A_broken_family_gives_a_clear_message(string characters, string expected)
    {
        string text = Triangle("\"characters\": [ " + characters + " ],");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void A_marriage_needs_two_existing_spouses()
    {
        string oneSpouse = Triangle("""
            "characters": [ { "id": "ch-a" } ],
            "marriages": [ { "id": "mg-1", "spouses": ["ch-a"] } ],
            """);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(oneSpouse));
        Assert.Contains(error.Problems, problem => problem.Contains("exactly two", StringComparison.Ordinal));

        string missing = Triangle("""
            "characters": [ { "id": "ch-a" } ],
            "marriages": [ { "id": "mg-1", "spouses": ["ch-a", "ch-b"] } ],
            """);
        error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(missing));
        Assert.Contains(error.Problems, problem => problem.Contains("does not exist", StringComparison.Ordinal));

        // A marriage without an ID is refused, never silently dropped.
        string noId = Triangle("""
            "characters": [ { "id": "ch-a" }, { "id": "ch-b" } ],
            "marriages": [ { "id": "", "spouses": ["ch-a", "ch-b"] } ],
            """);
        error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(noId));
        Assert.Contains(error.Problems, problem => problem.Contains("marriages[0].id: must not be empty", StringComparison.Ordinal));
    }
}
