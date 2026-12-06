// CharacterAttributeFileTests.cs
//
// WHAT: character attributes in map files (format 1.16): the
// "characterAttributes" list and each character's "values" are read and
// saved back the same; nothing is written for a map without them; fields
// from a newer app (on an attribute, a value) and an attribute of a newer
// kind with its values are kept; a group family or states kind, a value of
// no attribute, a value that does not fit and two values with the same
// start are refused with a clear message.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class CharacterAttributeFileTests
{
    private const string People = """
        "characterAttributes": [
          { "id": "at-faith", "name": "Faith", "kind": "category", "tags": ["religion"], "icon": "cross",
            "choices": [ { "id": "cf-pagan", "name": "Pagan", "colour": "#8d6e63" }, { "id": "cf-sun", "name": "Sun Church", "colour": "#fbc02d" } ] },
          { "id": "at-prestige", "name": "Prestige", "kind": "number", "low": 0, "high": 100, "lowColour": "#ffffff", "highColour": "#000000" },
          { "id": "at-star", "name": "Star sign", "kind": "zodiac", "signs": 12 }
        ],
        "characters": [
          { "id": "ch-robert", "name": "Robert",
            "values": [ { "attribute": "at-faith", "value": "cf-pagan" },
                        { "attribute": "at-faith", "from": 1080, "value": "cf-sun", "source": "chronicle" },
                        { "attribute": "at-prestige", "from": -20.5, "value": 40 },
                        { "attribute": "at-star", "value": { "sign": "lion" } } ] }
        ],
        """;

    private static string Triangle(string body)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.16\",\n" + body);
    }

    [Fact]
    public void Attributes_and_values_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(People));
        CharacterBook book = map.Characters;
        Assert.Equal(3, book.CharacterAttributes.Count);
        Assert.Equal(AttributeKind.FromNewerApp, book.FindCharacterAttribute("at-star")!.Kind);
        Character robert = book.Find("ch-robert")!;
        Assert.Equal("cf-pagan", robert.ValueAt("at-faith", 1079)!.ChoiceId);
        Assert.Equal("cf-sun", robert.ValueAt("at-faith", 1080)!.ChoiceId);
        Assert.Equal(40, robert.ValueAt("at-prestige", -20.5)!.Number);
        Assert.Equal(new[] { "religion" }, book.FindCharacterAttribute("at-faith")!.Tags);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"icon\": \"cross\"", saved);          // a newer app's field on an attribute is kept
        Assert.Contains("\"source\": \"chronicle\"", saved);    // ... and on a value
        Assert.Contains("\"signs\":12", saved);                 // an attribute of a newer kind is kept whole
        Assert.Contains("\"lion\"", saved);                     // ... with its values
        Map again = MapJsonReader.Read(saved);
        Assert.Equal(saved, MapJsonWriter.Write(again));
    }

    [Fact]
    public void A_map_without_character_attributes_writes_no_list()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle));
        Assert.DoesNotContain("characterAttributes", saved);
        Assert.DoesNotContain("\"values\"", saved);
    }

    [Theory]
    [InlineData("""
        "characterAttributes": [ { "id": "at-g", "name": "Clans", "kind": "groups", "levels": [ { "id": "lv-1", "name": "Clan" } ], "groups": [] } ],
        """, "only category, number, text and yesNo")]
    [InlineData("""
        "characters": [ { "id": "ch-a", "values": [ { "attribute": "at-missing", "value": 1 } ] } ],
        """, "characters[0].values[0].attribute: 'at-missing' is not in \"characterAttributes\"")]
    [InlineData("""
        "characterAttributes": [ { "id": "at-y", "name": "Crowned", "kind": "yesNo", "yesColour": "#000000", "noColour": "#ffffff" } ],
        "characters": [ { "id": "ch-a", "values": [ { "attribute": "at-y", "value": "maybe" } ] } ],
        """, "characters[0].values[0].value")]
    [InlineData("""
        "characterAttributes": [ { "id": "at-t", "name": "Title", "kind": "text" } ],
        "characters": [ { "id": "ch-a", "name": "Anna", "values": [ { "attribute": "at-t", "from": 5, "value": "a" }, { "attribute": "at-t", "from": 5, "value": "b" } ] } ],
        """, "Anna has two values of 'Title' from 5")]
    [InlineData("""
        "characterAttributes": [ { "id": "at-t", "name": "Title", "kind": "text" } ],
        "characters": [ { "id": "ch-a", "values": [ { "attribute": "at-t" } ] } ],
        """, "value: is missing")]
    public void Broken_character_attributes_are_refused_with_a_clear_message(string body, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(body)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }
}
