// RelationFileTests.cs
//
// WHAT: relations between states in map files (format 1.19): the
// "relationKinds", "relations" and "leagues" lists are read and saved back
// the same; nothing is written for a map without them; fields from a newer
// app (on a kind, a relation, a league, a member) and relations or members
// naming a state that does not exist are kept; a missing ID, an unknown
// kind, a relation of a state with itself, numbers that end before they
// start, a bad colour and a state twice in one league at once are refused
// with a clear message.

using Worldbuilder.Model.Characters;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class RelationFileTests
{
    private const string Relations = """
        "relationKinds": [
          { "id": "rk-ally", "name": "Alliance", "colour": "#1e88e5", "icon": "handshake" },
          { "id": "rk-war", "name": "War", "colour": "#e53935" }
        ],
        "relations": [
          { "id": "rl-1", "kind": "rk-ally", "first": "st-runios", "second": "st-west", "start": 1200, "end": 1250, "treaty": "Oak Hill" },
          { "id": "rl-2", "kind": "rk-war", "first": "st-west", "second": "st-gone" }
        ],
        "leagues": [
          { "id": "lg-1", "name": "Northern League", "kind": "rk-ally", "seat": "Hightower",
            "members": [ { "state": "st-runios", "joined": -10.5 },
                         { "state": "st-east", "joined": 1220, "left": 1230, "reason": "quarrel" },
                         { "state": "st-east", "joined": 1230 } ] },
          { "id": "lg-2", "kind": "rk-war" }
        ],
        """;

    private static string Triangle(string body)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.19\",\n" + body);
    }

    [Fact]
    public void Kinds_relations_and_leagues_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Relations));
        CharacterBook book = map.Characters;
        Assert.Equal(2, book.RelationKinds.Count);
        Assert.Equal(2, book.Relations.Count);
        Assert.Equal(2, book.Leagues.Count);
        Assert.Equal("#e53935", book.FindRelationKind("rk-war")!.Colour.ToHex());
        Assert.Equal(new DatedSpan(1200, 1250), book.FindRelation("rl-1")!.Span);
        Assert.Equal(DatedSpan.Always, book.FindRelation("rl-2")!.Span);
        Assert.Equal(-10.5, book.FindLeague("lg-1")!.Members[0].Span.Start);
        Assert.Equal("", book.FindLeague("lg-2")!.Name);
        Assert.Empty(book.FindLeague("lg-2")!.Members);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"formatVersion\": \"1.26\"", saved);
        Assert.Contains("\"icon\": \"handshake\"", saved);   // a newer app's field on a kind is kept
        Assert.Contains("\"treaty\": \"Oak Hill\"", saved);  // ... on a relation
        Assert.Contains("\"seat\": \"Hightower\"", saved);   // ... on a league
        Assert.Contains("\"reason\": \"quarrel\"", saved);   // ... on a member
        Assert.Contains("\"st-gone\"", saved);               // a relation with a missing state is kept
        Map again = MapJsonReader.Read(saved);
        Assert.Equal(saved, MapJsonWriter.Write(again));
    }

    [Fact]
    public void A_map_without_relations_writes_no_list()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle));
        Assert.DoesNotContain("relationKinds", saved);
        Assert.DoesNotContain("\"relations\"", saved);
        Assert.DoesNotContain("leagues", saved);
    }

    [Theory]
    [InlineData("""
        "relationKinds": [ { "name": "Alliance", "colour": "#000000" } ],
        """, "relationKinds[0].id: is missing")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "Alliance", "colour": "blue" } ],
        """, "relationKinds[0].colour")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "A", "colour": "#000000" }, { "id": "rk-1", "name": "B", "colour": "#000000" } ],
        """, "relationKinds: Two kinds of relation have the same ID 'rk-1'")]
    [InlineData("""
        "relations": [ { "id": "rl-1", "kind": "rk-missing", "first": "st-a", "second": "st-b" } ],
        """, "relations: The relation 'rl-1' is of a kind that does not exist")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "A", "colour": "#000000" } ],
        "relations": [ { "id": "rl-1", "kind": "rk-1", "first": "st-a", "second": "st-a" } ],
        """, "joins a state to itself")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "A", "colour": "#000000" } ],
        "relations": [ { "id": "rl-1", "kind": "rk-1", "first": "st-a", "second": "st-b", "start": 10, "end": 5 } ],
        """, "ends (5) before or when it starts (10)")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "A", "colour": "#000000" } ],
        "relations": [ { "id": "rl-1", "kind": "rk-1", "first": "st-a" } ],
        """, "relations[0].second: is missing")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "A", "colour": "#000000" } ],
        "leagues": [ { "id": "lg-1", "name": "L", "kind": "rk-1", "members": [ { "state": "st-a" }, { "state": "st-a", "joined": 5 } ] } ],
        """, "is a member twice at once")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "A", "colour": "#000000" } ],
        "leagues": [ { "id": "lg-1", "name": "L", "kind": "rk-1", "members": [ { "joined": 5 } ] } ],
        """, "leagues[0].members[0].state: is missing")]
    [InlineData("""
        "relationKinds": [ { "id": "rk-1", "name": "A", "colour": "#000000" } ],
        "leagues": [ { "id": "lg-1", "name": "L", "kind": "rk-1", "members": [ "st-a" ] } ],
        """, "leagues[0].members[0]: must be an object")]
    [InlineData("""
        "leagues": [ { "id": "lg-1", "name": "L", "kind": "rk-none" } ],
        """, "leagues: The league 'L' is of a kind that does not exist")]
    public void Broken_relations_are_refused_with_a_clear_message(string body, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(body)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }
}
