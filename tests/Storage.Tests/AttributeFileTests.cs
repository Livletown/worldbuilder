// AttributeFileTests.cs
//
// WHAT: attributes in map files (format 1.2, step 7): every kind is saved
// and read back the same; a map without attributes gets no "attributes"
// field; attributes and fields made by a newer app are kept unchanged; and
// each kind of mistake in a file gives a clear message.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class AttributeFileTests
{
    private const string AllKinds = """
        "attributes": [
          { "id": "at-culture", "name": "Culture", "kind": "category",
            "choices": [ { "id": "ch-breton", "name": "Breton", "colour": "#3a7bd5" },
                         { "id": "ch-norman", "name": "Normand", "colour": "#D5533A" } ] },
          { "id": "at-pop", "name": "Population", "kind": "number",
            "low": 0, "high": 1000, "lowColour": "#ffffff", "highColour": "#1b5e20" },
          { "id": "at-notes", "name": "Notes", "kind": "text" },
          { "id": "at-coast", "name": "Coastal", "kind": "yesNo", "yesColour": "#3c8d4f", "noColour": "#c9cfd6" }
        ],
        """;

    private const string AllValues = """
        "values": { "at-culture": "ch-norman", "at-pop": 12.5, "at-notes": "Été 1066", "at-coast": false },
        """;

    // The triangle file with attributes and the triangle's values.
    private static string Triangle(string attributes, string values)
    {
        return MinimalFiles.Triangle
            .Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.2\",\n" + attributes)
            .Replace("\"name\": \"Triangle\",", "\"name\": \"Triangle\",\n" + values);
    }

    [Fact]
    public void Every_kind_is_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(AllKinds, AllValues));
        AttributeBook book = map.Attributes;
        Assert.Equal(4, book.Attributes.Count);
        Assert.Equal(new MapColour(0xD5, 0x53, 0x3A), book.Find("at-culture")!.FindChoice("ch-norman")!.Colour);
        Assert.Equal(AttributeValue.FromChoice("ch-norman"), book.ValueOf("at-culture", "pv-1"));
        Assert.Equal(12.5, book.ValueOf("at-pop", "pv-1")!.Number);
        Assert.Equal("Été 1066", book.ValueOf("at-notes", "pv-1")!.Text);
        Assert.False(book.ValueOf("at-coast", "pv-1")!.Yes);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"formatVersion\": \"1.22\"", saved);
        Assert.Contains("\"colour\": \"#d5533a\"", saved); // colours are written in lower case
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
        Assert.True(saved.IndexOf("\"attributes\"", StringComparison.Ordinal) < saved.IndexOf("\"points\"", StringComparison.Ordinal));
    }

    [Fact]
    public void A_map_without_attributes_has_no_attributes_or_values_fields()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle));
        Assert.DoesNotContain("\"attributes\"", saved);
        Assert.DoesNotContain("\"values\"", saved);
    }

    [Fact]
    public void Attributes_and_fields_from_a_newer_app_are_kept_unchanged()
    {
        string newer = """
            "attributes": [
              { "id": "at-owner", "name": "Owner", "kind": "link", "target": "realm" },
              { "id": "at-culture", "name": "Culture", "kind": "category", "parent": "at-x",
                "choices": [ { "id": "ch-a", "name": "A", "colour": "#000000", "icon": "star" } ] }
            ],
            """;
        string values = """
            "values": { "at-owner": { "realm": "rl-1" }, "at-culture": "ch-a" },
            """;
        Map map = MapJsonReader.Read(Triangle(newer, values));
        AttributeDefinition owner = map.Attributes.Find("at-owner")!;
        Assert.Equal(AttributeKind.FromNewerApp, owner.Kind);
        Assert.Equal(AttributeKind.FromNewerApp, map.Attributes.ValueOf("at-owner", "pv-1")!.Kind);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("{\"id\":\"at-owner\",\"name\":\"Owner\",\"kind\":\"link\",\"target\":\"realm\"}", saved);
        Assert.Contains("\"at-owner\": {\"realm\":\"rl-1\"}", saved);
        Assert.Contains("\"parent\": \"at-x\"", saved);
        Assert.Contains("\"icon\": \"star\"", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Theory]
    [InlineData("\"colour\": \"#3a7bd5\"", "\"colour\": \"blue\"", "attributes[0].choices[0].colour: 'blue' is not a colour")]
    [InlineData("\"low\": 0, \"high\": 1000", "\"low\": 1000, \"high\": 1000", "attributes[1]: \"high\" must be above \"low\"")]
    [InlineData("\"kind\": \"text\"", "\"kind\": \"text\", \"choices\": []", "attributes[2].choices: not allowed in a \"text\" attribute")]
    [InlineData("\"yesColour\": \"#3c8d4f\", ", "", "attributes[3].yesColour: is missing")]
    [InlineData("\"id\": \"ch-norman\"", "\"id\": \"ch-breton\"", "is used by an earlier choice")]
    [InlineData("\"id\": \"at-notes\"", "\"id\": \"at-culture\"", "is used by an earlier attribute")]
    [InlineData("\"id\": \"ch-breton\"", "\"id\": \"pt-a\"", "points[0] ('pt-a'): the ID is already used by attributes[0] ('at-culture'), choices[0]")]
    [InlineData("\"at-culture\": \"ch-norman\"", "\"at-culture\": \"ch-nobody\"", "provinces[0].values.at-culture: must be the ID of one of the choices")]
    [InlineData("\"at-pop\": 12.5", "\"at-pop\": \"12.5\"", "provinces[0].values.at-pop: must be a number")]
    [InlineData("\"at-coast\": false", "\"at-coast\": \"no\"", "provinces[0].values.at-coast: must be true or false")]
    [InlineData("\"at-notes\": \"Été 1066\"", "\"at-notes\": 1066", "provinces[0].values.at-notes: must be text")]
    [InlineData("\"at-pop\": 12.5", "\"at-nobody\": 12.5", "provinces[0].values.at-nobody: no attribute has the ID")]
    public void Each_mistake_gives_a_clear_message(string correct, string wrong, string expectedStart)
    {
        string text = Triangle(AllKinds, AllValues);
        Assert.Contains(correct, text);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text.Replace(correct, wrong)));
        Assert.Contains(error.Problems, problem => problem.Contains(expectedStart, StringComparison.Ordinal));
    }

    [Fact]
    public void Attributes_must_be_a_list_and_values_an_object()
    {
        string notAList = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.2\", \"attributes\": {},");
        Assert.Throws<MapFileException>(() => MapJsonReader.Read(notAList));
        string notAnObject = Triangle(AllKinds, "\"values\": [],");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(notAnObject));
        Assert.Contains(error.Problems, problem => problem.StartsWith("provinces[0].values", StringComparison.Ordinal));
    }
}
