// OutcomeWordsTests.cs (tests of subset 1.19 ElectionRuns)
//
// WHAT: the headline of an election says the right thing.

using System.Collections.Generic;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the results in words.</summary>
public sealed class OutcomeWordsTests
{
    /// <summary>One party with a majority governs alone; power then changes hands, against the polls.</summary>
    [Fact]
    public void Headlines_of_a_parliament()
    {
        ElectionOutcome first = Outcome(1904, new[] { new PartyScore("pa-a", 60, 0.6, 60, null), new PartyScore("pa-b", 40, 0.4, 40, null) }, "pa-a");
        ElectionOutcome second = Outcome(1908, new[] { new PartyScore("pa-a", 45, 0.45, 48, 0.55), new PartyScore("pa-b", 55, 0.55, 52, 0.45) }, "pa-b");
        Assert.Equal("Victory for Reds, governing alone: 60 of 100 seats.", Words(0, first, second));
        Assert.Equal("Victory for Blues, governing alone: 52 of 100 seats. Power changes hands. The polls were wrong: they put Reds first.", Words(1, first, second));
    }

    /// <summary>A coalition is named, and a first place in seats without the most votes is told.</summary>
    [Fact]
    public void Headlines_of_a_coalition()
    {
        ElectionOutcome outcome = Outcome(1904, new[] { new PartyScore("pa-a", 45, 0.45, 40, null), new PartyScore("pa-b", 41, 0.41, 48, null), new PartyScore("pa-c", 14, 0.14, 12, null) }, "pa-b", "pa-c");
        Assert.Equal("Blues in the lead, governing with Greens: 60 of 100 seats. Yet Reds got the most votes.", Words(0, outcome));
    }

    /// <summary>A second round gives both shares.</summary>
    [Fact]
    public void Headline_of_a_second_round()
    {
        ElectionOutcome outcome = Outcome(1904, new[] { new PartyScore("pa-a", 45, 0.45, 0, null), new PartyScore("pa-b", 55, 0.55, 1, null) }, "pa-b") with
        {
            Law = new ElectionLaw { Seats = 1, System = VotingSystem.OneWinnerTwoRounds }, SecondRound = new SecondRoundScore("pa-a", "pa-b", 0.48),
        };
        Assert.Equal("Victory for Blues in the second round against Reds, 52.0 % to 48.0 %.", Words(0, outcome));
    }

    private static ElectionOutcome Outcome(double year, PartyScore[] scores, params string[] government)
    {
        return new ElectionOutcome { ElectionId = "el-1", Cycle = 1, Year = year, Law = new ElectionLaw(), Scores = scores, CouldVote = 100, Voted = 100, People = 200, Government = government };
    }

    private static string Words(int index, params ElectionOutcome[] outcomes)
    {
        Society society = new Society("sy-1", "Freeland")
        {
            Parties = new[] { new Party("pa-a", "Reds"), new Party("pa-b", "Blues"), new Party("pa-c", "Greens") },
            Elections = new[] { new OfficeElection("el-1", "Parliament") { Governs = true } },
        };
        ElectionTrack track = new ElectionTrack("el-1", new List<IReadOnlyList<double>>(), new List<double>(), new List<double>(), new List<Poll>(), outcomes);
        return OutcomeWords.Of(new ElectionHistory(society, new List<double> { 1 }, new List<TraitTrack>(), new[] { track }, new List<HistoryEvent>()), track, index);
    }
}
