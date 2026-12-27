// HardSettingsTests.cs
//
// WHAT: settings a user can type that are easy to get wrong: small regions under
// the threshold, shares that depend on a trait further down the list, a growth
// that no number can hold, a duty to vote in a country that hardly votes.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of difficult settings (see the file header).</summary>
public sealed class HardSettingsTests
{
    /// <summary>A region where every party is below the national threshold still fills its seats.</summary>
    [Fact]
    public void No_seat_is_lost_under_the_threshold()
    {
        Trait region = new Trait("tr-r", "Region")
        {
            Values = new[] { new TraitValue("tv-big", "Big"), new TraitValue("tv-small", "Small") },
            Starts = NumberTable.Empty.With("|tv-big", 97).With("|tv-small", 3),
        };
        ElectionLaw law = new ElectionLaw { TermYears = 4, Seats = 100, System = VotingSystem.Proportional, Threshold = 20, SeatsByTrait = "tr-r", Sharing = SeatSharing.Same };
        Society society = new Society("sy-1", "Twins")
        {
            Start = 1900, End = 1940, Traits = new[] { region }, Elections = new[] { new OfficeElection("el-1", "Senate") { Laws = new[] { law } } },
            Parties = new[] { new Party("pa-1", "National"), new Party("pa-2", "Islanders") },
            Leanings = NumberTable.Empty.With("pa-1|tv-big", 3).With("pa-2|tv-big", -3).With("pa-1|tv-small", -9).With("pa-2|tv-small", 9),
        };
        Assert.All(Run(society).Elections[0].Outcomes, one => Assert.Equal(100, one.Seats));
    }

    /// <summary>The shares of a trait may depend on one that stands after it; two that wait for each other are both read as they stand for everybody.</summary>
    [Fact]
    public void Shares_can_depend_on_a_later_trait()
    {
        Trait faith = new Trait("tr-f", "Faith")
        {
            Values = new[] { new TraitValue("tv-1", "Sun"), new TraitValue("tv-2", "Moon") }, StartsVaryWith = "tr-r",
            Starts = NumberTable.Empty.With("tv-n|tv-1", 100).With("tv-s|tv-2", 100),
        };
        Trait region = new Trait("tr-r", "Region")
        {
            Values = new[] { new TraitValue("tv-n", "North"), new TraitValue("tv-s", "South") }, Starts = NumberTable.Empty.With("|tv-n", 80).With("|tv-s", 20),
        };
        List<double[]> shares = ElectionRun.SharesAtStart(new Society("sy-1", "Two") { Traits = new[] { faith, region } });
        Assert.Equal(0.8, shares[0][0], 6);
        Assert.Equal(0.8, shares[1][0], 6);

        Trait round = region with { StartsVaryWith = "tr-f" };
        Assert.True(SocietyEditing.StartsGoRound(new[] { faith, round }, round, "tr-f"));
        shares = ElectionRun.SharesAtStart(new Society("sy-1", "Two") { Traits = new[] { faith, round } });
        Assert.All(shares, one => Assert.Equal(1, one.Sum(), 6));
    }

    /// <summary>A growth that would overflow is a problem said in words, not a country that empties.</summary>
    [Theory]
    [InlineData(2, 2000)]
    [InlineData(50, 200)]
    public void Too_much_growth_is_refused(double growth, double years)
    {
        Society society = ReadySocieties.Make(0, "Boom", 0, years, 1) with { Growth = growth };
        Assert.Contains(SocietyCheck.Problems(society), problem => problem.Contains("growth", System.StringComparison.Ordinal));
        Assert.Empty(SocietyCheck.Problems(society with { Growth = 0.1 }));
    }

    /// <summary>With a duty to vote, almost everybody votes, even where few would.</summary>
    [Fact]
    public void A_duty_to_vote_works_everywhere()
    {
        Society society = ReadySocieties.Make(3, "Lazy", 1900, 1940, 1) with { Turnout = 5 };
        OfficeElection election = society.Elections[0];
        society = society with { Elections = new[] { election with { Laws = new[] { election.Laws[0] with { Compulsory = true } } } } };
        Assert.All(Run(society).Elections[0].Outcomes, one => Assert.True(one.Voted > 0.93 * one.CouldVote));
    }

    /// <summary>A copy has parties of its own, liked by the same people.</summary>
    [Fact]
    public void A_copy_votes_like_the_first_with_its_own_parties()
    {
        Society society = ReadySocieties.Make(0, "Freeland", 1900, 1940, 1);
        society = society with { Events = new[] { new OpinionEvent("ev-1", 1910, "War", society.Parties[1].Id) } };
        Society copy = SocietyEditing.Copy(society, "Other");
        Assert.Empty(copy.Parties.Select(one => one.Id).Intersect(society.Parties.Select(one => one.Id)));
        Assert.Equal(copy.Parties[1].Id, copy.Events[0].PartyId);
        Assert.Equal(society.Leanings.All.Values.Order(), copy.Leanings.All.Values.Order());
        Assert.Equal(Run(society).Elections[0].Outcomes.Select(one => one.Scores[0].Votes), Run(copy).Elections[0].Outcomes.Select(one => one.Scores[0].Votes));
    }

    private static ElectionHistory Run(Society society)
    {
        return ElectionRun.Of(society, TestContext.Current.CancellationToken);
    }
}
