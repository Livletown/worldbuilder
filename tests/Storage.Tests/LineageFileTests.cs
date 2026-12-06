// LineageFileTests.cs
//
// WHAT: lineages in map files (format 1.14): read and saved back the same;
// nothing written for a map without lineages; fields and "rule" words
// from a newer app are kept; broken lineages (a missing older lineage, a
// circle, three parents, a character in a missing lineage, no colour)
// give a clear message.

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class LineageFileTests
{
    private const string Houses = """
        "characters": [
          { "id": "ch-robert", "name": "Robert", "lineage": "ln-capet" },
          { "id": "ch-hugh", "name": "Hugh", "father": "ch-robert", "lineage": "ln-mix" }
        ],
        "lineages": [
          { "id": "ln-capet", "name": "Capet", "label": "Dynasty", "colour": "#1565c0", "founded": 987, "foundedText": "c. 987",
            "arms": "capet.svg" },
          { "id": "ln-iso", "name": "Iso", "colour": "#2e7d32", "rule": "mother" },
          { "id": "ln-mix", "name": "Capet-Iso", "label": "House", "colour": "#6a1b9a", "parents": ["ln-capet", "ln-iso"],
            "rule": "higherRanked", "notes": "Two-parent house" }
        ],
        """;

    private static string Triangle(string body)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.14\",\n" + body);
    }

    [Fact]
    public void Lineages_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Houses));
        CharacterBook book = map.Characters;
        Assert.Equal(3, book.Lineages.Count);
        Lineage capet = book.FindLineage("ln-capet")!;
        Assert.Equal("Dynasty", capet.Label);
        Assert.Equal("#1565c0", capet.Colour.ToHex());
        Assert.Equal("c. 987", capet.Founded.Shown);
        Assert.Equal(987, capet.Founded.Number);
        Assert.Equal(LineageRule.Father, capet.Rule);
        Assert.Equal(LineageRule.Mother, book.FindLineage("ln-iso")!.Rule);
        Lineage mix = book.FindLineage("ln-mix")!;
        Assert.Equal("ln-capet", mix.FirstParentId);
        Assert.Equal("ln-iso", mix.SecondParentId);
        Assert.Equal(LineageRule.HigherRanked, mix.Rule);
        Assert.Equal("ln-mix", book.Find("ch-hugh")!.LineageId);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"arms\": \"capet.svg\"", saved);   // a newer app's field on a lineage is kept
        Map again = MapJsonReader.Read(saved);
        Assert.Equal(saved, MapJsonWriter.Write(again));
        Assert.Equal("ln-capet", again.Characters.Find("ch-robert")!.LineageId);
    }

    [Fact]
    public void A_map_without_lineages_writes_no_list_and_a_newer_rule_word_is_kept()
    {
        Map plain = MapJsonReader.Read(MinimalFiles.Triangle);
        Assert.DoesNotContain("lineages", MapJsonWriter.Write(plain));

        string newer = Triangle("""
            "lineages": [ { "id": "ln-a", "name": "A", "colour": "#000000", "rule": "eldestDaughter" } ],
            """);
        Map map = MapJsonReader.Read(newer);
        Assert.Equal(LineageRule.Father, map.Characters.FindLineage("ln-a")!.Rule);
        Assert.Contains("\"rule\": \"eldestDaughter\"", MapJsonWriter.Write(map));
    }

    [Theory]
    [InlineData("""{ "id": "ln-a", "name": "a", "colour": "#000000", "parents": ["ln-ghost"] }""", "lineages: Lineage 'a' names an older lineage 'ln-ghost' that does not exist")]
    [InlineData("""{ "id": "ln-a", "colour": "#000000", "parents": ["ln-b"] }, { "id": "ln-b", "colour": "#000000", "parents": ["ln-a"] }""", "would come from itself")]
    [InlineData("""{ "id": "ln-a", "colour": "#000000" }, { "id": "ln-b", "colour": "#000000" }, { "id": "ln-c", "colour": "#000000" }, { "id": "ln-d", "colour": "#000000", "parents": ["ln-a", "ln-b", "ln-c"] }""", "at most two")]
    [InlineData("""{ "id": "ln-a" }""", "colour")]
    [InlineData("""{ "id": "", "colour": "#000000" }""", "must not be empty")]
    public void Broken_lineages_are_refused_with_a_clear_message(string lineages, string expected)
    {
        string text = Triangle("\"lineages\": [ " + lineages + " ],\n");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }

    [Fact]
    public void A_character_in_a_missing_lineage_is_refused()
    {
        string text = Triangle("""
            "characters": [ { "id": "ch-a", "name": "A", "lineage": "ln-ghost" } ],
            """);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains("ln-ghost", error.Problems[0]);
    }
}
