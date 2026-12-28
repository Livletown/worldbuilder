// ManyTraitsTests.cs
//
// WHAT: a country with so many traits that its kinds of people cannot be counted
// one by one: the people are then followed (FollowedPeople.cs), and must behave
// as the counted ones do.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Countries with many traits (see the file header).</summary>
public sealed class ManyTraitsTests
{
    /// <summary>Twenty traits make 3.8 million million kinds: the country runs, always in the same way, and nobody is lost.</summary>
    [Fact]
    public void A_country_with_twenty_traits_runs()
    {
        Society society = WithMore(Small(), 18);
        Assert.True(SocietyCheck.Kinds(society) > 1e10);
        Assert.Empty(SocietyCheck.Problems(society));

        ElectionHistory history = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        ElectionHistory again = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        Assert.Equal(history.Elections[0].Outcomes.Select(one => one.Voted), again.Elections[0].Outcomes.Select(one => one.Voted));
        Assert.Equal(10, history.Elections[0].Outcomes.Count);
        Assert.Equal(society.People * Math.Exp(50 * Math.Log(1.01)), history.People[^1], society.People * 0.03);
        foreach (ElectionOutcome outcome in history.Elections[0].Outcomes)
        {
            Assert.Equal(20, outcome.ByTrait.Count);
            Assert.All(outcome.ByTrait, trait => Assert.Equal(outcome.Voted, trait.Votes.Sum(votes => votes.Sum()), 1.0));
        }
    }

    /// <summary>The start is what the user typed, also for a trait that varies with another one.</summary>
    [Fact]
    public void The_start_is_what_was_typed()
    {
        Society society = WithMore(Small(), 18);
        List<double[]> shares = ElectionRun.SharesAtStart(society);
        Assert.Equal(0.3, shares[0][0], 0.0002);
        Assert.Equal(0.45, shares[0][1], 0.0002);

        // Faith: 90 % of the young, 20 % of the others.
        Assert.Equal((0.3 * 0.9) + (0.7 * 0.2), shares[1][0], 0.0005);
        RuleGroup young = new RuleGroup(RuleGroupKind.All, new VoterRule[] { new RuleIs("tr-a", new[] { "tv-1" }), new RuleIs("tr-f", new[] { "tv-4" }) });
        Assert.Equal(0.27, ElectionRun.ShareWhoCanVote(society, young), 0.0005);
    }

    /// <summary>The same country, counted and followed, has nearly the same ages, faiths and voters 50 years later.</summary>
    [Fact]
    public void Followed_people_change_as_counted_people_do()
    {
        Society few = Small();
        ElectionHistory counted = ElectionRun.Of(few, TestContext.Current.CancellationToken);
        ElectionHistory followed = ElectionRun.Of(WithMore(few, 18), TestContext.Current.CancellationToken);
        for (int t = 0; t < 2; t++)
        {
            for (int cycle = 0; cycle <= 50; cycle += 10)
            {
                for (int value = 0; value < few.Traits[t].Values.Count; value++)
                {
                    Assert.Equal(counted.Traits[t].Shares[cycle][value], followed.Traits[t].Shares[cycle][value], 0.03);
                }
            }
        }

        // Only adults vote: it follows the ages, which change at every cycle.
        Assert.Equal(1 - followed.Traits[0].Shares[50][0], followed.Elections[0].CanVote[50], 0.0001);
        for (int cycle = 0; cycle <= 50; cycle++)
        {
            Assert.Equal(counted.Elections[0].Opinion[cycle][0], followed.Elections[0].Opinion[cycle][0], 0.04);
        }
    }

    /// <summary>Few groups of people: as many rows as groups, never more people than there are.</summary>
    [Fact]
    public void A_village_with_many_traits_keeps_its_people()
    {
        Society village = WithMore(Small() with { People = 300, GroupSize = 1, Growth = -2 }, 18);
        ElectionHistory history = ElectionRun.Of(village, TestContext.Current.CancellationToken);
        Assert.Equal(300, history.People[0]);
        Assert.InRange(history.People[^1], 60, 160);  // 300 less 2 % a year: 109
    }

