// SubstateElectionsTests.cs (tests of subsets 1.19 and 1.20)
//
// WHAT: elections held substate by substate, as in the United States: a president
// chosen by electors, a senate with two seats per substate and a third of them
// renewed every two years; then seats drawn by lot, and seats written by the user.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of elections by substate (see the file header).</summary>
public sealed class SubstateElectionsTests
{
    /// <summary>Each substate is a value with its share of the people; a county counts for the substate above it.</summary>
    [Fact]
    public void Substates_become_a_trait()
    {
        AttributeBook book = FederationMap.Attributes();
        List<TraitSource> sources = Substates.Sources(book, FederationMap.StateId);
        Assert.Equal(new[] { "Substates", "Substates, level 2" }, sources.ConvertAll(source => source.Name));

        Society society = FederationMap.Country();
        Trait trait = society.Traits[0];
        Assert.Same(trait, Substates.TraitIn(book, society));
        Assert.Equal(FederationMap.Under.Order(), trait.Values.Select(value => value.Id).Order());
        Assert.Equal(100, trait.Values.Sum(value => trait.Starts.Of(NumberTable.Key("", value.Id))), 0);
        List<string> provinces = StateOnMap.ProvincesOf(book, FederationMap.StateId);
        Assert.Equal(FederationMap.Under[0], StateOnMap.ValueIdIn(book, trait, provinces[0]));

        // The cultures are counted inside each substate, and the parties are those of the cultures.
        Assert.Equal(trait.Id, society.Traits[1].StartsVaryWith);
        Assert.DoesNotContain(society.Parties, party => party.Name.StartsWith("st-", StringComparison.Ordinal));
        Assert.Contains(trait.Values, value => society.Parties.Any(party => society.Leanings.Of(NumberTable.Key(party.Id, value.Id)) != 0));

        // One level deeper, the county stands beside the substates that have nothing under them.
        Trait deep = StateOnMap.MakeTrait(book, sources[1], provinces, provinces.ConvertAll(_ => 1.0), null);
        Assert.Equal(5, deep.Values.Count);
        Assert.Equal(FederationMap.County, StateOnMap.ValueIdIn(book, deep, provinces[0]));
    }

    /// <summary>A president: 2 electors for each substate and the others by people, all for the first party there.</summary>
    [Fact]
    public void A_president_is_chosen_by_electors()
    {
        ElectionTrack track = Run(new ElectionLaw { System = VotingSystem.Electors, Seats = 1, TermYears = 4, ElectorCount = 50, SeatsForEach = 2 });
        foreach (ElectionOutcome outcome in track.Outcomes)
        {
            Assert.Equal(1, outcome.Seats);
            Assert.Equal(50, outcome.Scores.Sum(score => score.Electors));
            Assert.Equal(4, outcome.Regions.Count);
            Assert.All(outcome.Regions, region => Assert.Single(region.Seats, seats => seats > 0));
            Assert.All(outcome.Regions, region => Assert.True(region.Seats.Sum() >= 2));
            PartyScore winner = outcome.Scores.Single(score => score.Seats == 1);
            Assert.Equal(outcome.Scores.Max(score => score.Electors), winner.Electors);
        }

        // The substates do not all vote for the same party every time.
        Assert.Contains(track.Outcomes, outcome => outcome.Regions.Select(region => region.Seats.ToList().FindIndex(seats => seats > 0)).Distinct().Count() > 1);
    }

    /// <summary>A senate: two seats per substate; the first election fills all, then a third is renewed every two years.</summary>
    [Fact]
    public void A_senate_is_renewed_by_thirds()
    {
        ElectionTrack track = Run(Senate());
        Assert.False(track.Outcomes[0].RenewsOnlyAPart);
        Assert.Equal(8, track.Outcomes[0].SeatsRenewed);
        int[] renewed = track.Outcomes.Skip(1).Take(3).Select(outcome => outcome.SeatsRenewed).ToArray();
        Assert.Equal(8, renewed.Sum());
        for (int i = 1; i < track.Outcomes.Count; i++)
        {
            ElectionOutcome outcome = track.Outcomes[i];
            Assert.Equal(8, outcome.Seats);
            Assert.Equal((i - 1) % 3, Assert.Single(outcome.Renewed).Part);
            Assert.All(outcome.Regions, region => Assert.True(region.Seats.Sum() <= 1));  // never both senators of a substate
            int moved = outcome.Scores.Sum(score => Math.Abs(score.Seats - (track.Outcomes[i - 1].ScoreOf(score.PartyId)?.Seats ?? 0)));
            Assert.True(moved <= 2 * outcome.SeatsRenewed);
        }
    }

    /// <summary>Those elected for six years sit six years: at any date, eight people, of the right parties.</summary>
    [Fact]
    public void Terms_follow_the_part_renewed()
    {
        ElectionHistory history = RunAll(Senate());
        List<SeatTerm> terms = SeatTerms.Of(history.Society, history.Elections[0], new ResultsChoice());
        foreach (ElectionOutcome outcome in history.Elections[0].Outcomes)
        {
            List<SeatTerm> now = terms.FindAll(term => term.Start <= outcome.Year && term.End > outcome.Year);
            foreach (PartyScore score in outcome.Scores)
            {
                Assert.Equal(score.Seats, now.Sum(term => term.Seats.Single(seats => seats.Key == score.PartyId).Value));
            }
        }

        Assert.Equal(new double[] { 2, 4, 6 }, terms.GetRange(0, 3).ConvertAll(term => term.End - term.Start));
        Assert.All(terms.Skip(3), term => Assert.Equal(6, term.End - term.Start));
        Assert.Equal(5, new[] { 0, 1, 2 }.Sum(part => new SeatTerm(0, 1, part, 3, terms[0].Seats, terms[0].Outcome).TakenHere(5)));

        // Put on the map for one year, the office still has all its members.
        double year = history.Elections[0].Outcomes[5].Year;
        List<SeatTerm> only = SeatTerms.Of(history.Society, history.Elections[0], new ResultsChoice { OnlyYear = year });
        Assert.Equal(8, only.Sum(term => term.Seats.Sum(seats => seats.Value)));
    }

