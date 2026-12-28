// ThroneVoteTests.cs
//
// WHAT: the event "Election" whose winner comes from the election simulator
// (ThroneVotes.cs, DecidedEvents.cs, subset 1.22).

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class ThroneVoteTests
{
    private const string King = "fn-king";

    private static CharacterBook Empty { get; } = CharacterBook.Empty.WithFunction(new StateFunction(King, "st-a", "King"));

    // Its first election is the parliament (every 4 years), its second the president (every 5 years).
    private static Society Country { get; } = ReadySocieties.Make(0, "Norland", 1000, 1200, 7);

    private static ThroneVotes Votes { get; } = new ThroneVotes(new[] { Country });

    private static ThroneEvent Election(double year, int election, params VoteCamp[] camps)
    {
        return ThroneEvent.Of(ThroneEventKind.Election, year) with
        {
            Taker = ThroneTaker.ElectionWinner,
            Vote = new ThroneVote(Country.Id, Country.Elections[election].Id, camps),
        };
    }

    private static ThroneRequest Ask(CharacterBook book, params ThroneEvent[] events)
    {
        LineSettings settings = new LineSettings(LineageSettings.Medieval, NameLibrary.Empty, null, new SuccessionLaw(), PeopleAround.SpousesAndChildren);
        return new ThroneRequest(book, new ThronePlan(King, 1000, 1200) { Events = events }, settings, 3) { Votes = Votes };
    }

    private static ThroneHistory Make(ThroneRequest request)
    {
        return ThroneMaker.Make(request, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Whoever_stands_for_the_party_that_wins_takes_the_throne()
    {
        ThroneEvent asked = Election(1103, 1);
        string winner = Votes.Hold(asked.Vote!, 1103, TestContext.Current.CancellationToken).WinnerId!;
        VoteCamp[] camps = Country.Parties.Select(party => new VoteCamp(party.Id, ThroneTaker.NewDynasty) { NewDynastyName = "House of " + party.Name }).ToArray();
        asked = Election(1103, 1, camps);

        ThroneHistory history = Make(Ask(Empty, asked));

        EventOutcome outcome = Assert.Single(history.Outcomes);
        Assert.Same(asked, outcome.Event);  // the window finds its row again
        Assert.True(outcome.Worked, outcome.Words);
        Assert.StartsWith("Victory for " + Country.FindParty(winner)!.Name, outcome.Words, System.StringComparison.Ordinal);
        Assert.Contains("is elected", outcome.Words, System.StringComparison.Ordinal);
        Assert.Equal(winner, outcome.Vote!.WinnerId);
        Character elected = history.Preview.Find(history.Spans.Single(span => span.Rules && span.From == 1103).PersonId)!;
        Assert.Equal("House of " + Country.FindParty(winner)!.Name, history.Preview.FindLineage(elected.LineageId)!.Name);
    }

    [Fact]
    public void In_the_year_of_an_election_of_the_simulator_its_own_result_is_taken()
    {
        ElectionHistory alone = ElectionRun.Of(Country, TestContext.Current.CancellationToken);
        IReadOnlyList<ElectionOutcome> outcomes = alone.TrackOf(Country.Elections[1].Id)!.Outcomes;
        foreach (ElectionOutcome expected in outcomes.Take(12))
        {
            VoteResult vote = Votes.Hold(Election(expected.Year, 1).Vote!, expected.Year, TestContext.Current.CancellationToken);
            Assert.Equal(expected.Government[0], vote.WinnerId);
            Assert.Equal(expected.Scores.Select(score => score.Votes), vote.Outcome.Scores.Select(score => score.Votes));
        }
    }

    [Fact]
    public void With_cycles_of_half_a_year_the_election_later_in_the_year_counts()
    {
        Society halves = Country with { Start = 1000.5, End = 1060.5, CycleYears = 0.5 };  // presidents in 1005.5, 1010.5...
        IReadOnlyList<ElectionOutcome> outcomes = ElectionRun.Of(halves, TestContext.Current.CancellationToken).TrackOf(halves.Elections[1].Id)!.Outcomes;
        ThroneVotes votes = new ThroneVotes(new[] { halves });
        foreach (ElectionOutcome expected in outcomes.Take(6))
        {
            VoteResult vote = votes.Hold(Election(1103, 1).Vote!, System.Math.Floor(expected.Year), TestContext.Current.CancellationToken);
            Assert.Equal((expected.Year, expected.Government[0]), (vote.Outcome.Year, vote.WinnerId));
        }
    }

    [Fact]
    public void Out_of_turn_the_votes_are_close_to_the_opinion_of_that_year()
    {
        ElectionHistory alone = ElectionRun.Of(Country, TestContext.Current.CancellationToken);
        foreach (int year in new[] { 1003, 1052, 1103, 1187 })
        {
            VoteResult vote = Votes.Hold(Election(year, 1).Vote!, year, TestContext.Current.CancellationToken);
            Assert.Equal(year, vote.Outcome.Year, 3);
            IReadOnlyList<double> opinion = alone.TrackOf(Country.Elections[1].Id)!.Opinion[vote.Outcome.Cycle];
            for (int p = 0; p < Country.Parties.Count; p++)
            {
                double share = vote.Outcome.ScoreOf(Country.Parties[p].Id)?.Share ?? 0;
                Assert.InRange(share, opinion[p] - 0.2, opinion[p] + 0.2);
            }
        }
    }

    [Fact]
    public void A_parliament_can_give_the_throne_too_by_one_vote_for_one_winner()
    {
        VoteResult vote = Votes.Hold(Election(1104, 0).Vote!, 1104, TestContext.Current.CancellationToken);
        Assert.Equal(1, vote.Outcome.Seats);
        Assert.NotNull(vote.WinnerId);
    }

    [Fact]
    public void Impossible_votes_are_explained()
    {
        ThroneEvent good = Election(1103, 1);
        ThroneRequest request = Ask(Empty, good);
        Assert.Null(ThroneCheck.Problem(request, good));
        Assert.Contains("no country yet", ThroneCheck.Problem(request with { Votes = ThroneVotes.None }, good), System.StringComparison.Ordinal);
        ThroneEvent unsaid = good with { Vote = null };
        Assert.Contains("Choose an election", ThroneCheck.Problem(Ask(Empty, unsaid), unsaid), System.StringComparison.Ordinal);

        ThroneVotes later = new ThroneVotes(new[] { Country with { Start = 1150 } });
        Assert.Contains("from 11", ThroneCheck.Problem(request with { Votes = later }, good), System.StringComparison.Ordinal);

        ThroneEvent nobody = Election(1103, 1, new VoteCamp(Country.Parties[0].Id, ThroneTaker.PersonOfMap));
        Assert.Equal("Choose who stands for " + Country.Parties[0].Name + ".", ThroneCheck.Problem(Ask(Empty, nobody), nobody));
    }

    [Fact]
    public void When_nobody_votes_the_event_fails_and_the_history_goes_on()
    {
        RuleGroup nobody = new RuleGroup(RuleGroupKind.None, new List<VoterRule> { new RuleIs(Country.Traits[0].Id, Country.Traits[0].Values.Select(value => value.Id)) });
        List<OfficeElection> elections = Country.Elections.Select(one => one with
        {
            Laws = one.Laws.Select(law => law with { WhoVotes = nobody }).ToList(),
        }).ToList();
        ThroneRequest request = Ask(Empty, Election(1103, 1)) with { Votes = new ThroneVotes(new[] { Country with { Elections = elections } }) };

        ThroneHistory history = Make(request);

        EventOutcome outcome = Assert.Single(history.Outcomes);
        Assert.False(outcome.Worked);
        Assert.StartsWith("Nobody could vote.", outcome.Words, System.StringComparison.Ordinal);
        Assert.Equal(1200, history.Spans.Where(span => span.Rules).Max(span => span.Until));
    }

    [Fact]
    public void The_same_boxes_read_twice_give_equal_events()
    {
        Assert.Equal(Election(1103, 1, new VoteCamp("a", ThroneTaker.Relative)), Election(1103, 1, new VoteCamp("a", ThroneTaker.Relative)));
        Assert.NotEqual(Election(1103, 1, new VoteCamp("a", ThroneTaker.Relative)), Election(1103, 1, new VoteCamp("a", ThroneTaker.LawfulHeir)));
    }

    [Fact]
    public void The_election_tied_to_the_office_is_proposed_first()
    {
        Society tied = Country with { Elections = new[] { Country.Elections[0], Country.Elections[1] with { OfficeId = King } } };
        ThroneVotes votes = new ThroneVotes(new[] { tied });
        Assert.True(votes.HasOwn(King));
        Assert.Equal(tied.Elections[1].Id, votes.Usual(King)!.ElectionId);
        Assert.Equal(tied.Elections[0].Id, votes.Usual("fn-other")!.ElectionId);
    }
}
