// SocietyFileTests.cs
//
// WHAT: the "societies" list of map files (format 1.37): every ready-made
// country is read back the same and gives the same history; a hand-written one
// may leave out what is usual; one made by a newer app is kept unchanged;
// wrong entries are refused with their place.
// WHY: the histories are not saved, so the smallest lost setting would change
// every election of a friend's map.

using System.Linq;

using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class SocietyFileTests
{
    private static string Triangle(string societies)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.37\",\n\"societies\": " + societies + ",");
    }

    private static Map Saved(Society society)
    {
        MapEditor editor = new MapEditor(MapJsonReader.Read(MinimalFiles.Triangle));
        editor.Execute(new PutSocietyCommand("Add country", society));
        return editor.ToDocument();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void A_country_is_read_back_the_same_and_has_the_same_history(int which)
    {
        Society society = ReadySocieties.Make(which, "Freeland", 1900, 1960, 5) with { StateId = "st-1" };
        society = society with { Events = new[] { new OpinionEvent("ev-1", 1930, "Scandal", society.Parties[0].Id) { OnlyTrait = "tr-x", OnlyValue = "tv-x" } } };
        society = society with { Parties = new[] { society.Parties[0] with { ShortName = "P1" } }.Concat(society.Parties.Skip(1)).ToArray() };
        society = society with { Traits = new[] { society.Traits[0] with { AttributeId = "at-7" } }.Concat(society.Traits.Skip(1)).ToArray() };
        ElectionLaw senate = new ElectionLaw
        {
            System = VotingSystem.RegionsFirst, Seats = 9, TermYears = 2, Parts = 3, Sharing = SeatSharing.Chosen, SeatsByTrait = society.Traits[0].Id,
            SeatsForEach = 1, ElectorCount = 50, SeatsOf = NumberTable.Empty.With(society.Traits[0].Values[0].Id, 3),
            WhoCanSit = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs(society.Traits[0].Id, new[] { society.Traits[0].Values[0].Id }) }), LikeThemselves = 35,
        };
        society = SocietyEditing.WithElection(society, new OfficeElection("el-senate", "Senate") { Laws = new[] { senate, senate with { From = 1920, System = VotingSystem.ByLot } } });
        society = DatedEditing.Written(DatedEditing.WithYear(DatedEditing.WithYear(society, 1950), 1930), 1930, now => now with { Swings = 0, Leanings = now.Leanings.With(society.Parties[0].Id + "|", 2.5) });
        string text = MapJsonWriter.Write(Saved(society));
        Society read = Assert.Single(MapJsonReader.Read(text).Societies.Societies);
        Assert.Equal(text, MapJsonWriter.Write(MapJsonReader.Read(text)));
        Assert.Equal(new[] { 2, 0 }, read.Dated.Select(settings => settings.Numbers.All.Count));
        Assert.Equal("st-1", read.StateId);
        Assert.Equal(new[] { "P1", "" }, read.Parties.Take(2).Select(party => party.ShortName));
        Assert.Equal("tv-x", read.Events[0].OnlyValue);
        Assert.Equal("at-7", read.Traits[0].AttributeId);

        ElectionHistory before = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        ElectionHistory after = ElectionRun.Of(read, TestContext.Current.CancellationToken);
        Assert.Equal(before.LastCycle, after.LastCycle);
        for (int e = 0; e < before.Elections.Count; e++)
        {
            Assert.Equal(before.Elections[e].Outcomes.Count, after.Elections[e].Outcomes.Count);
            for (int o = 0; o < before.Elections[e].Outcomes.Count; o++)
            {
                Assert.Equal(before.Elections[e].Outcomes[o].Scores, after.Elections[e].Outcomes[o].Scores);
            }
        }
    }

    /// <summary>Two settings for the same year contradict each other: the file is refused, and says why.</summary>
    [Fact]
    public void A_year_is_there_only_once()
    {
        Society society = ReadySocieties.Make(0, "Freeland", 1900, 1960, 5) with { Dated = new[] { new DatedSettings(1950), new DatedSettings(1950) } };
        MapFileException refused = Assert.Throws<MapFileException>(() => MapJsonReader.Read(MapJsonWriter.Write(Saved(society))));
        Assert.Contains("1950", refused.Message);
    }

    /// <summary>A country and its copy, both put on one map with everything ticked: the map can still be saved and opened.</summary>
    [Fact]
    public void A_country_and_its_copy_can_both_be_on_the_map()
    {
        MapEditor editor = ExampleWorld.Build();
        Society society = ReadySocieties.Make(0, "Estval", 1100, 1130, 5) with { StateId = "st-estval" };
        foreach (Society one in new[] { society, SocietyEditing.Copy(society, "Estval 2") })
        {
            editor.Execute(new PutSocietyCommand("Add country", one));
            ElectionHistory history = ElectionRun.Of(one, TestContext.Current.CancellationToken);
            Assert.True(editor.Execute(new PutResultsCommand(history, new ResultsChoice { Provinces = true }, null)).WasDone);
        }

        string text = MapJsonWriter.Write(editor.ToDocument());
        Assert.Equal(text, MapJsonWriter.Write(MapJsonReader.Read(text)));
    }

    [Fact]
    public void A_map_without_countries_has_no_societies_field()
    {
        Assert.DoesNotContain("societies", MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle)));
        Assert.True(MapJsonReader.Read(Triangle("[]")).Societies.IsEmpty);
    }

    [Fact]
    public void A_short_country_written_by_hand_takes_the_usual_settings_and_keeps_unknown_fields()
    {
        Map map = MapJsonReader.Read(Triangle("""
            [ { "id": "sy-1", "name": "Tiny", "anthem": "Tralala", "parties": [ { "id": "pa-1", "name": "Reds", "motto": 1 } ],
                "elections": [ { "id": "el-1", "name": "Mayor", "laws": [ { "seats": 1, "system": "oneWinnerOneRound", "ink": "blue",
                    "whoVotes": { "none": [ { "trait": "tr-1", "is": [ "tv-1", "tv-2" ] }, { "any": [] } ] } } ] } ] } ]
            """));
        Society society = Assert.Single(map.Societies.Societies);
        Assert.Equal(new Society("", "").Turnout, society.Turnout);
        ElectionLaw law = society.Elections[0].Laws[0];
        Assert.True(law.HasOneWinner);
        Assert.Equal(RuleGroupKind.None, law.WhoVotes.Kind);
        Assert.Equal(2, ((RuleIs)law.WhoVotes.Blocks[0]).ValueIds.Count);
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"anthem\": \"Tralala\"", saved);
        Assert.Contains("\"motto\": 1", saved);
        Assert.Contains("\"ink\": \"blue\"", saved);
    }

    [Theory]
    [InlineData("""{ "id": "sy-9", "name": "Later", "rules": 3 }""")]
    [InlineData("""{ "id": "sy-9", "name": "Later", "traits": [ { "id": "tr-1", "name": "Age", "change": "backwards" } ] }""")]
    [InlineData("""{ "id": "sy-9", "name": "Later", "elections": [ { "id": "el-1", "name": "King", "laws": [ { "system": "duel" } ] } ] }""")]
    [InlineData("""{ "id": "sy-9", "name": "Later", "elections": [ { "id": "el-1", "name": "King", "laws": [ { "whoVotes": { "most": [] } } ] } ] }""")]
    [InlineData("""{ "id": "sy-9", "name": "Later", "elections": [ { "id": "el-1", "name": "King", "laws": [ { "whoVotes": { "all": [ { "trait": "a", "is": [], "after": 3 } ] } } ] } ] }""")]
    public void A_country_of_a_newer_app_is_kept_whole_and_not_shown(string society)
    {
        Map map = MapJsonReader.Read(Triangle("[ " + society + " ]"));
        Assert.Empty(map.Societies.Societies);
        Assert.Single(map.Societies.FromNewerApps);
        Assert.Equal(Squeezed(society), Squeezed(map.Societies.FromNewerApps[0]));
        Assert.Contains("sy-9", MapJsonWriter.Write(map));
    }

    [Theory]
    [InlineData("""[ { "name": "A" } ]""", "societies[0].id")]
    [InlineData("""[ 5 ]""", "societies[0]")]
    [InlineData("""[ { "id": "sy-1", "name": "A", "people": "many" } ]""", "societies[0].people")]
    [InlineData("""[ { "id": "sy-1", "name": "A", "leanings": { "a|b": true } } ]""", "societies[0].leanings.a|b")]
    [InlineData("""[ { "id": "sy-1", "name": "A", "parties": [ { "id": "pa-1", "name": "B", "colour": "red" } ] } ]""", "societies[0].parties[0].colour")]
    [InlineData("""[ { "id": "sy-1", "name": "A" }, { "id": "sy-1", "name": "B" } ]""", "societies")]
    public void Wrong_entries_are_refused_with_their_place(string societies, string place)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(societies)));
        Assert.Contains(place, error.Message);
    }

    private static string Squeezed(string text)
    {
        return text.Replace(" ", "");
    }
}
