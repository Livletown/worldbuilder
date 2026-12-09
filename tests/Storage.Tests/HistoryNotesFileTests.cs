// HistoryNotesFileTests.cs
//
// WHAT: the "historyNotes" object of map files (format 1.25): texts and
// their styled parts read and saved back the same, sorted, left out when
// there is no text; unknown fields of an entry kept, those of a styled
// part ignored; a text of a date that does not exist kept; a part that
// does not fit, or a wrong field, refused with its place.

using Worldbuilder.Model.Chronicle;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class HistoryNotesFileTests
{
    private static string Triangle(string notes)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.25\",\n\"historyNotes\": " + notes + ",");
    }

    [Fact]
    public void Texts_and_their_styles_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle("""
            {
              "start": { "text": "Before." },
              "dt-gone": { "text": "The king died.\n• Riots", "styles": [ { "from": 4, "length": 4, "bold": true, "underline": true, "shade": 3 } ], "mood": "sad" }
            }
            """));
        RichText died = map.Notes.Find("dt-gone");
        Assert.Equal("The king died.\n• Riots", died.Text);
        Assert.Equal(new[] { new StyledSpan(4, 4, TextStyle.Bold | TextStyle.Underline) }, died.Spans);
        Assert.Equal(1, died.Extras.Count);  // "mood" kept; "shade" inside the part ignored
        Assert.Equal("Before.", map.Notes.Find(HistoryNotes.BeforeFirstDate).Text);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"mood\": \"sad\"", saved);
        Assert.DoesNotContain("shade", saved);
        Assert.DoesNotContain("\"italic\"", saved);
        Assert.True(saved.IndexOf("\"dt-gone\"", System.StringComparison.Ordinal) < saved.IndexOf("\"start\": {", System.StringComparison.Ordinal));
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_map_without_texts_has_no_history_notes_field()
    {
        Assert.DoesNotContain("historyNotes", MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle)));
        Map empty = MapJsonReader.Read(Triangle("""{ "dt-1": { "text": "" } }"""));
        Assert.Equal(0, empty.Notes.Count);
    }

    [Theory]
    [InlineData("""{ "dt-1": { "text": "abc", "styles": [ { "from": 2, "length": 2, "bold": true } ] } }""", "historyNotes.dt-1.styles[0]")]
    [InlineData("""{ "dt-1": { "text": "abc", "styles": [ { "from": -1, "length": 1, "bold": true } ] } }""", "historyNotes.dt-1.styles[0]")]
    [InlineData("""{ "dt-1": { "text": "abc", "styles": [ { "from": 0, "length": 1, "bold": "yes" } ] } }""", "historyNotes.dt-1.styles[0].bold")]
    [InlineData("""{ "dt-1": { "text": 5 } }""", "historyNotes.dt-1.text")]
    [InlineData("""{ "dt-1": "abc" }""", "historyNotes.dt-1")]
    [InlineData("""{ "dt-1": { "styles": [] } }""", "historyNotes.dt-1.text")]
    [InlineData("""[]""", "historyNotes")]
    public void Wrong_texts_are_refused_with_their_place(string notes, string place)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(notes)));
        Assert.Contains(place, error.Message);
    }

    [Fact]
    public void A_part_with_no_style_means_nothing()
    {
        Map map = MapJsonReader.Read(Triangle("""{ "dt-1": { "text": "abc", "styles": [ { "from": 0, "length": 1 } ] } }"""));
        Assert.Empty(map.Notes.Find("dt-1").Spans);
    }
}
