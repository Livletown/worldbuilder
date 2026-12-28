// ElectionRunTests.cs
//
// WHAT: checks whole simulations: the ready-made societies run, the same seed
// gives the same history, laws do what they say, and polls never change a vote.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of whole simulations (see the file header).</summary>
public sealed class ElectionRunTests
{
    private static ElectionHistory Run(Society society)
    {
        return ElectionRun.Of(society, TestContext.Current.CancellationToken);
    }

    private static string SeatsOf(ElectionHistory history, int election = 0)
    {
        return string.Join(" ", history.Elections[election].Outcomes.Select(one => string.Join("/", one.Scores.Select(score => score.Seats))));
    }

    private static Society WithLaw(Society society, Func<ElectionLaw, ElectionLaw> change)
    {
        OfficeElection election = society.Elections[0];
        return SocietyEditing.WithElection(society, election with { Laws = election.Laws.Select(change).ToList() });
    }

    /// <summary>Everything a user can start from works at once.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Ready_made_societies_run(int which)
    {
        Society society = ReadySocieties.Make(which, "Valmere", 1900, 2000, 3);
        Assert.Empty(SocietyCheck.Problems(society));
        ElectionHistory history = Run(society);
        Assert.Equal(100, history.LastCycle);
        foreach (ElectionTrack track in history.Elections)
        {
            OfficeElection election = society.FindElection(track.ElectionId)!;
            Assert.NotEmpty(track.Outcomes);
            Assert.Equal(101, track.Opinion.Count);
            Assert.All(track.Opinion, shares => Assert.Equal(1, shares.Sum(), 6));
            Assert.All(track.Outcomes, one => Assert.Equal(election.LawAt(one.Year).Seats, one.Seats));
            Assert.All(track.Outcomes, one => Assert.InRange(one.Voted, 1, one.CouldVote));
            Assert.All(track.Outcomes, one => Assert.True(one.GovernmentSeats * 2 > one.Seats));
            Assert.All(track.Polls, poll => Assert.Equal(1, poll.Shares.Sum(), 6));
        }
    }

