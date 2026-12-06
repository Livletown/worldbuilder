// FunctionFileTests.cs
//
// WHAT: functions of states and their holders in map files (format 1.15):
// read and saved back the same; nothing written for a map without them;
// fields from a newer app are kept; holdings of people or functions that
// are gone (an older app removed them) are kept, not refused; two heads
// of one state, a holding ending before it starts and seats below 1 are
// refused with a clear message.

using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class FunctionFileTests
{
    private const string Court = """
        "characters": [
          { "id": "ch-robert", "name": "Robert", "died": 1050 },
          { "id": "ch-hugh", "name": "Hugh" }
        ],
        "functions": [
          { "id": "fn-king", "state": "st-france", "name": "King of France", "head": true, "crown": "gold" },
          { "id": "fn-council", "state": "st-france", "name": "Council", "seats": 12 }
        ],
        "holdings": [
          { "id": "hd-1", "character": "ch-robert", "function": "fn-king", "start": 1000 },
          { "id": "hd-2", "character": "ch-hugh", "function": "fn-king", "start": 1050, "end": 1090.5, "oath": true },
          { "id": "hd-3", "character": "ch-gone", "function": "fn-king" }
        ],
        """;

    private static string Triangle(string body)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.15\",\n" + body);
    }

    [Fact]
    public void Functions_and_holdings_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Court));
        CharacterBook book = map.Characters;
        Assert.Equal(2, book.Functions.Count);
        Assert.Equal("fn-king", book.HeadOf("st-france")!.Id);
        Assert.Equal(12, book.FindFunction("fn-council")!.Seats);
        Assert.Equal(1, book.FindFunction("fn-king")!.Seats);
        Assert.Equal(1090.5, book.FindHolding("hd-2")!.End);
        Assert.Null(book.FindHolding("hd-1")!.End);
        Assert.Equal("ch-robert", Assert.Single(book.HoldersAt("fn-king", 1049)).Id);
        Assert.Equal("ch-hugh", Assert.Single(book.HoldersAt("fn-king", 1050)).Id);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"crown\": \"gold\"", saved);   // a newer app's field on a function is kept
        Assert.Contains("\"oath\": true", saved);        // ... and on a holding
        Assert.Contains("\"ch-gone\"", saved);           // a holding of someone gone is kept
        Assert.DoesNotContain("\"seats\": 1,", saved);   // one seat is the usual: not written
        Map again = MapJsonReader.Read(saved);
        Assert.Equal(saved, MapJsonWriter.Write(again));
    }

    [Fact]
    public void A_map_without_functions_writes_no_list()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle));
        Assert.DoesNotContain("functions", saved);
        Assert.DoesNotContain("holdings", saved);
    }

    [Theory]
    [InlineData("""
        "functions": [ { "id": "fn-a", "state": "st-1", "name": "A", "head": true }, { "id": "fn-b", "state": "st-1", "name": "B", "head": true } ],
        """, "both head of the same state")]
    [InlineData("""
        "functions": [ { "id": "fn-a", "state": "st-1", "seats": 0 } ],
        """, "1 or more")]
    [InlineData("""
        "functions": [ { "id": "fn-a" } ],
        """, "state")]
    [InlineData("""
        "holdings": [ { "id": "hd-a", "character": "ch-a", "function": "fn-a", "start": 10, "end": 5 } ],
        """, "holdings: A holding ends (5) before it starts (10)")]
    [InlineData("""
        "holdings": [ { "id": "hd-a", "function": "fn-a" } ],
        """, "character")]
    public void Broken_functions_are_refused_with_a_clear_message(string body, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(body)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }
}
