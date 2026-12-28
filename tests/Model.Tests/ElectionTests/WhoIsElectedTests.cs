// WhoIsElectedTests.cs (tests of subsets 1.18, 1.19 and 1.20)
//
// WHAT: the rule of who can be elected: whom it lets sit, whom the simulation draws,
// what it does to the votes, and what the elected people are on the map.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of who is elected (see the file header).</summary>
public sealed class WhoIsElectedTests
{
    /// <summary>Everybody votes, only nobles sit: every seat has a noble, and never a child.</summary>
    [Fact]
    public void Only_those_the_rule_lets_sit_are_elected()
    {
        Society society = Kingdom(new ElectionLaw { Seats = 60, TermYears = 5, WhoCanSit = Only("order", "noble") });
        ElectionTrack track = Run(society);
        foreach (ElectionOutcome outcome in track.Outcomes)
        {
            Assert.Equal(outcome.Seats, outcome.Elected.Sum(group => group.Count));
            Assert.All(outcome.Elected, group => Assert.Equal(0, group.Values[0]));  // nobles
            Assert.All(outcome.Elected, group => Assert.NotEqual(0, group.Values[1]));  // no children, although the rule does not say it
            Assert.False(outcome.NobodyCouldSit);
            Assert.Equal(outcome.People, outcome.CouldVote);
            foreach (PartyScore score in outcome.Scores)
            {
                Assert.Equal(score.Seats, outcome.Elected.Where(group => society.Parties[group.Party].Id == score.PartyId).Sum(group => group.Count));
            }
        }
    }