    /// <summary>The same number gives the same history, another one gives another.</summary>
    [Fact]
    public void The_seed_decides_everything()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1950, 2030, 7);
        Assert.Equal(SeatsOf(Run(society)), SeatsOf(Run(society)));
        Assert.NotEqual(SeatsOf(Run(society)), SeatsOf(Run(society with { Seed = 8 })));
    }

    /// <summary>Asking more people in polls, or holding one more election, must not change who wins.</summary>
    [Fact]
    public void Polls_and_other_offices_never_change_a_vote()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1950, 2030, 7);
        string seats = SeatsOf(Run(society));
        Assert.Equal(seats, SeatsOf(Run(society with { Institutes = 9, PollSample = 50, PollSlant = 8 })));
        Assert.Equal(seats, SeatsOf(Run(SocietyEditing.WithoutElection(society, society.Elections[1].Id))));
    }

    /// <summary>A reform of a year changes nothing before it.</summary>
    [Fact]
    public void A_reform_changes_only_what_follows()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1950, 2030, 7);
        ElectionLaw old = society.Elections[0].Laws[0];
        ElectionLaw reform = old with { From = 1990, Seats = 77 };
        Society reformed = SocietyEditing.WithElection(society, SocietyEditing.WithLaw(society.Elections[0], null, reform));
        IReadOnlyList<ElectionOutcome> before = Run(society).Elections[0].Outcomes;
        IReadOnlyList<ElectionOutcome> after = Run(reformed).Elections[0].Outcomes;
        for (int i = 0; i < before.Count; i++)
        {
            Assert.Equal(before[i].Year < 1990 ? 300 : 77, after[i].Seats);
            Assert.True(before[i].Year >= 1990 || before[i].Scores.SequenceEqual(after[i].Scores));
        }
    }

    /// <summary>Only those the blocks let vote do it; the share said beforehand is right.</summary>
    [Fact]
    public void Only_those_allowed_vote()
    {
        Society society = ReadySocieties.Make(1, "Valmere", 1820, 1920, 2);
        double said = ElectionRun.ShareWhoCanVote(society, society.Elections[0].Laws[0].WhoVotes);
        Assert.Equal(0.5 * 0.55 * 0.04, said, 6);
        ElectionTrack track = Run(society).Elections[0];
        Assert.Equal(said, track.CanVote[0], 0.001);
        Assert.True(track.CanVote[100] > 0.5);  // after the reforms, all adults

        RuleGroup nobody = new RuleGroup(RuleGroupKind.All, new List<VoterRule>
        {
            new RuleIs(society.Traits[0].Id, new[] { society.Traits[0].Values[0].Id }), new RuleIs(society.Traits[0].Id, new[] { society.Traits[0].Values[1].Id }),
        });
        ElectionOutcome empty = Run(WithLaw(society, law => law with { WhoVotes = nobody })).Elections[0].Outcomes[0];
        Assert.Equal(0, empty.Seats);
        Assert.Empty(empty.Government);
    }

    /// <summary>The three ways of giving more to the strong: threshold, bonus, districts.</summary>
    [Fact]
    public void Laws_change_the_seats_of_the_same_votes()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1950, 2030, 7);
        ElectionOutcome Proportional(double threshold) => Run(WithLaw(society, law => law with { Threshold = threshold })).Elections[0].Outcomes[0];
        ElectionOutcome plain = Proportional(0);
        Assert.All(plain.Scores, score => Assert.Equal(score.Share, score.Seats / 300.0, 0.01));
        double second = plain.Scores.Select(score => score.Share).OrderDescending().ElementAt(1);
        ElectionOutcome high = Proportional((second * 100) + 0.01);
        Assert.Single(high.Scores, score => score.Seats > 0);

        ElectionOutcome bonus = Run(WithLaw(society, law => law with { Threshold = 0, System = VotingSystem.ProportionalWithBonus, Bonus = 50 })).Elections[0].Outcomes[0];
        PartyScore winner = bonus.Scores.MaxBy(score => score.Share)!;
        Assert.InRange(winner.Seats, 150 + (int)(150 * winner.Share) - 2, 150 + (int)(150 * winner.Share) + 3);

        IReadOnlyList<ElectionOutcome> years = Run(WithLaw(society, law => law with { System = VotingSystem.DistrictsOneRound })).Elections[0].Outcomes;
        ElectionOutcome districts = years[0];
        PartyScore first = districts.Scores.MaxBy(score => score.Share)!;
        Assert.Equal(plain.ScoreOf(first.PartyId)!.Share, first.Share, 9);  // the votes are the same

        // The first party receives more than its share. One election can be an exception: the
        // districts are drawn with the ID of the election, which is new each time the test runs.
        // So the average of all the elections of the country is what is looked at.
        double[] gifts = years.Select(year => year.Scores.MaxBy(score => score.Share)!).Select(best => (best.Seats / 300.0) - best.Share).ToArray();
        Assert.True(gifts.Average() > 0.05, "on average, the first party won only " + gifts.Average());
        Assert.Equal(300, districts.Seats);
    }

    /// <summary>With "the same for each", four estates of very different sizes get 30 seats each.</summary>
    [Fact]
    public void Estates_can_have_the_same_number_of_seats()
    {
        Society society = ReadySocieties.Make(2, "Valmere", 1300, 1400, 1);
        Party church = society.Parties[1];
        NumberTable likes = NumberTable.Empty;
        foreach (Party party in society.Parties)
        {
            likes = likes.With(NumberTable.Key(party.Id, society.Traits[0].Values[0].Id), party.Id == church.Id ? 20 : -20);  // the clergy: all for the church
            likes = likes.With(NumberTable.Key(party.Id, ""), party.Id == church.Id ? -10 : 0);                               // the others: never
        }

        ElectionOutcome first = Run(society with { Leanings = likes, Swings = 0, Surprises = 0 }).Elections[0].Outcomes[0];
        Assert.Equal(30, first.ScoreOf(church.Id)!.Seats);
        Assert.True(first.ScoreOf(church.Id)!.Share < 0.2);
    }

    /// <summary>A single winner without half of the votes needs a second round; the seat goes to who wins it.</summary>
    [Fact]
    public void A_single_winner_needs_half_of_the_votes()
    {
        IReadOnlyList<ElectionOutcome> outcomes = Run(ReadySocieties.Make(0, "Valmere", 1950, 2030, 7)).Elections[1].Outcomes;
        Assert.Contains(outcomes, one => one.SecondRound != null);
        foreach (ElectionOutcome one in outcomes)
        {
            Assert.Equal(1, one.Seats);
            PartyScore best = one.Scores.MaxBy(score => score.Share)!;
            Assert.Equal(best.Share <= 0.5, one.SecondRound != null);
            string winner = one.SecondRound == null ? best.PartyId : one.SecondRound.FirstShare >= 0.5 ? one.SecondRound.FirstPartyId : one.SecondRound.SecondPartyId;
            Assert.Equal(1, one.ScoreOf(winner)!.Seats);
            Assert.Equal(winner, Assert.Single(one.Government));
        }
    }

    /// <summary>A written disaster is felt the year it happens, by the people it is about.</summary>
    [Fact]
    public void Written_events_move_opinion()
    {
        Society calm = ReadySocieties.Make(3, "Valmere", 1900, 1950, 1) with { Swings = 0, Surprises = 0, WearOfPower = 0 };
        string party = calm.Parties[0].Id;
        Society troubled = calm with { Events = new[] { new OpinionEvent("ev-1", 1920, "Bread riots", party) { Strength = -3 } } };
        ElectionHistory history = Run(troubled);
        IReadOnlyList<IReadOnlyList<double>> opinion = history.Elections[0].Opinion;
        Assert.Equal(0.5, opinion[19][0], 0.06);
        Assert.InRange(opinion[20][0], 0.05, 0.16);  // 1 to 8
        Assert.True(opinion[30][0] > 0.35);  // it fades
        HistoryEvent written = Assert.Single(history.Events);
        Assert.Equal((1920.0, "Bread riots", true, false), (written.Year, written.Text, written.IsPlanned, written.Helped));
    }

    /// <summary>A party is only voted for while it exists.</summary>
    [Fact]
    public void Parties_come_and_go()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1950, 2030, 7);
        Party green = society.Parties[1];
        ElectionTrack track = Run(SocietyEditing.WithParty(society, green with { From = 1980, Until = 2000 })).Elections[0];
        Assert.Equal(0, track.Opinion[29][1]);
        Assert.True(track.Opinion[30][1] > 0);
        Assert.Equal(0, track.Opinion[50][1]);
        Assert.All(track.Outcomes, one => Assert.Equal(one.Year is >= 1980 and < 2000, one.ScoreOf(green.Id) != null));
    }

    /// <summary>Where voting is a duty, nearly everybody goes.</summary>
    [Fact]
    public void A_duty_to_vote_raises_the_turnout()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1950, 2030, 7);
        Assert.InRange(Run(society).Elections[0].Turnout.Average(), 0.6, 0.8);
        Assert.True(Run(WithLaw(society, law => law with { Compulsory = true })).Elections[0].Turnout.Average() > 0.95);
    }

    /// <summary>What cannot run is said in words, and refused.</summary>
    [Fact]
    public void Problems_are_said_before_running()
    {
        Society empty = new Society("sy-1", "Empty") { Start = 1900, End = 1800, People = 10 };
        List<string> problems = SocietyCheck.Problems(empty);
        Assert.Equal(4, problems.Count);
        Assert.Throws<ArgumentException>(() => Run(empty));
        Assert.Contains(SocietyCheck.Problems(ReadySocieties.Make(0, "X", 0, 5000, 1)), one => one.Contains("2000 cycles", StringComparison.Ordinal));
        Assert.Equal(10, SocietyCheck.Cycles(empty with { End = 1901, CycleYears = 0.1 }));
    }
}
