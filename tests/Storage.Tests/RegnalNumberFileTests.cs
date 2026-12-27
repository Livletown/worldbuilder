// RegnalNumberFileTests.cs
//
// WHAT: the numbers of rulers in map files (format 1.38): "numbersNames" of an
// office and "regnalNumber" of a holding are read and saved back the same, left
// out while the user has set nothing, and refused when they make no sense.

using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class RegnalNumberFileTests
{
    private static string Triangle(string inOffice, string inHolding)
    {
        string body = """
            "characters": [ { "id": "ch-1", "name": "Harold" } ],
            "functions": [ { "id": "fn-king", "state": "st-france", "name": "King", "head": trueOFFICE } ],
            "holdings": [ { "id": "hd-1", "character": "ch-1", "function": "fn-king", "start": 1000HOLDING } ],
            """.Replace("OFFICE", inOffice).Replace("HOLDING", inHolding);
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.38\",\n" + body);
    }

    [Fact]
    public void Nothing_is_written_while_the_app_counts()
    {
        Map map = MapJsonReader.Read(Triangle("", ""));
        Assert.True(map.Characters.FindFunction("fn-king")!.NumbersNames);
        string saved = MapJsonWriter.Write(map);
        Assert.DoesNotContain("numbersNames", saved);
        Assert.DoesNotContain("regnalNumber", saved);
    }

    [Theory]
    [InlineData("true", 0)]
    [InlineData("true", 4)]
    [InlineData("false", 3999)]
    public void What_the_user_set_is_saved_and_read_back(string numbersNames, int number)
    {
        Map map = MapJsonReader.Read(Triangle(", \"numbersNames\": " + numbersNames, ", \"regnalNumber\": " + number));
        Map again = MapJsonReader.Read(MapJsonWriter.Write(map));
        StateFunction king = again.Characters.FindFunction("fn-king")!;
        Assert.Equal(numbersNames == "true", king.NumbersNamesChoice);
        Assert.Equal(0, king.Extras.Count);
        Assert.Equal(number, again.Characters.FindHolding("hd-1")!.RegnalNumber);
        Assert.Equal(0, again.Characters.FindHolding("hd-1")!.Extras.Count);
    }

    [Theory]
    [InlineData("", ", \"regnalNumber\": -1", "regnalNumber")]
    [InlineData("", ", \"regnalNumber\": 4000", "regnalNumber")]
    [InlineData("", ", \"regnalNumber\": \"II\"", "regnalNumber")]
    [InlineData(", \"numbersNames\": 1", "", "numbersNames")]
    public void Wrong_values_are_refused_with_their_place(string inOffice, string inHolding, string field)
    {
        MapFileException refused = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(inOffice, inHolding)));
        Assert.Contains(field, refused.Message);
    }
}
