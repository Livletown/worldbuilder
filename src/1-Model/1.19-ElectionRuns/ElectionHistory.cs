// ElectionHistory.cs
//
// WHAT: everything a simulation gives, cycle by cycle, for the window to draw:
// the people, the true opinion, the published polls, the events, the elections.
// Cycle 0 is the start; cycle 1 is one CycleYears later, and so on.
//
// TWO KINDS OF POLLS (the project owner's request): the TRUE opinion
// (ElectionTrack.Opinion) is what would come out if everybody voted that day;
// nobody in the world knows it. A PUBLISHED poll (Poll) is what an institute
// says after asking a few people, with its errors.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>An event that moved opinion.</summary>
/// <param name="Cycle">The cycle.</param>
/// <param name="Year">The year.</param>
/// <param name="Text">What happened, such as "Scandal: Liberals".</param>
/// <param name="PartyId">The party it helped or harmed.</param>
/// <param name="Helped">True when it helped.</param>
/// <param name="IsPlanned">True when the user wrote it, false when the simulation made it up.</param>
public sealed record HistoryEvent(int Cycle, double Year, string Text, string PartyId, bool Helped, bool IsPlanned);

/// <summary>A published poll.</summary>
/// <param name="Cycle">The cycle.</param>
/// <param name="Institute">Which institute, from 0 on.</param>
/// <param name="Shares">What it says each party would get, from 0 to 1, in the order of the parties.</param>
public sealed record Poll(int Cycle, int Institute, IReadOnlyList<double> Shares);

/// <summary>What one party got in an election.</summary>
/// <param name="PartyId">The party.</param>
/// <param name="Votes">The number of people who voted for it (in the first round).</param>
/// <param name="Share">Its share of the votes, from 0 to 1.</param>
/// <param name="Seats">Its seats.</param>
/// <param name="Polled">What the last polls said on average, from 0 to 1; null when there was none.</param>
public sealed record PartyScore(string PartyId, double Votes, double Share, int Seats, double? Polled)
{
    /// <summary>The seats won in this very election: fewer than <see cref="Seats"/> when only a part of them was renewed.</summary>
    public int Won { get; init; } = Seats;

    /// <summary>The electors won, when electors choose the winner (VotingSystem.Electors); else 0.</summary>
    public int Electors { get; init; }
}

/// <summary>The second round of an election with one winner.</summary>
/// <param name="FirstPartyId">Who came first in the first round.</param>
/// <param name="SecondPartyId">Who came second.</param>
/// <param name="FirstShare">The share of the one who came first, from 0 to 1, in the second round.</param>
public sealed record SecondRoundScore(string FirstPartyId, string SecondPartyId, double FirstShare);

/// <summary>How the people of each value of one trait voted in an election.</summary>
/// <param name="TraitId">The trait. Example: Religion.</param>
/// <param name="Votes">People, for each value of the trait, then for each party (all of the society's, in its order).</param>
public sealed record TraitVotes(string TraitId, IReadOnlyList<IReadOnlyList<double>> Votes)
{
    /// <summary>
    /// How much this trait divides the voters: the part of them who would have to vote for another party for all its
    /// values to vote alike. The "index of dissimilarity" (Otis and Beverly Duncan, 1955), for several groups and parties.
    /// </summary>
    /// <returns>0 when all its values vote alike, near 1 when each value has its own party.</returns>
    public double Division()
    {
        double all = 0;
        List<double> ofParty = new List<double>();
        foreach (IReadOnlyList<double> votes in Votes)
        {
            for (int p = 0; p < votes.Count; p++)
            {
                if (p == ofParty.Count)
                {
                    ofParty.Add(0);
                }

                ofParty[p] += votes[p];
                all += votes[p];
            }
        }

        double misplaced = 0;
        foreach (IReadOnlyList<double> votes in Votes)
        {
            double ofValue = 0;
            foreach (double count in votes)
            {
                ofValue += count;
            }

            for (int p = 0; p < votes.Count && all > 0; p++)
            {
                misplaced += System.Math.Abs(votes[p] - (ofValue * ofParty[p] / all));
            }
        }

        return all <= 0 ? 0 : misplaced / 2 / all;  // divided by 2: each misplaced voter is missing once and too many once
    }
}

/// <summary>One election that was held.</summary>
public sealed record ElectionOutcome
{
    /// <summary>The election (its office).</summary>
    public required string ElectionId { get; init; }

    /// <summary>The cycle.</summary>
    public required int Cycle { get; init; }

    /// <summary>The year.</summary>
    public required double Year { get; init; }

    /// <summary>The law that was in force.</summary>
    public required ElectionLaw Law { get; init; }

    /// <summary>The parties, in the society's order; those that did not exist are not there, unless they still have seats.</summary>
    public required IReadOnlyList<PartyScore> Scores { get; init; }

    /// <summary>How many people could vote.</summary>
    public required double CouldVote { get; init; }

    /// <summary>How many voted.</summary>
    public required double Voted { get; init; }

    /// <summary>How many people lived there.</summary>
    public required double People { get; init; }

    /// <summary>The second round, for a single winner; null when there was none.</summary>
    public SecondRoundScore? SecondRound { get; init; }

    /// <summary>What each region gave, in the order of its trait; empty when the seats are counted for the whole country.</summary>
    public IReadOnlyList<RegionScore> Regions { get; init; } = new List<RegionScore>();

    /// <summary>The parts of the seats renewed: one, or all of them at the first election and when there are no parts.</summary>
    public IReadOnlyList<PartWon> Renewed { get; init; } = new List<PartWon>();

    /// <summary>The people elected this time (Candidates.cs).</summary>
    public IReadOnlyList<ElectedGroup> Elected { get; init; } = new List<ElectedGroup>();