    /// <summary>One person in 200 is noble, by birth: three centuries later there still are nobles, from a third to twice as many.</summary>
    [Fact]
    public void A_small_nobility_does_not_vanish()
    {
        TraitValue[] ranks = { new TraitValue("tv-n", "Noble"), new TraitValue("tv-c", "Commoner") };
        Trait rank = new Trait("tr-r", "Rank") { Values = ranks, Starts = NumberTable.Empty.With("|tv-n", 0.5).With("|tv-c", 99.5) };
        Society few = Small() with { End = 1300, Growth = 0, Traits = new[] { Small().Traits[0], rank } };
        for (int seed = 1; seed <= 3; seed++)
        {
            ElectionHistory history = ElectionRun.Of(WithMore(few with { Seed = seed }, 12), TestContext.Current.CancellationToken);
            Assert.InRange(history.Traits[1].Shares[^1][0], 0.0017, 0.01);
        }
    }

    /// <summary>A village of 200 that grows into a town takes new rows: its shares do not hang on its first 200 people only.</summary>
    [Fact]
    public void A_village_that_grows_keeps_its_shares()
    {
        Society village = WithMore(Small() with { People = 400, GroupSize = 1, Growth = 3, End = 1150 }, 12);
        ElectionHistory history = ElectionRun.Of(village, TestContext.Current.CancellationToken);
        Assert.InRange(history.People[^1], 25_000, 45_000);  // 400 * 1.03^150 = 33,700
        ElectionHistory large = ElectionRun.Of(village with { People = 4_000_000, GroupSize = 100 }, TestContext.Current.CancellationToken);
        Assert.Equal(large.Traits[0].Shares[^1][0], history.Traits[0].Shares[^1][0], 0.05);
    }

    // Two traits that change, one party liked by the old gods.
    private static Society Small()
    {
        Trait age = new Trait("tr-a", "Age")
        {
            Change = TraitChange.Ages, Values = new[] { new TraitValue("tv-1", "Young") { Years = 20 }, new TraitValue("tv-2", "Grown") { Years = 25 }, new TraitValue("tv-3", "Old") { Years = 20 } },
            Starts = NumberTable.Empty.With("|tv-1", 30).With("|tv-2", 45).With("|tv-3", 25),
        };
        Trait faith = new Trait("tr-f", "Faith")
        {
            Change = TraitChange.ByChance, Pull = 20, Values = new[] { new TraitValue("tv-4", "Old gods"), new TraitValue("tv-5", "New god") }, StartsVaryWith = "tr-a",
            Starts = NumberTable.Empty.With("tv-1|tv-4", 90).With("tv-1|tv-5", 10).With("tv-2|tv-4", 20).With("tv-2|tv-5", 80).With("tv-3|tv-4", 20).With("tv-3|tv-5", 80),
            Moves = NumberTable.Empty.With("|tv-4|tv-5", 3).With("|tv-5|tv-4", 1),
        };
        ElectionLaw law = new ElectionLaw { TermYears = 5, Seats = 100, WhoVotes = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs("tr-a", new[] { "tv-1" }, isNot: true) }) };
        return new Society("sy-1", "Many")
        {
            Start = 1000, End = 1050, People = 4_000_000, GroupSize = 100, Growth = 1, Seed = 7, Swings = 0, Surprises = 0, Traits = new[] { age, faith },
            Parties = new[] { new Party("pa-1", "Crown"), new Party("pa-2", "Temple") }, Leanings = NumberTable.Empty.With("pa-2|tv-4", 2),
            Elections = new[] { new OfficeElection("el-1", "Diet") { Laws = new[] { law } } },
        };
    }

    // More traits of four values, which nobody cares about.
    private static Society WithMore(Society society, int more)
    {
        List<Trait> traits = new List<Trait>(society.Traits);
        for (int i = 0; i < more; i++)
        {
            int trait = i;
            traits.Add(new Trait("tr-more" + i, "More " + i) { Values = Enumerable.Range(0, 4).Select(value => new TraitValue("tv-more" + trait + "-" + value, "Value " + value)).ToList() });
        }

        return society with { Traits = traits };
    }
}
