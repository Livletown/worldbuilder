// HistoryFileTests.cs
//
// WHAT: the history in map files (format 1.5, step 9): dates and each
// province's dated values are read and saved back the same (dates sorted
// by number, changes sorted by date); a map without history gets no new
// field; older files open unchanged; and each kind of mistake gives a
// clear message.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class HistoryFileTests
{
    private const string Culture = """
        "attributes": [
          { "id": "at-culture", "name": "Culture", "kind": "category",
            "choices": [ { "id": "ch-breton", "name": "Breton", "colour": "#3a7bd5" },
                         { "id": "ch-norman", "name": "Normand", "colour": "#d5533a" } ] },
          { "id": "at-pop", "name": "Population", "kind": "number",
            "low": 0, "high": 1000, "lowColour": "#ffffff", "highColour": "#1b5e20" }
        ],
        """;

    // Written out of order on purpose: the app sorts them by number.
    private const string Dates = """
        "dates": [
          { "id": "dt-1204", "label": "Year 1204", "order": 1204 },
          { "id": "dt-old", "label": "Before the Kings", "order": -250.5 },
          { "id": "dt-1066", "label": "Été 1066", "order": 1066, "weather": "rain" }
        ],
        """;

    private const string History = """
        "values": { "at-culture": "ch-breton" },
        "history": { "at-culture": [ { "date": "dt-1204", "value": null, "source": "Chronicle of Ash" },
                                     { "date": "dt-1066", "value": "ch-norman" } ],
                     "at-pop": [ { "date": "dt-old", "value": 12.5 } ] },
        """;

    // The triangle file with attributes, dates, and the triangle's values and history.
    private static string Triangle(string dates, string history)
    {
        return MinimalFiles.Triangle
            .Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.5\",\n" + Culture + dates)
            .Replace("\"name\": \"Triangle\",", "\"name\": \"Triangle\",\n" + history);
    }

    [Fact]
    public void Dates_and_dated_values_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Dates, History));

        Timeline timeline = map.Time.Timeline;
        Assert.Equal(new[] { "dt-old", "dt-1066", "dt-1204" }, new[] { timeline.Dates[0].Id, timeline.Dates[1].Id, timeline.Dates[2].Id });
        Assert.Equal(-250.5, timeline.Dates[0].Order);
        Assert.Equal(AttributeValue.FromChoice("ch-breton"), map.Time.StateAt("dt-old").ValueOf("at-culture", "pv-1"));
        Assert.Equal(AttributeValue.FromChoice("ch-norman"), map.Time.StateAt("dt-1066").ValueOf("at-culture", "pv-1"));
        Assert.Null(map.Time.StateAt("dt-1204").ValueOf("at-culture", "pv-1"));
        Assert.Equal(12.5, map.Time.StateAt("dt-1204").ValueOf("at-pop", "pv-1")!.Number);

        string saved = MapJsonWriter.Write(map);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
        Assert.Contains("\"weather\": \"rain\"", saved); // a newer app's field in a date is kept
        Assert.Contains("\"source\": \"Chronicle of Ash\"", saved); // and in a change
        Assert.True(saved.IndexOf("\"dt-old\"", StringComparison.Ordinal) < saved.IndexOf("\"dt-1066\"", StringComparison.Ordinal));
        Assert.True(saved.IndexOf("\"dates\"", StringComparison.Ordinal) < saved.IndexOf("\"points\"", StringComparison.Ordinal));
        // Inside the province, the changes are sorted by date: 1066 before 1204.
        int history = saved.IndexOf("\"history\"", StringComparison.Ordinal);
        Assert.True(saved.IndexOf("\"dt-1066\"", history, StringComparison.Ordinal) < saved.IndexOf("\"dt-1204\"", history, StringComparison.Ordinal));
        Assert.Contains("\"value\": null", saved);
    }

    [Fact]
    public void A_map_without_history_gets_no_new_field()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(Triangle("", "")));

        Assert.DoesNotContain("\"dates\"", saved);
        Assert.DoesNotContain("\"history\"", saved);
    }

    [Theory]
    [InlineData("{ \"date\": \"dt-none\", \"value\": \"ch-breton\" }", "no date has the ID 'dt-none'")]
    [InlineData("{ \"date\": \"dt-1066\", \"value\": 12 }", "must be the ID of one of the choices")]
    [InlineData("{ \"date\": \"dt-1066\" }", "missing")]
    [InlineData("{ \"date\": \"dt-1066\", \"value\": null }, { \"date\": \"dt-1066\", \"value\": null }", "a second change at the same date")]
    [InlineData("7", "must be an object")]
    public void Wrong_changes_are_refused_with_a_clear_message(string changes, string expected)
    {
        string history = "\"history\": { \"at-culture\": [ " + changes + " ] },";

        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(Dates, history)));

        Assert.Contains(error.Problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("{ \"id\": \"dt-a\", \"label\": \"A\", \"order\": 1 }, { \"id\": \"dt-b\", \"label\": \"B\", \"order\": 1 }", "each date needs its own number")]
    [InlineData("{ \"id\": \"dt-a\", \"label\": \"A\", \"order\": 1 }, { \"id\": \"dt-a\", \"label\": \"B\", \"order\": 2 }", "the ID is used twice")]
    [InlineData("{ \"id\": \"dt-a\", \"label\": \" \", \"order\": 1 }", "must not be empty")]
    [InlineData("{ \"id\": \"dt-a\", \"label\": \"A\" }", "order")]
    [InlineData("{ \"id\": \"at-culture\", \"label\": \"A\", \"order\": 1 }", "at-culture")]
    public void Wrong_dates_are_refused_with_a_clear_message(string dates, string expected)
    {
        string text = Triangle("\"dates\": [ " + dates + " ],", "");

        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));

        Assert.Contains(error.Problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void History_left_behind_by_an_older_app_does_not_lock_the_map()
    {
        // An app of format 1.4 kept "history" without understanding it, then
        // deleted the attribute "at-x" and the choice "ch-gone".
        string history = "\"history\": { \"at-x\": [ { \"date\": \"dt-1066\", \"value\": 1 } ],"
            + " \"at-culture\": [ { \"date\": \"dt-1066\", \"value\": \"ch-gone\" } ] },";

        Map map = MapJsonReader.Read(Triangle(Dates, history));

        Assert.Equal(new[] { "at-culture" }, new System.Collections.Generic.List<string>(map.Time.Log.AttributeIds));
        Assert.Equal(new ValueChange("dt-1066", null), map.Time.Log.ChangeAt("at-culture", "pv-1", "dt-1066"));
    }
}
