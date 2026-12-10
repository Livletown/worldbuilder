// TimelineFileTests.cs
//
// WHAT: the "timeline" object of map files (format 1.26): periods, events
// at a date or over a span, dates with or without month and day, and the
// rulers row read and saved back the same; unknown fields kept; the field
// left out when the timeline is empty; wrong entries refused with their place.
// WHY: a friend's file must come back exactly as written, and a broken file
// must say where it is broken.

using Worldbuilder.Model.Chronicle;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class TimelineFileTests
{
    private static string Triangle(string timeline)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.26\",\n\"timeline\": " + timeline + ",");
    }

    [Fact]
    public void Periods_and_events_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle("""
            {
              "rulersOf": "st-gone",
              "zoom": 3,
              "periods": [
                { "id": "tp-1", "name": "Old age", "from": { "year": -50 }, "to": { "year": 120, "month": 6 },
                  "colour": "#102030", "row": 2, "text": "Long ago.", "mood": "calm" }
              ],
              "events": [
                { "id": "te-1", "title": "Battle", "at": { "year": 30, "month": 5, "day": 18 }, "colour": "#aabbcc" },
                { "id": "te-2", "title": "Siege", "at": { "year": 40 }, "until": { "year": 42 }, "colour": "#aabbcc", "text": "Hard." }
              ]
            }
            """));
        TimelineBook timeline = map.TimelineBook;
        Assert.Equal("st-gone", timeline.RulersStateId);  // a state that no longer exists is kept, the row is just empty
        TimelinePeriod period = Assert.Single(timeline.Periods);
        Assert.Equal(new TimelineDate(-50), period.Start);
        Assert.Equal(new TimelineDate(120, 6), period.End);
        Assert.Equal(2, period.Row);
        Assert.Equal("Long ago.", period.Text);
        Assert.Equal(1, period.Extras.Count);
        Assert.Equal("18/5/30", timeline.FindEvent("te-1")!.At.ToString());
        Assert.False(timeline.FindEvent("te-1")!.IsSpan);
        Assert.Equal(new TimelineDate(42), timeline.FindEvent("te-2")!.Until);
        Assert.Equal(1, timeline.Extras.Count);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"mood\": \"calm\"", saved);
        Assert.Contains("\"zoom\": 3", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_map_without_a_timeline_has_no_timeline_field()
    {
        Assert.DoesNotContain("\"timeline\"", MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle)));
        Map empty = MapJsonReader.Read(Triangle("{ }"));
        Assert.True(empty.TimelineBook.IsEmpty);
    }

    [Theory]
    [InlineData("""{ "periods": [ { "id": "tp-1", "name": "A", "from": { "year": 5 }, "to": { "year": 4 }, "colour": "#000000" } ] }""", "timeline.periods[0]")]
    [InlineData("""{ "periods": [ { "id": "tp-1", "name": "", "from": { "year": 5 }, "to": { "year": 6 }, "colour": "#000000" } ] }""", "timeline.periods[0]")]
    [InlineData("""{ "periods": [ { "id": "tp-1", "name": "A", "from": { "year": 5 }, "to": { "year": 6 }, "colour": "#000000", "row": 9 } ] }""", "timeline.periods[0]")]
    [InlineData("""{ "periods": [ { "id": "tp-1", "name": "A", "to": { "year": 6 }, "colour": "#000000" } ] }""", "timeline.periods[0].from")]
    [InlineData("""{ "events": [ { "id": "te-1", "title": "A", "at": { "year": 5, "month": 13 }, "colour": "#000000" } ] }""", "timeline.events[0].at")]
    [InlineData("""{ "events": [ { "id": "te-1", "title": "A", "at": { "year": 5, "day": 3 }, "colour": "#000000" } ] }""", "timeline.events[0].at")]
    [InlineData("""{ "events": [ { "id": "te-1", "title": "A", "at": { "year": 5 }, "until": { "year": 4 }, "colour": "#000000" } ] }""", "timeline.events[0]")]
    [InlineData("""{ "events": [ "abc" ] }""", "timeline.events[0]")]
    [InlineData("""[]""", "timeline")]
    [InlineData("""{ "events": [ { "id": "te-1", "title": "A", "at": { "year": 5 }, "colour": "#000000" }, { "id": "te-1", "title": "B", "at": { "year": 6 }, "colour": "#000000" } ] }""", "timeline")]
    public void Wrong_entries_are_refused_with_their_place(string timeline, string place)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(timeline)));
        Assert.Contains(place, error.Message);
    }
}
