// ClaimFileTests.cs
//
// WHAT: the "claims" list of map files (format 1.38): read and saved back the same,
// left out when there is none, unknown fields kept, wrong ones refused.

using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class ClaimFileTests
{
    private static string Triangle(string claims)
    {
        string body = """
            "characters": [ { "id": "ch-hugh", "name": "Hugh", "died": 1120 } ],
            "functions": [ { "id": "fn-king", "state": "st-france", "name": "King" } ],CLAIMS
            """.Replace("CLAIMS", claims);
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.38\",\n" + body);
    }

    [Fact]
    public void A_claim_is_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle("""
            "claims": [ { "id": "cl-1", "character": "ch-hugh", "function": "fn-king", "start": 1100, "end": 1130, "lawful": true, "army": 300 } ],
            """));
        Claim claim = Assert.Single(map.Characters.ClaimsOn("fn-king"));
        Assert.True(claim.IsLawful);
        Assert.Equal(1100, claim.Start);
        Assert.Equal(1120, claim.LastNumber(map.Characters.Find("ch-hugh")!));  // his death comes before the end
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"army\": 300", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void No_claim_writes_no_list_and_a_claim_without_years_stays_so()
    {
        Assert.DoesNotContain("\"claims\"", MapJsonWriter.Write(MapJsonReader.Read(Triangle(""))));
        string saved = MapJsonWriter.Write(MapJsonReader.Read(Triangle("""
            "claims": [ { "id": "cl-1", "character": "ch-hugh", "function": "fn-king" } ],
            """)));
        Assert.DoesNotContain("\"lawful\"", saved);
        Assert.Null(Assert.Single(MapJsonReader.Read(saved).Characters.Claims).Start);
    }

    [Theory]
    [InlineData("""{ "character": "ch-hugh", "function": "fn-king" }""")]
    [InlineData("""{ "id": "cl-1", "function": "fn-king" }""")]
    [InlineData("""{ "id": "cl-1", "character": "ch-hugh", "function": "fn-king", "start": 1100, "end": 1090 }""")]
    [InlineData("""{ "id": "cl-1", "character": "ch-hugh", "function": "fn-king" }, { "id": "cl-1", "character": "ch-hugh", "function": "fn-king" }""")]
    public void Wrong_claims_are_refused(string claims)
    {
        Assert.ThrowsAny<System.Exception>(() => MapJsonReader.Read(Triangle("\"claims\": [ " + claims + " ],")));
    }
}
