// StateAttributeFileTests.cs
//
// WHAT: state attributes in map files (format 1.18): the "stateAttributes"
// and "stateValues" lists are read and saved back the same; nothing is
// written for a map without them; fields from a newer app (on an
// attribute, a value), an attribute of a newer kind with its values, and a
// value of a state that does not exist are kept; a group family or states
// kind, a value of no attribute, a value that does not fit, a value without
// a state and two values with the same state and start are refused with a
// clear message.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class StateAttributeFileTests
{
    private const string Laws = """
        "stateAttributes": [
          { "id": "at-system", "name": "Political system", "kind": "category", "tags": ["laws"], "icon": "crown",
            "choices": [ { "id": "cs-monarchy", "name": "Monarchy", "colour": "#8e24aa" }, { "id": "cs-republic", "name": "Republic", "colour": "#43a047" } ] },
          { "id": "at-levy", "name": "Levy", "kind": "number", "low": 0, "high": 1000, "lowColour": "#ffffff", "highColour": "#000000" },
          { "id": "at-seal", "name": "Seal", "kind": "heraldry", "tinctures": 7 }
        ],
        "stateValues": [
          { "state": "st-runios", "attribute": "at-system", "value": "cs-monarchy" },
          { "state": "st-runios", "attribute": "at-system", "from": 1300, "value": "cs-republic", "source": "chronicle" },
          { "state": "st-runios", "attribute": "at-levy", "from": -20.5, "value": 400 },
          { "state": "st-gone", "attribute": "at-seal", "value": { "field": "azure" } }
        ],
        """;

    private static string Triangle(string body)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.18\",\n" + body);
    }

    [Fact]
    public void Attributes_and_values_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Laws));
        CharacterBook book = map.Characters;
        Assert.Equal(3, book.StateAttributes.Count);
        Assert.Equal(4, book.StateValues.Count);
        Assert.Equal(AttributeKind.FromNewerApp, book.FindStateAttribute("at-seal")!.Kind);
        Assert.Equal("cs-monarchy", book.StateValueAt("st-runios", "at-system", 1299)!.ChoiceId);
        Assert.Equal("cs-republic", book.StateValueAt("st-runios", "at-system", 1300)!.ChoiceId);
        Assert.Equal(400, book.StateValueAt("st-runios", "at-levy", -20.5)!.Number);
        Assert.Equal(new[] { "laws" }, book.FindStateAttribute("at-system")!.Tags);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"formatVersion\": \"1.19\"", saved);
        Assert.Contains("\"icon\": \"crown\"", saved);         // a newer app's field on an attribute is kept
        Assert.Contains("\"source\": \"chronicle\"", saved);   // ... and on a value
        Assert.Contains("\"tinctures\":7", saved);             // an attribute of a newer kind is kept whole
        Assert.Contains("\"azure\"", saved);                   // ... with its values
        Assert.Contains("\"st-gone\"", saved);                 // a value of a missing state is kept
        Map again = MapJsonReader.Read(saved);
        Assert.Equal(saved, MapJsonWriter.Write(again));
    }

    [Fact]
    public void A_map_without_state_attributes_writes_no_list()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle));
        Assert.DoesNotContain("stateAttributes", saved);
        Assert.DoesNotContain("stateValues", saved);
    }

    [Theory]
    [InlineData("""
        "stateAttributes": [ { "id": "at-g", "name": "Clans", "kind": "groups", "levels": [ { "id": "lv-1", "name": "Clan" } ], "groups": [] } ],
        """, "only category, number, text and yesNo can describe states")]
    [InlineData("""
        "stateAttributes": [ { "id": "at-t", "name": "Motto", "kind": "text" }, { "id": "at-t", "name": "Motto again", "kind": "text" } ],
        """, "stateAttributes[1]: the ID 'at-t' is used by an")]
    [InlineData("""
        "stateValues": [ { "state": "st-a", "attribute": "at-missing", "value": 1 } ],
        """, "stateValues[0].attribute: 'at-missing' is not in \"stateAttributes\"")]
    [InlineData("""
        "stateAttributes": [ { "id": "at-y", "name": "Serfdom", "kind": "yesNo", "yesColour": "#000000", "noColour": "#ffffff" } ],
        "stateValues": [ { "state": "st-a", "attribute": "at-y", "value": "maybe" } ],
        """, "stateValues[0].value")]
    [InlineData("""
        "stateAttributes": [ { "id": "at-t", "name": "Motto", "kind": "text" } ],
        "stateValues": [ { "state": "st-a", "attribute": "at-t", "from": 5, "value": "a" }, { "state": "st-a", "attribute": "at-t", "from": 5, "value": "b" } ],
        """, "two values of 'Motto' from 5")]
    [InlineData("""
        "stateAttributes": [ { "id": "at-t", "name": "Motto", "kind": "text" } ],
        "stateValues": [ { "attribute": "at-t", "value": "a" } ],
        """, "stateValues[0].state: is missing")]
    [InlineData("""
        "stateAttributes": [ { "id": "at-t", "name": "Motto", "kind": "text" } ],
        "stateValues": [ { "state": "st-a", "attribute": "at-t" } ],
        """, "value: is missing")]
    public void Broken_state_attributes_are_refused_with_a_clear_message(string body, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(body)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }
}