    /// <summary>A reform that changes the number of parts fills every seat again.</summary>
    [Fact]
    public void A_reform_of_the_parts_renews_everything()
    {
        Society society = FederationMap.Country();
        ElectionLaw first = Senate() with { SeatsByTrait = society.Traits[0].Id };
        ElectionLaw second = first with { From = 1951, Parts = 1, TermYears = 5 };
        OfficeElection senate = new OfficeElection("el-1", "Senate") { Laws = new[] { first, second } };
        ElectionTrack track = ElectionRun.Of(society with { Elections = new[] { senate } }, TestContext.Current.CancellationToken).Elections[0];
        Assert.All(track.Outcomes.Where(outcome => outcome.Year >= 1951), outcome => Assert.Equal(8, outcome.SeatsRenewed));
        List<SeatTerm> terms = SeatTerms.Of(society, track, new ResultsChoice());
        double reform = track.Outcomes.First(outcome => outcome.Year >= 1951).Year;
        Assert.DoesNotContain(terms, term => term.Start < reform && term.End > reform);
    }

    /// <summary>The numbers written for each substate are followed, whatever its people.</summary>
    [Fact]
    public void Seats_written_by_the_user_are_followed()
    {
        Society society = FederationMap.Country();
        NumberTable seats = NumberTable.Empty.With("st-one", 5).With("st-two", 1).With("st-three", 3);
        ElectionTrack track = Run(new ElectionLaw { Seats = 9, Sharing = SeatSharing.Chosen, SeatsOf = seats });
        Assert.All(track.Outcomes, outcome => Assert.All(outcome.Regions, region => Assert.Equal(seats.Of(region.ValueId), region.Seats.Sum())));

        ElectionTrack president = Run(new ElectionLaw { System = VotingSystem.Electors, Seats = 1, Sharing = SeatSharing.Chosen, SeatsOf = seats, ElectorCount = 700 });
        Assert.All(president.Outcomes, outcome => Assert.Equal(9, outcome.Scores.Sum(score => score.Electors)));
        Assert.Equal(0, SocietyEditing.WithoutValue(society with { Elections = new[] { new OfficeElection("el-1", "x") { Laws = new[] { new ElectionLaw { SeatsOf = seats } } } } },
            society.Traits[0].Id, "st-one").Elections[0].Laws[0].SeatsOf.Of("st-one"));
    }

    /// <summary>By lot, parties sit about as often as they have friends, and small ones sometimes have luck.</summary>
    [Fact]
    public void Seats_can_be_drawn_by_lot()
    {
        ElectionTrack track = Run(new ElectionLaw { System = VotingSystem.ByLot, Seats = 500, TermYears = 1, Sharing = SeatSharing.Same });
        foreach (PartyScore score in track.Outcomes[0].Scores)
        {
            double seats = track.Outcomes.Average(outcome => outcome.ScoreOf(score.PartyId)!.Seats / 500.0);
            double votes = track.Outcomes.Average(outcome => outcome.ScoreOf(score.PartyId)!.Share);
            Assert.InRange(seats - votes, -0.08, 0.08);  // each substate has the same seats, whatever its people
        }

        Assert.All(track.Outcomes, outcome => Assert.All(outcome.Regions, region => Assert.Equal(125, region.Seats.Sum())));
        ElectionTrack one = Run(new ElectionLaw { System = VotingSystem.ByLot, Seats = 1, TermYears = 1 }, false);
        Assert.All(one.Outcomes, outcome => Assert.Equal(1, outcome.Seats));
        Assert.True(one.Outcomes.Select(outcome => outcome.Government[0]).Distinct().Count() > 1);
    }

    /// <summary>One seat and several seats have their own systems; the regions and the lot are kept from one to the other.</summary>
    [Fact]
    public void Systems_fit_the_number_of_seats()
    {
        Assert.Equal(VotingSystem.RegionsFirst, new ElectionLaw { System = VotingSystem.Electors, Seats = 1 }.ForSeats(100).System);
        Assert.Equal(VotingSystem.Electors, new ElectionLaw { System = VotingSystem.RegionsFirst }.ForSeats(1).System);
        Assert.Equal(VotingSystem.ByLot, new ElectionLaw { System = VotingSystem.ByLot }.ForSeats(1).System);
    }

    private static ElectionLaw Senate()
    {
        return new ElectionLaw { System = VotingSystem.RegionsFirst, Seats = 8, TermYears = 2, Parts = 3, Sharing = SeatSharing.Same };
    }

    private static ElectionTrack Run(ElectionLaw law, bool bySubstate = true)
    {
        return RunAll(law, bySubstate).Elections[0];
    }

    private static ElectionHistory RunAll(ElectionLaw law, bool bySubstate = true)
    {
        Society society = FederationMap.Country();
        law = law with { SeatsByTrait = bySubstate ? society.Traits[0].Id : null };
        OfficeElection election = new OfficeElection("el-1", "Office") { Governs = true, Laws = new[] { law } };
        return ElectionRun.Of(society with { Elections = new[] { election } }, TestContext.Current.CancellationToken);
    }
}
