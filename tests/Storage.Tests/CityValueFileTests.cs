// CityValueFileTests.cs
//
// WHAT: the values of cities in map files (format 1.7, step 10c): a city's
// "values" and "history" are read and saved back the same, written like a
// province's; a city without values gets no new field; and city values
// left behind by an older app (naming a deleted attribute, choice or date)
// are left out instead of locking the map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class CityValueFileTests
{
    private const string Top = """
        "attributes": [
          { "id": "at-culture", "name": "Culture", "kind": "category",
            "choices": [ { "id": "ch-breton", "name": "Breton", "colour": "#3a7bd5" },
                         { "id": "ch-norman", "name": "Normand", "colour": "#d5533a" } ] },
          { "id": "at-pop", "name": "Population", "kind": "number",
            "low": 0, "high": 1000, "lowColour": "#ffffff", "highColour": "#1b5e20" },
          { "id": "at-family", "name": "Geography", "kind": "groups",
            "levels": [ { "id": "lv-realm", "name": "Realm" } ],
            "groups": [ { "id": "gr-realm", "name": "The Crown", "level": "lv-realm", "colour": "#888888" } ] }
        ],
        "dates": [ { "id": "dt-1066", "label": "Year 1066", "order": 1066 } ],
        """;

    // The triangle file with attributes, a date and one city whose fields are "cityFields".
    private static string Triangle(string cityFields)
    {
        string cities = "\"cities\": [ { \"id\": \"ct-kemper\", \"name\": \"Kemper\", \"x\": 2, \"y\": 3" + cityFields + " } ],\n";
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.7\",\n" + Top + cities);
    }

    [Fact]
    public void City_values_and_history_are_read_and_saved_back_the_same()
    {
        string fields = ", \"values\": { \"at-culture\": \"ch-breton\", \"at-pop\": 640 },"
            + " \"history\": { \"at-culture\": [ { \"date\": \"dt-1066\", \"value\": \"ch-norman\" } ] }";
        Map map = MapJsonReader.Read(Triangle(fields));

        Assert.Equal(AttributeValue.FromChoice("ch-breton"), map.Attributes.ValueOf("at-culture", "ct-kemper"));
        Assert.Equal(640, map.Attributes.ValueOf("at-pop", "ct-kemper")!.Number);
        Assert.Equal(AttributeValue.FromChoice("ch-norman"), map.Time.StateAt("dt-1066").ValueOf("at-culture", "ct-kemper"));
        // Known fields: not kept a second time as fields from a newer app.
        Assert.Equal(0, map.Features.FindCity("ct-kemper")!.Extras.Count);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"formatVersion\": \"1.7\"", saved);
        int city = saved.IndexOf("\"ct-kemper\"", StringComparison.Ordinal);
        Assert.True(saved.IndexOf("\"ch-norman\"", city, StringComparison.Ordinal) > city); // the history is inside the city
        Assert.Equal(1, Count(saved, "\"values\""));
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_city_without_values_gets_no_new_field()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(Triangle("")));
        Assert.DoesNotContain("\"values\"", saved);
        Assert.DoesNotContain("\"history\"", saved);
    }

    [Theory]
    [InlineData(", \"values\": { \"at-gone\": 3 }")]
    [InlineData(", \"values\": { \"at-culture\": \"ch-gone\" }")]
    [InlineData(", \"values\": { \"at-pop\": \"many\" }")]
    [InlineData(", \"history\": { \"at-culture\": [ { \"date\": \"dt-gone\", \"value\": \"ch-breton\" } ] }")]
    [InlineData(", \"history\": { \"at-gone\": [ { \"date\": \"dt-1066\", \"value\": 1 } ] }")]
    [InlineData(", \"values\": { \"at-family\": \"gr-realm\" }")]
    public void City_values_left_behind_by_an_older_app_do_not_lock_the_map(string fields)
    {
        // A 1.6 app keeps a city's values as unknown fields; its user may
        // then delete the attribute, choice or date they name.
        Map map = MapJsonReader.Read(Triangle(fields));

        Assert.Null(map.Attributes.ValueOf("at-culture", "ct-kemper"));
        Assert.Null(map.Attributes.ValueOf("at-pop", "ct-kemper"));
        Assert.Null(map.Time.StateAt("dt-1066").ValueOf("at-culture", "ct-kemper"));
        Assert.Null(map.Attributes.ValueOf("at-family", "ct-kemper")); // only provinces are placed in groups
    }

    [Fact]
    public void Values_set_in_the_editor_are_saved_and_values_of_a_deleted_city_are_not()
    {
        MapEditor editor = new MapEditor(MapJsonReader.Read(Triangle("")));
        City brest = new City("ct-brest", "Brest", new Position(1, 1));
        Assert.True(editor.Execute(new AddCityCommand(brest)).WasDone);
        Assert.True(editor.Execute(new SetCityValueCommand("at-pop", new[] { "ct-kemper", "ct-brest" }, AttributeValue.FromNumber(5), editor.Features)).WasDone);
        Assert.True(editor.Execute(new DeleteCityCommand("ct-brest")).WasDone);

        Map reopened = MapJsonReader.Read(MapJsonWriter.Write(editor.ToDocument()));
        Assert.Equal(5, reopened.Attributes.ValueOf("at-pop", "ct-kemper")!.Number);
        Assert.Null(reopened.Attributes.ValueOf("at-pop", "ct-brest"));
    }

    private static int Count(string text, string part)
    {
        int count = 0;
        int at = text.IndexOf(part, StringComparison.Ordinal);
        while (at >= 0)
        {
            count++;
            at = text.IndexOf(part, at + 1, StringComparison.Ordinal);
        }

        return count;
    }
}