    /// <summary>Without a rule, whoever votes can be elected; a rule about ages can let children sit; a law that lets nobody sit does not stop the history.</summary>
    [Fact]
    public void Rules_at_the_edge()
    {
        ElectionLaw law = new ElectionLaw { Seats = 60, TermYears = 5, WhoVotes = Only("order", "peasant") };
        Assert.All(Run(Kingdom(law)).Outcomes, outcome => Assert.All(outcome.Elected, group => Assert.Equal(1, group.Values[0])));

        law = law with { WhoCanSit = Only("age", "child") };
        Assert.All(Run(Kingdom(law)).Outcomes, outcome => Assert.All(outcome.Elected, group => Assert.Equal(0, group.Values[1])));

        law = law with { WhoCanSit = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs("order", new[] { "noble" }), new RuleIs("order", new[] { "peasant" }) }) };
        Assert.All(Run(Kingdom(law)).Outcomes, outcome => Assert.True(outcome.NobodyCouldSit && outcome.Elected.Sum(group => group.Count) == 60));

        // The rule forgets a value that is removed.
        Society without = SocietyEditing.WithoutValue(Kingdom(law with { WhoCanSit = Only("order", "noble") }), "order", "noble");
        Assert.Empty(without.Elections[0].Laws[0].WhoCanSit.Blocks);
    }

    /// <summary>The members of a region come from it.</summary>
    [Fact]
    public void Members_live_in_their_region()
    {
        Society society = Kingdom(new ElectionLaw { Seats = 40, TermYears = 5, SeatsByTrait = "order", Sharing = SeatSharing.Same });
        foreach (ElectionOutcome outcome in Run(society).Outcomes)
        {
            Assert.All(outcome.Elected, group => Assert.Equal(group.Region, group.Values[0]));
            Assert.Equal(20, outcome.Elected.Where(group => group.Region == 0).Sum(group => group.Count));
        }
    }

    /// <summary>Voters who look for people like them: the party of the peasants gains by it, but not when only nobles can sit.</summary>
    [Fact]
    public void The_rule_can_change_the_votes()
    {
        ElectionLaw law = new ElectionLaw { Seats = 60, TermYears = 5 };
        double plain = SharesOfPeasants(law);
        double alike = SharesOfPeasants(law with { LikeThemselves = 100 });
        double onlyNobles = SharesOfPeasants(law with { LikeThemselves = 100, WhoCanSit = Only("order", "noble") });
        Assert.True(alike > plain + 0.02, plain + " " + alike);
        Assert.True(onlyNobles < alike - 0.02, onlyNobles + " " + alike);
        Assert.Equal(plain, SharesOfPeasants(law with { WhoCanSit = Only("order", "noble") }));  // alone, the rule changes no vote
    }

    /// <summary>On the map: the people carry the traits of the country, have the age drawn, and a reform sends away those it no longer lets sit.</summary>
    [Fact]
    public void Elected_people_carry_their_traits()
    {
        MapEditor editor = Worldbuilder.Model.Examples.ExampleWorld.Build();
        ElectionLaw law = new ElectionLaw { Seats = 24, TermYears = 5, WhoCanSit = Only("order", "noble") };
        ElectionLaw reform = law with { From = 1920, WhoCanSit = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs("order", new[] { "peasant" }), new RuleIs("age", new[] { "old" }) }) };
        Society society = Kingdom(law) with { StateId = "st-valmere" };
        society = society with { Elections = new[] { society.Elections[0] with { OfficeId = "fn-council", Laws = new[] { law, reform } } } };
        editor.Execute(new PutSocietyCommand("Add country", society));
        society = editor.Societies.Find(society.Id)!;
        ElectionHistory history = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        PutResultsCommand put = new PutResultsCommand(history, new ResultsChoice { Events = false, RulingParty = false }, null);
        Assert.True(editor.Execute(put).WasDone);

        string order = MemberTraits.AttributeId(society, "order");
        Assert.Equal(new[] { "Nobles", "Peasants" }, editor.Characters.FindCharacterAttribute(order)!.Choices.Select(one => one.Name));
        List<Holding> holdings = editor.Characters.Holdings.Where(holding => holding.Id.StartsWith("hd-" + society.Id, StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(holdings);
        foreach (Holding holding in holdings)
        {
            Character person = editor.Characters.Find(holding.CharacterId)!;
            bool isAfter = holding.Start >= 1920;
            Assert.Equal(isAfter ? "peasant" : "noble", person.ValuesOf(order).Single().Value.ChoiceId);
            double age = holding.Start!.Value - person.Birth.Number!.Value;
            Assert.InRange(age, isAfter ? 60 : 18, 90);
            Assert.True(isAfter || holding.End <= 1920);
        }

        // Done again, the first people go away although they carry traits.
        int people = editor.Characters.Characters.Count;
        Assert.True(editor.Execute(new PutResultsCommand(history, new ResultsChoice { Events = false, RulingParty = false, Traits = false }, null)).WasDone);
        Assert.InRange(editor.Characters.Characters.Count, people - 40, people + 40);
        Assert.DoesNotContain(editor.Characters.Characters, person => person.ValuesOf(order).Count > 0);
    }

    /// <summary>A value of ages from 0 to 20 is one of children, one from 16 to 39 is not; when nobody fits the rule, grown people sit.</summary>
    [Fact]
    public void Children_are_not_elected()
    {
        ElectionLaw law = new ElectionLaw { Seats = 60, TermYears = 5 };
        Assert.All(Run(WithAges(Kingdom(law), 20, 20, 40)).Outcomes, outcome => Assert.DoesNotContain(outcome.Elected, group => group.Values[1] == 0));
        Assert.Contains(Run(WithAges(Kingdom(law), 16, 24, 40)).Outcomes, outcome => outcome.Elected.Any(group => group.Values[1] == 1));
        RuleGroup nobody = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs("order", new[] { "noble" }), new RuleIs("order", new[] { "peasant" }) });
        Assert.All(Run(Kingdom(law with { WhoCanSit = nobody })).Outcomes, outcome => Assert.DoesNotContain(outcome.Elected, group => group.Values[1] == 0));
        Assert.Equal("", SittingRule.InWords(Kingdom(law), law with { WhoCanSit = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs("order", Array.Empty<string>()) }) }));
    }

    /// <summary>In a senate renewed by thirds, each region always has its own senators, from the first election on.</summary>
    [Fact]
    public void Each_region_keeps_its_senators()
    {
        MapEditor editor = Worldbuilder.Model.Examples.ExampleWorld.Build();
        ElectionLaw law = new ElectionLaw { System = VotingSystem.RegionsFirst, Seats = 12, TermYears = 2, Parts = 3, SeatsByTrait = "order", Sharing = SeatSharing.Same };
        Society society = OnTheMap(editor, law);
        ElectionHistory history = Put(editor, society, true);
        string order = MemberTraits.AttributeId(society, "order");
        foreach (ElectionOutcome outcome in history.Elections[0].Outcomes)
        {
            List<string?> regions = editor.Characters.HoldersAt("fn-diet", outcome.Year).ConvertAll(person => person.ValuesOf(order).Single().Value.ChoiceId);
            Assert.Equal(6, regions.Count(one => one == "noble"));
            Assert.Equal(6, regions.Count(one => one == "peasant"));
        }
    }

    /// <summary>A reform that stops sharing the seats between regions does not send everybody away.</summary>
    [Fact]
    public void Members_stay_after_a_reform_of_the_regions()
    {
        MapEditor editor = Worldbuilder.Model.Examples.ExampleWorld.Build();
        ElectionLaw law = new ElectionLaw { Seats = 60, TermYears = 5, SeatsByTrait = "order", Sharing = SeatSharing.Same };
        Society society = OnTheMap(editor, law, law with { From = 1920, SeatsByTrait = null });
        Put(editor, society, true);
        Assert.Contains(editor.Characters.Holdings, holding => holding.FunctionId == "fn-diet" && holding.Start < 1920 && holding.End > 1920);
    }

    /// <summary>A person whose trait the user corrected stays among the characters; one whose attribute was only removed does not.</summary>
    [Fact]
    public void A_corrected_trait_is_work_of_the_user()
    {
        MapEditor editor = Worldbuilder.Model.Examples.ExampleWorld.Build();
        Society society = OnTheMap(editor, new ElectionLaw { Seats = 10, TermYears = 5 });
        Put(editor, society, true);
        string order = MemberTraits.AttributeId(society, "order");
        Character member = editor.Characters.Characters.Last(person => person.ValuesOf(order).Count == 1);
        string other = member.ValuesOf(order)[0].Value.ChoiceId == "noble" ? "peasant" : "noble";
        Assert.True(editor.Execute(new SetCharacterValueCommand(member.Id, order, null, Worldbuilder.Model.Attributes.AttributeValue.FromChoice(other))).WasDone);
        int people = editor.Characters.Characters.Count;
        Put(editor, society, true);
        Assert.NotNull(editor.Characters.Find(member.Id));
        Assert.Equal(people + 1, editor.Characters.Characters.Count);
    }

    private static Society WithAges(Society society, params double[] years)
    {
        Trait age = society.Traits[1];
        List<TraitValue> values = age.Values.Select((value, i) => value with { Years = years[i] }).ToList();
        return society with { Traits = new[] { society.Traits[0], age with { Values = values } } };
    }

    // The kingdom in a state of the map, its diet an office of this state.
    private static Society OnTheMap(MapEditor editor, params ElectionLaw[] laws)
    {
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-diet", "st-valmere", "Diet") { Seats = laws[0].Seats }));
        Society society = Kingdom(laws[0]) with { StateId = "st-valmere" };
        society = society with { Elections = new[] { society.Elections[0] with { OfficeId = "fn-diet", Laws = laws } } };
        Assert.True(editor.Execute(new PutSocietyCommand("Add country", society)).WasDone);
        return society;
    }

    private static ElectionHistory Put(MapEditor editor, Society society, bool traits)
    {
        ElectionHistory history = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        CommandResult result = editor.Execute(new PutResultsCommand(history, new ResultsChoice { Events = false, RulingParty = false, Traits = traits }, null));
        Assert.True(result.WasDone, result.RefusalReason);
        return history;
    }

    private static double SharesOfPeasants(ElectionLaw law)
    {
        ElectionTrack track = Run(Kingdom(law));
        return track.Outcomes.Average(outcome => outcome.ScoreOf("pa-field")!.Share);
    }

    private static RuleGroup Only(string traitId, string valueId)
    {
        return new RuleGroup(RuleGroupKind.All, new[] { new RuleIs(traitId, new[] { valueId }) });
    }

    // Nobles and peasants, three ages, a party of the castles and one of the fields.
    private static Society Kingdom(ElectionLaw law)
    {
        Trait order = new Trait("order", "Order") { Values = new[] { new TraitValue("noble", "Nobles"), new TraitValue("peasant", "Peasants") }, Starts = NumberTable.Empty.With("|noble", 20).With("|peasant", 80) };
        Trait age = new Trait("age", "Age")
        {
            Change = TraitChange.Ages, Starts = NumberTable.Empty.With("|child", 30).With("|adult", 50).With("|old", 20),
            Values = new[] { new TraitValue("child", "Children") { Years = 18 }, new TraitValue("adult", "Adults") { Years = 42 }, new TraitValue("old", "Old people") { Years = 25 } },
        };
        return new Society("sy-kingdom", "Kingdom")
        {
            Start = 1900, End = 1940, People = 1_000_000, GroupSize = 100, Seed = 11, Rules = Society.RulesNow, Traits = new[] { order, age },
            Parties = new[] { new Party("pa-castle", "Castle"), new Party("pa-field", "Field") },
            Leanings = NumberTable.Empty.With(NumberTable.Key("pa-castle", "noble"), 2).With(NumberTable.Key("pa-field", "peasant"), 1),
            Elections = new[] { new OfficeElection("el-diet", "Diet") { Laws = new[] { law } } },
        };
    }

    private static ElectionTrack Run(Society society)
    {
        return ElectionRun.Of(society, TestContext.Current.CancellationToken).Elections[0];
    }
}