    /// <summary>True when the law let nobody sit: the seats then went to anybody.</summary>
    public bool NobodyCouldSit { get; init; }

    /// <summary>In how many parts the seats are renewed; 1 when all of them are, at every election.</summary>
    public int Parts
    {
        get { return Chamber.PartsOf(Law); }
    }

    /// <summary>True when only some of the seats were renewed.</summary>
    public bool RenewsOnlyAPart
    {
        get { return Renewed.Count > 0 && Renewed.Count < Parts; }
    }

    /// <summary>How many seats were renewed.</summary>
    public int SeatsRenewed
    {
        get
        {
            int seats = 0;
            foreach (PartWon part in Renewed)
            {
                foreach (int ofParty in part.Seats)
                {
                    seats += ofParty;
                }
            }

            return seats;
        }
    }

    /// <summary>Who voted what: the votes of each value of each trait, in the order of the traits.</summary>
    public IReadOnlyList<TraitVotes> ByTrait { get; init; } = new List<TraitVotes>();

    /// <summary>The parties that govern after it (Coalition.cs), the first one leads; for a single winner, the winner.</summary>
    public required IReadOnlyList<string> Government { get; init; }

    /// <summary>The score of a party.</summary>
    /// <param name="partyId">The party.</param>
    /// <returns>The score, or null when it did not take part.</returns>
    public PartyScore? ScoreOf(string partyId)
    {
        return new List<PartyScore>(Scores).Find(score => score.PartyId == partyId);
    }

    /// <summary>How many seats were given.</summary>
    public int Seats
    {
        get
        {
            int seats = 0;
            foreach (PartyScore score in Scores)
            {
                seats += score.Seats;
            }

            return seats;
        }
    }

    /// <summary>How many seats the government has.</summary>
    public int GovernmentSeats
    {
        get
        {
            int seats = 0;
            foreach (string partyId in Government)
            {
                seats += ScoreOf(partyId)?.Seats ?? 0;
            }

            return seats;
        }
    }
}

/// <summary>What happened to one election (one office) over the whole history.</summary>
/// <param name="ElectionId">The election.</param>
/// <param name="Opinion">The true opinion: for each cycle, the share of each party from 0 to 1, in the order of the parties.</param>
/// <param name="CanVote">For each cycle, the share of the people who can vote, from 0 to 1.</param>
/// <param name="Turnout">For each cycle, the share of those who can vote who would do it, from 0 to 1.</param>
/// <param name="Polls">The published polls, in the order of time.</param>
/// <param name="Outcomes">The elections held, in the order of time.</param>
public sealed record ElectionTrack(string ElectionId, IReadOnlyList<IReadOnlyList<double>> Opinion, IReadOnlyList<double> CanVote,
    IReadOnlyList<double> Turnout, IReadOnlyList<Poll> Polls, IReadOnlyList<ElectionOutcome> Outcomes);

/// <summary>What one trait looked like over the whole history.</summary>
/// <param name="TraitId">The trait.</param>
/// <param name="Shares">For each cycle, the share of each value from 0 to 1, in the order of the values.</param>
public sealed record TraitTrack(string TraitId, IReadOnlyList<IReadOnlyList<double>> Shares);

/// <summary>A whole simulation (see the file header).</summary>
public sealed class ElectionHistory
{
    /// <summary>Creates the history.</summary>
    /// <param name="society">What was simulated.</param>
    /// <param name="people">For each cycle, how many people there were.</param>
    /// <param name="traits">The traits over time, in the order of the society's traits.</param>
    /// <param name="elections">The elections over time, in the order of the society's elections.</param>
    /// <param name="events">The events, in the order of time.</param>
    public ElectionHistory(Society society, IReadOnlyList<double> people, IReadOnlyList<TraitTrack> traits, IReadOnlyList<ElectionTrack> elections, IReadOnlyList<HistoryEvent> events)
    {
        ArgumentNullException.ThrowIfNull(society);
        Society = society;
        People = people;
        Traits = traits;
        Elections = elections;
        Events = events;
    }

    /// <summary>What was simulated.</summary>
    public Society Society { get; }

    /// <summary>For each cycle, how many people there were.</summary>
    public IReadOnlyList<double> People { get; }

    /// <summary>The traits over time.</summary>
    public IReadOnlyList<TraitTrack> Traits { get; }

    /// <summary>The elections over time.</summary>
    public IReadOnlyList<ElectionTrack> Elections { get; }

    /// <summary>The events, in the order of time.</summary>
    public IReadOnlyList<HistoryEvent> Events { get; }

    /// <summary>The number of the last cycle.</summary>
    public int LastCycle
    {
        get { return People.Count - 1; }
    }

    /// <summary>The year of a cycle.</summary>
    /// <param name="cycle">The cycle.</param>
    /// <returns>The year.</returns>
    public double YearOf(int cycle)
    {
        return YearOf(Society, cycle);
    }

    /// <summary>The year of a cycle of a society.</summary>
    /// <param name="society">The society.</param>
    /// <param name="cycle">The cycle.</param>
    /// <returns>The year, without the dust of adding 0.1 many times (1900.3000000000002).</returns>
    public static double YearOf(Society society, int cycle)
    {
        ArgumentNullException.ThrowIfNull(society);
        return Math.Round(society.Start + (cycle * society.CycleYears), 6);
    }

    /// <summary>What happened to one election.</summary>
    /// <param name="electionId">Its ID.</param>
    /// <returns>The track, or null.</returns>
    public ElectionTrack? TrackOf(string? electionId)
    {
        return new List<ElectionTrack>(Elections).Find(track => track.ElectionId == electionId);
    }
}
