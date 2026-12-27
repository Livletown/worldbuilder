// StateFileTests.cs
//
// WHAT: States attributes in map files (format 1.12): kinds of link,
// states, links and dated link changes are read and saved back the same;
// fields from a newer app are kept; broken states (a link to a missing
// state, a circle at the start, a value that is no state)
// give clear messages; a circle at one date only is cut; a link change at a date that an older app deleted
// is dropped instead of refusing the map. Format 1.33: how a kind of link
// colours and names lower states, and what an older or newer app wrote there.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class StateFileTests
{
    private const string States = """
        "attributes": [
          { "id": "at-st", "name": "States", "kind": "states",
            "linkKinds": [ { "id": "lk-sub", "name": "Substate", "drawnInUpperColour": true },
                           { "id": "lk-vas", "name": "Vassal", "drawnInUpperColour": false, "oath": "fealty" } ],
            "states": [ { "id": "st-france", "name": "France", "colour": "#1565c0", "motto": "Montjoie" },
                        { "id": "st-burgundy", "name": "Burgundy", "colour": "#c62828", "upper": "st-france", "link": "lk-vas",
                          "linkChanges": [ { "date": "dt-1477", "upper": "st-france", "link": "lk-sub" } ] },
                        { "id": "st-savoy", "name": "Savoy", "colour": "#2e7d32" } ] }
        ],
        "dates": [ { "id": "dt-1477", "label": "Year 1477", "order": 1477 }, { "id": "dt-1600", "label": "Year 1600", "order": 1600 } ],
        """;

    private const string InBurgundy = """
        "values": { "at-st": "st-burgundy" },
        """;

    private static string Triangle(string attributes, string values)
    {
        return MinimalFiles.Triangle
            .Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.12\",\n" + attributes)
            .Replace("\"name\": \"Triangle\",", "\"name\": \"Triangle\",\n" + values);
    }

    [Fact]
    public void States_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(States, InBurgundy));
        AttributeDefinition states = map.Attributes.Find("at-st")!;
        Assert.Equal(AttributeKind.States, states.Kind);
        Assert.Equal(2, states.LinkKinds.Count);
        Assert.False(states.FindLinkKind("lk-vas")!.DrawnInUpperColour);
        Assert.Equal("st-france", states.FindState("st-burgundy")!.UpperId);
        Assert.Equal("lk-vas", states.FindState("st-burgundy")!.KindId);
        Assert.Equal(AttributeValue.FromState("st-burgundy"), map.Attributes.ValueOf("at-st", "pv-1"));
        Assert.Equal("lk-sub", map.Time.StateAt("dt-1600").Find("at-st")!.FindState("st-burgundy")!.KindId);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"kind\": \"states\"", saved);
        Assert.Contains("\"oath\": \"fealty\"", saved);   // a newer app's field on a kind is kept
        Assert.Contains("\"motto\": \"Montjoie\"", saved); // ... and on a state
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_title_and_a_written_long_name_are_read_and_saved_back()
    {
        Map map = MapJsonReader.Read(Triangle(States.Replace("\"name\": \"France\"", "\"name\": \"France\", \"title\": \"Kingdom of\", \"longName\": \"La France\""), InBurgundy));
        PoliticalState france = map.Attributes.Find("at-st")!.FindState("st-france")!;
        Assert.Equal(("France", "Kingdom of", "La France"), (france.Name, france.Title, france.WrittenLongName));

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"title\": \"Kingdom of\"", saved);
        Assert.Contains("\"longName\": \"La France\"", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));

        // A state without them is saved as before format 1.34.
        string plain = MapJsonWriter.Write(MapJsonReader.Read(Triangle(States, InBurgundy)));
        Assert.DoesNotContain("\"title\"", plain);
        Assert.DoesNotContain("\"longName\"", plain);
    }

    [Theory]
    [InlineData("false", "", LinkColouring.OwnColour, "")]
    [InlineData("false", ", \"lowerColour\": \"stripes\"", LinkColouring.OwnColourStriped, "\"lowerColour\": \"stripes\"")]
    [InlineData("false", ", \"lowerColour\": \"shade\"", LinkColouring.UpperShade, "\"lowerColour\": \"shade\"")]
    [InlineData("false", ", \"lowerColour\": \"dots\"", LinkColouring.OwnColour, "\"lowerColour\": \"dots\"")]  // a newer app's word is kept
    [InlineData("true", ", \"lowerColour\": \"shade\"", LinkColouring.UpperColour, "")]  // ticked later in an older app
    public void The_colours_of_a_kind_of_link_are_read_and_saved_back(string drawn, string field, LinkColouring expected, string savedField)
    {
        Map map = MapJsonReader.Read(Triangle(States.Replace("\"drawnInUpperColour\": false", "\"drawnInUpperColour\": " + drawn + field), InBurgundy));
        LinkKind vassal = map.Attributes.Find("at-st")!.FindLinkKind("lk-vas")!;
        Assert.Equal(expected, vassal.Colouring);
        Assert.False(vassal.NamedWithUpper);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"oath\": \"fealty\"", saved);
        Assert.DoesNotContain("namedWithUpper", saved);
        if (savedField.Length > 0)
        {
            Assert.Contains(savedField, saved);
        }
        else
        {
            Assert.DoesNotContain("lowerColour", saved);
        }

        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void Another_colour_chosen_here_replaces_a_newer_apps_word_and_the_name_switch_is_saved()
    {
        Map map = MapJsonReader.Read(Triangle(States.Replace("\"drawnInUpperColour\": false", "\"drawnInUpperColour\": false, \"lowerColour\": \"dots\""), InBurgundy));
        AttributeDefinition states = map.Attributes.Find("at-st")!;
        LinkKind old = states.FindLinkKind("lk-vas")!;
        LinkKind striped = new LinkKind(old.Id, old.Name, LinkColouring.OwnColourStriped, true, old.Extras);
        AttributeDefinition changed = states.WithStates(new[] { states.LinkKinds[0], striped }, states.States);
        MapEditor editor = new MapEditor(map);
        Assert.True(editor.Execute(new ChangeAttributeCommand(changed)).WasDone);

        string saved = MapJsonWriter.Write(editor.ToDocument());
        Assert.DoesNotContain("dots", saved);
        LinkKind again = MapJsonReader.Read(saved).Attributes.Find("at-st")!.FindLinkKind("lk-vas")!;
        Assert.Equal(LinkColouring.OwnColourStriped, again.Colouring);
        Assert.True(again.NamedWithUpper);
    }

    [Theory]
    [InlineData("\"upper\": \"st-france\", \"link\": \"lk-vas\"", "\"upper\": \"st-gone\", \"link\": \"lk-vas\"", "lies under itself or under a state that does not exist")]
    [InlineData("\"upper\": \"st-france\", \"link\": \"lk-vas\"", "\"upper\": \"st-france\"", "a link without an upper state or without a kind")]
    [InlineData("\"link\": \"lk-vas\",", "\"link\": \"lk-gone\",", "a kind of link that does not exist")]
    [InlineData("{ \"id\": \"st-france\", \"name\": \"France\",", "{ \"id\": \"st-france\", \"name\": \"France\", \"upper\": \"st-burgundy\", \"link\": \"lk-sub\",", "go round in a circle")]
    [InlineData("\"at-st\": \"st-burgundy\"", "\"at-st\": \"st-nowhere\"", "provinces[0].values.at-st: must be the ID of one of the states")]
    [InlineData("\"kind\": \"states\",", "\"kind\": \"states\", \"levels\": [],", "attributes[0].levels: not allowed in a \"states\" attribute")]
    [InlineData("\"drawnInUpperColour\": true", "\"drawnInUpperColour\": \"yes\"", "attributes[0].linkKinds[0].drawnInUpperColour")]
    public void Each_mistake_gives_a_clear_message(string correct, string wrong, string expected)
    {
        string text = Triangle(States, InBurgundy);
        Assert.Contains(correct, text);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text.Replace(correct, wrong)));
        Assert.Contains(error.Problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void A_circle_at_one_date_only_is_cut_so_the_map_still_opens()
    {
        // From 1600, France lies under Burgundy, which lies under France
        // (only a file edited by hand can hold that): one of the two is
        // made independent from 1600 instead of refusing the whole map.
        string text = Triangle(States, InBurgundy).Replace("\"name\": \"France\", \"colour\": \"#1565c0\",",
            "\"name\": \"France\", \"colour\": \"#1565c0\", \"linkChanges\": [ { \"date\": \"dt-1600\", \"upper\": \"st-burgundy\", \"link\": \"lk-sub\" } ],");
        Map map = MapJsonReader.Read(text);
        AttributeDefinition at1600 = map.Time.StateAt("dt-1600").Find("at-st")!;
        bool franceFree = at1600.FindState("st-france")!.UpperId == null;
        bool burgundyFree = at1600.FindState("st-burgundy")!.UpperId == null;
        Assert.True(franceFree || burgundyFree);
        Assert.Equal("st-france", map.Time.StateAt("dt-1477").Find("at-st")!.FindState("st-burgundy")!.UpperId);
    }

    [Fact]
    public void A_link_change_at_a_deleted_date_is_dropped()
    {
        // An app of format 1.11 keeps "states" raw, but may delete the date 1477.
        string text = Triangle(States, InBurgundy).Replace("{ \"id\": \"dt-1477\", \"label\": \"Year 1477\", \"order\": 1477 }, ", "");
        Map map = MapJsonReader.Read(text);
        Assert.Empty(map.Attributes.Find("at-st")!.FindState("st-burgundy")!.LinkChanges);
    }

    [Fact]
    public void State_IDs_must_be_unique_in_the_whole_file()
    {
        string text = Triangle(States, InBurgundy).Replace("st-savoy", "pt-a");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, problem => problem.Contains("the ID is already used by attributes[0] ('at-st'), states[2]", StringComparison.Ordinal));
    }
}
