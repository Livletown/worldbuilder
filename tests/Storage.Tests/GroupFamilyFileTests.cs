// GroupFamilyFileTests.cs
//
// WHAT: group families in map files (format 1.3, step 7 part B): levels,
// groups and the provinces' own groups are saved and read back the same;
// fields from a newer app are kept; and broken families (a parent on the
// wrong level, a missing level, a value that is no group) give clear messages.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class GroupFamilyFileTests
{
    private const string Geography = """
        "attributes": [
          { "id": "at-geo", "name": "Geography", "kind": "groups",
            "levels": [ { "id": "lv-area", "name": "Area" }, { "id": "lv-region", "name": "Region", "plural": "Regions" } ],
            "groups": [ { "id": "gr-leon", "name": "Léon", "colour": "#C62828", "level": "lv-area", "parent": "gr-brittany" },
                        { "id": "gr-brittany", "name": "Brittany", "colour": "#1565c0", "level": "lv-region", "motto": "Kentoc'h mervel" } ] }
        ],
        """;

    private const string InLeon = """
        "values": { "at-geo": "gr-leon" },
        """;

    private static string Triangle(string attributes, string values)
    {
        return MinimalFiles.Triangle
            .Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.3\",\n" + attributes)
            .Replace("\"name\": \"Triangle\",", "\"name\": \"Triangle\",\n" + values);
    }

    [Fact]
    public void A_family_is_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Geography, InLeon));
        AttributeDefinition family = map.Attributes.Find("at-geo")!;
        Assert.Equal(AttributeKind.Groups, family.Kind);
        Assert.Equal(new[] { "Area", "Region" }, new[] { family.Levels[0].Name, family.Levels[1].Name });
        Assert.Equal("gr-brittany", family.FindGroup("gr-leon")!.ParentId);
        Assert.Null(family.FindGroup("gr-brittany")!.ParentId);
        Assert.Equal(AttributeValue.FromGroup("gr-leon"), map.Attributes.ValueOf("at-geo", "pv-1"));
        Assert.Equal("Brittany", AttributeColours.Describe(family, map.Attributes.ValueOf("at-geo", "pv-1"), "lv-region"));

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"kind\": \"groups\"", saved);
        Assert.Contains("\"plural\": \"Regions\"", saved); // a newer app's field on a level is kept
        Assert.Contains("\"motto\": \"Kentoc'h mervel\"", saved); // ... and on a group
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Theory]
    [InlineData("\"parent\": \"gr-brittany\"", "\"parent\": \"gr-leon\"", "attributes[0]: The group 'Léon' must lie in a group of the level just above its own.")]
    [InlineData("\"level\": \"lv-area\"", "\"level\": \"lv-empire\"", "attributes[0]: The group 'Léon' is on a level that does not exist.")]
    [InlineData("\"colour\": \"#C62828\"", "\"colour\": \"red\"", "attributes[0].groups[0].colour: 'red' is not a colour")]
    [InlineData("\"level\": \"lv-area\", ", "", "attributes[0].groups[0].level: is missing")]
    [InlineData("\"id\": \"gr-brittany\"", "\"id\": \"gr-leon\"", "Two groups share the ID 'gr-leon'")]
    [InlineData("\"at-geo\": \"gr-leon\"", "\"at-geo\": \"gr-nowhere\"", "provinces[0].values.at-geo: must be the ID of one of the groups")]
    [InlineData("\"kind\": \"groups\",", "\"kind\": \"groups\", \"choices\": [],", "attributes[0].choices: not allowed in a \"groups\" attribute")]
    public void Each_mistake_gives_a_clear_message(string correct, string wrong, string expected)
    {
        string text = Triangle(Geography, InLeon);
        Assert.Contains(correct, text);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text.Replace(correct, wrong)));
        Assert.Contains(error.Problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void Group_IDs_must_be_unique_in_the_whole_file()
    {
        string text = Triangle(Geography, InLeon).Replace("gr-leon", "pt-a");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains("points[0] ('pt-a'): the ID is already used by attributes[0] ('at-geo'), groups[0]", error.Problems[0]);
    }

    [Fact]
    public void A_family_without_levels_is_refused()
    {
        string text = Triangle(Geography, "").Replace(
            "[ { \"id\": \"lv-area\", \"name\": \"Area\" }, { \"id\": \"lv-region\", \"name\": \"Region\", \"plural\": \"Regions\" } ]", "[]");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, problem => problem.Contains("needs at least one level", StringComparison.Ordinal));
    }

    // 0.18.0 (format 1.9): stars and "last used" are saved, and written only when set.
    [Fact]
    public void Favourite_and_last_used_are_saved_and_read_back()
    {
        string text = Triangle(Geography, InLeon).Replace("\"parent\": \"gr-brittany\"", "\"parent\": \"gr-brittany\", \"favourite\": true, \"lastUsed\": 7");
        Map map = MapJsonReader.Read(text);
        AttributeDefinition family = map.Attributes.Find("at-geo")!;
        Assert.True(family.FindGroup("gr-leon")!.Favourite);
        Assert.Equal(7, family.FindGroup("gr-leon")!.LastUsed);
        Assert.False(family.FindGroup("gr-brittany")!.Favourite);
        Assert.Equal(0, family.FindGroup("gr-brittany")!.LastUsed);
        Assert.Equal(8, family.NextLastUsed());

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"favourite\": true", saved);
        Assert.Contains("\"lastUsed\": 7", saved);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(saved, "favourite"));  // not written for Brittany
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Theory]
    [InlineData("\"lastUsed\": -1", "lastUsed: must be 0 or more")]
    [InlineData("\"lastUsed\": 1.5", "lastUsed: must be a whole number")]
    [InlineData("\"favourite\": \"yes\"", "favourite: must be true or false")]
    public void A_wrong_favourite_or_last_used_gives_a_clear_message(string field, string expected)
    {
        string text = Triangle(Geography, InLeon).Replace("\"parent\": \"gr-brittany\"", "\"parent\": \"gr-brittany\", " + field);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    // Format 1.11: an overlapping family, other parents, tags and hidden are
    // saved (only when set) and read back.
    [Fact]
    public void Overlap_tags_and_hidden_are_saved_and_read_back()
    {
        string text = Triangle(Geography, InLeon)
            .Replace("\"kind\": \"groups\",", "\"kind\": \"groups\", \"overlapping\": true, \"tags\": [\"places\"],")
            .Replace("\"parent\": \"gr-brittany\"", "\"parent\": \"gr-brittany\", \"otherParents\": [\"gr-armorica\"], \"tags\": [\"coast\"], \"hidden\": true")
            .Replace("\"motto\": \"Kentoc'h mervel\" }", "\"motto\": \"Kentoc'h mervel\" },\n { \"id\": \"gr-armorica\", \"name\": \"Armorica\", \"colour\": \"#2e7d32\", \"level\": \"lv-region\" }");
        Map map = MapJsonReader.Read(text);
        AttributeDefinition family = map.Attributes.Find("at-geo")!;
        Assert.True(family.GroupsMayOverlap);
        Assert.Equal(new[] { "places" }, family.Tags);
        ProvinceGroup leon = family.FindGroup("gr-leon")!;
        Assert.Equal(new[] { "gr-armorica" }, leon.OtherParentIds);
        Assert.Equal(new[] { "coast" }, leon.Tags);
        Assert.True(leon.Hidden);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"otherParents\": [", saved);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(saved, "\"hidden\""));  // only Léon
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    // A 1.10 app keeps "otherParents" untouched, even after removing that
    // group: the link is dropped on reading, the map still opens.
    [Fact]
    public void A_link_to_a_group_that_no_longer_exists_is_dropped_not_refused()
    {
        string text = Triangle(Geography, InLeon)
            .Replace("\"kind\": \"groups\",", "\"kind\": \"groups\", \"overlapping\": true,")
            .Replace("\"parent\": \"gr-brittany\"", "\"parent\": \"gr-brittany\", \"otherParents\": [\"gr-gone\", \"gr-brittany\"]");
        Map map = MapJsonReader.Read(text);
        Assert.Empty(map.Attributes.Find("at-geo")!.FindGroup("gr-leon")!.OtherParentIds);
    }

    [Fact]
    public void Other_parents_without_the_switch_are_refused()
    {
        string text = Triangle(Geography, InLeon)
            .Replace("\"parent\": \"gr-brittany\"", "\"parent\": \"gr-brittany\", \"otherParents\": [\"gr-brittany\"]");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, problem => problem.Contains("does not allow overlaps", StringComparison.Ordinal));
    }

    // Format 1.11: dated moves of a group ("parentChanges") are saved and
    // read back; a change at a date that is gone, or naming a group that
    // is gone (both possible after a 1.10 app edits the file), is fitted
    // instead of refusing the map.
    [Fact]
    public void Dated_moves_are_saved_read_back_and_forgiven_when_broken()
    {
        string text = Triangle(Geography, InLeon)
            .Replace("\"attributes\": [", "\"dates\": [ { \"id\": \"dt-1204\", \"label\": \"Year 1204\", \"order\": 1204 } ],\n\"attributes\": [")
            .Replace("\"parent\": \"gr-brittany\"", "\"parent\": \"gr-brittany\", \"parentChanges\": [ { \"date\": \"dt-1204\", \"parent\": \"gr-normandy\", \"note\": \"kept\" }, { \"date\": \"dt-gone\" } ]")
            .Replace("\"motto\": \"Kentoc'h mervel\" }", "\"motto\": \"Kentoc'h mervel\" },\n { \"id\": \"gr-normandy\", \"name\": \"Normandy\", \"colour\": \"#2e7d32\", \"level\": \"lv-region\" }");
        Map map = MapJsonReader.Read(text);
        ProvinceGroup leon = map.Attributes.Find("at-geo")!.FindGroup("gr-leon")!;
        Assert.Single(leon.ParentChanges);  // the change at a date that is gone was dropped
        Assert.Equal("gr-normandy", leon.ParentChanges[0].ParentId);
        Assert.Equal("gr-normandy", map.Time.StateAt("dt-1204").Find("at-geo")!.GroupAtLevel("gr-leon", "lv-region")!.Id);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"parentChanges\": [", saved);
        Assert.Contains("\"note\": \"kept\"", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));

        // Normandy removed by an older app: the move now goes to no larger group.
        string withoutNormandy = text.Replace("{ \"id\": \"gr-normandy\", \"name\": \"Normandy\", \"colour\": \"#2e7d32\", \"level\": \"lv-region\" }", "")
            .Replace("\"motto\": \"Kentoc'h mervel\" },", "\"motto\": \"Kentoc'h mervel\" }");
        ProvinceGroup forgiven = MapJsonReader.Read(withoutNormandy).Attributes.Find("at-geo")!.FindGroup("gr-leon")!;
        Assert.Null(forgiven.ParentChanges[0].ParentId);
    }
}
