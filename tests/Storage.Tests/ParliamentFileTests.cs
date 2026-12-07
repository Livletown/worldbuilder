// ParliamentFileTests.cs
//
// WHAT: the "parliament" object of a function in map files (format 1.24):
// read and saved back the same; left out for a function nobody
// customised; a layout or colouring of a newer app, and its unknown
// fields, kept as they are; wrong rows and empty texts refused with a
// clear message.

using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class ParliamentFileTests
{
    private static string Triangle(string parliament)
    {
        string body = """
            "functions": [
              { "id": "fn-king", "state": "st-france", "name": "King", "head": true },
              { "id": "fn-council", "state": "st-france", "name": "Council", "seats": 12PARLIAMENT }
            ],
            """.Replace("PARLIAMENT", parliament);
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.24\",\n" + body);
    }

    [Fact]
    public void A_parliament_look_is_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(""", "parliament": { "layout": "circle", "rows": 3, "seatShape": "square", "colourBy": "lineage" }"""));
        ParliamentLook look = map.Characters.FindFunction("fn-council")!.Parliament;
        Assert.Equal(ParliamentLook.Circle, look.Layout);
        Assert.Equal(3, look.Rows);
        Assert.Equal(ParliamentLook.SquareSeats, look.SeatShape);
        Assert.Equal(ParliamentLook.ByLineage, look.ColourBy);
        Assert.Same(ParliamentLook.Default, map.Characters.FindFunction("fn-king")!.Parliament);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"layout\": \"circle\"", saved);
        Assert.Equal(1, CountOf(saved, "\"parliament\""));  // the king's usual look is not written
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void Only_the_fields_that_differ_from_the_usual_look_are_written()
    {
        Map map = MapJsonReader.Read(Triangle(""", "parliament": { "rows": 2 }"""));
        Assert.Equal(ParliamentLook.Hemicycle, map.Characters.FindFunction("fn-council")!.Parliament.Layout);
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"rows\": 2", saved);
        Assert.DoesNotContain("\"layout\"", saved);
        Assert.DoesNotContain("\"seatShape\"", saved);
        Assert.DoesNotContain("\"colourBy\"", saved);
    }

    [Fact]
    public void A_newer_apps_layout_and_fields_are_kept_unchanged()
    {
        Map map = MapJsonReader.Read(Triangle(""", "parliament": { "layout": "facingBenches", "seatShape": "star", "benchColour": "#ff0000" }"""));
        ParliamentLook look = map.Characters.FindFunction("fn-council")!.Parliament;
        Assert.Equal("facingBenches", look.Layout);
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"layout\": \"facingBenches\"", saved);
        Assert.Contains("\"seatShape\": \"star\"", saved);
        Assert.Contains("\"benchColour\": \"#ff0000\"", saved);
    }

    [Theory]
    [InlineData(""", "parliament": { "rows": -1 }""", "between 0 (automatic) and 50")]
    [InlineData(""", "parliament": { "rows": 51 }""", "between 0 (automatic) and 50")]
    [InlineData(""", "parliament": { "layout": " " }""", "parliament.layout: must not be empty")]
    [InlineData(""", "parliament": { "seatShape": 3 }""", "must be text")]
    [InlineData(""", "parliament": [1]""", "curly brackets")]
    public void A_broken_parliament_look_is_refused_with_a_clear_message(string parliament, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(parliament)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }

    private static int CountOf(string text, string part)
    {
        int count = 0;
        for (int at = text.IndexOf(part, System.StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + 1, System.StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
