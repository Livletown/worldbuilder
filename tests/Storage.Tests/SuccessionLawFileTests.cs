// SuccessionLawFileTests.cs
//
// WHAT: the "succession" object of a function in map files (format 1.36): read
// and saved back the same, every rule and choice; left out for an office without a
// law; a law of a newer app kept whole and not followed; wrong ones refused.

using System;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class SuccessionLawFileTests
{
    private static string Triangle(string succession)
    {
        string body = """
            "functions": [ { "id": "fn-king", "state": "st-france", "name": "King", "head": trueSUCCESSION } ],
            """.Replace("SUCCESSION", succession);
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.39\",\n" + body);
    }

    private static StateFunction King(Map map)
    {
        return map.Characters.FindFunction("fn-king")!;
    }

    private static Map WithLaw(Map map, SuccessionLaw? law)
    {
        return new Map(map.Points, map.Borders, map.Recipes, map.Provinces, characters: map.Characters.WithFunctionChanged(King(map).WithLaw(law)));
    }

    [Fact]
    public void Every_law_is_saved_and_read_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(""));
        Assert.Null(King(map).Law);
        Assert.DoesNotContain("\"succession\"", MapJsonWriter.Write(map));
        foreach (SuccessionRule rule in Enum.GetValues<SuccessionRule>())
        {
            foreach (SuccessionSexes sexes in Enum.GetValues<SuccessionSexes>())
            {
                SuccessionLaw law = new SuccessionLaw { Rule = rule, Sexes = sexes, OutOfWedlock = (int)sexes % 2 == 0, Adopted = (int)rule % 2 == 0, YoungestAge = (int)rule };
                Assert.Equal(law, King(MapJsonReader.Read(MapJsonWriter.Write(WithLaw(map, law)))).Law);
            }
        }
    }

    [Fact]
    public void Unknown_fields_of_a_law_are_kept()
    {
        Map map = MapJsonReader.Read(Triangle(""", "succession": { "rule": "eldestChild", "sexes": "menOnly", "regent": "mother" }"""));
        Assert.Equal(SuccessionSexes.MenOnly, King(map).Law!.Sexes);
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"regent\": \"mother\"", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Theory]
    [InlineData("partition", "menOnly")]
    [InlineData("eldestChild", "alternating")]
    public void A_law_that_only_a_newer_app_knows_is_kept_whole_until_another_is_chosen(string rule, string sexes)
    {
        string law = "{ \"rule\": \"" + rule + "\", \"sexes\": \"" + sexes + "\", \"shares\": 3 }";
        Map map = MapJsonReader.Read(Triangle(", \"succession\": " + law));
        Assert.Null(King(map).Law);
        JsonNode saved = JsonNode.Parse(MapJsonWriter.Write(map))!["functions"]![0]!["succession"]!;
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(law), saved));

        Assert.True(King(map).HasNewerLaw);
        Assert.DoesNotContain("shares", MapJsonWriter.Write(WithLaw(map, null)));
        string chosen = MapJsonWriter.Write(WithLaw(map, new SuccessionLaw()));
        Assert.DoesNotContain("shares", chosen);
        Assert.Equal(new SuccessionLaw(), King(MapJsonReader.Read(chosen)).Law);
    }

    [Theory]
    [InlineData(""", "succession": { "sexes": "alike" }""", "succession.rule: is missing")]
    [InlineData(""", "succession": { "rule": "eldestChild", "sexes": "alike", "youngestAge": -1 }""", "succession.youngestAge: must be 0 or more")]
    [InlineData(""", "succession": { "rule": "eldestChild", "sexes": "alike", "adopted": 1 }""", "succession.adopted: must be true or false")]
    [InlineData(""", "succession": "eldestChild" """, "curly brackets")]
    public void A_broken_law_is_refused_with_a_clear_message(string succession, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(succession)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }
}
