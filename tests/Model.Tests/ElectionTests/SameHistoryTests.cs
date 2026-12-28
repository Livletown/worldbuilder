// SameHistoryTests.cs
//
// WHAT: runs one society written out in full and compares its elections with
// those noted when the rules of the simulation were made.
//
// IF THIS TEST FAILS, the histories of the maps people already have would change
// with your version. If that is what you want: raise Society.RulesNow, put the
// new seats below, and say it in the step report. It also fails if Windows and
// macOS no longer give the same history (repository rule 7).

using System.Linq;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Guards the histories of existing maps (see the file header).</summary>
public sealed class SameHistoryTests
{
    /// <summary>The seats of 10 elections, one by one.</summary>
    [Fact]
    public void The_same_society_gives_the_same_history_for_ever()
    {
        Trait age = new Trait("tr-a", "Age")
        {
            Change = TraitChange.Ages, Values = new[] { new TraitValue("tv-1", "Young") { Years = 20 }, new TraitValue("tv-2", "Grown") { Years = 25 }, new TraitValue("tv-3", "Old") { Years = 20 } },
            Starts = NumberTable.Empty.With("|tv-1", 30).With("|tv-2", 45).With("|tv-3", 25),
        };
        Trait faith = new Trait("tr-f", "Faith")
        {
            Change = TraitChange.ByChance, Pull = 50, Values = new[] { new TraitValue("tv-4", "Old gods"), new TraitValue("tv-5", "New god") },
            Starts = NumberTable.Empty.With("|tv-4", 70).With("|tv-5", 30), Moves = NumberTable.Empty.With("|tv-4|tv-5", 2).With("|tv-5|tv-4", 1),
        };
        ElectionLaw law = new ElectionLaw
        {
            TermYears = 5, Seats = 100, System = VotingSystem.DistrictsTwoRounds, SeatsByTrait = "tr-f",
            WhoVotes = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs("tr-a", new[] { "tv-1" }, isNot: true) }),
        };
        Society society = new Society("sy-1", "Fixed")
        {
            Rules = 1, Start = 1000, End = 1050, People = 3_000_000, Growth = 0.5, Seed = 42, Traits = new[] { age, faith },
            Parties = new[] { new Party("pa-1", "Crown"), new Party("pa-2", "Towns"), new Party("pa-3", "Temple") },
            Leanings = NumberTable.Empty.With("pa-1|tv-3", 1).With("pa-2|tv-5", 1.5).With("pa-3|tv-4", 1).With("turnout|tv-3", 0.5),
            Elections = new[] { new OfficeElection("el-1", "Diet") { Governs = true, Laws = new[] { law } } },
        };

        ElectionHistory history = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        string seats = string.Join(" ", history.Elections[0].Outcomes.Select(one => string.Join("/", one.Scores.Select(score => score.Seats))));
        Assert.Equal(2, Society.RulesNow);
        Assert.Equal("24/44/32 6/38/56 21/48/31 1/45/54 14/49/37 5/42/53 14/59/27 16/41/43 10/58/32 20/58/22", seats);
    }
}
