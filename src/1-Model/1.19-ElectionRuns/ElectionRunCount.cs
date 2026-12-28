// ElectionRunCount.cs
//
// WHAT: another part of the ElectionRun class ("partial class"): what comes out of
// a vote: the seats (SeatCount.cs), who sits (Chamber.cs), who governs
// (Coalition.cs), and who voted what.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The result of a vote (see the file header).</summary>
public sealed partial class ElectionRun
{
    private ElectionOutcome Count(OfficeElection election, ElectionLaw law, int cycle, Ballot ballot, List<Poll> polls, Chamber chamber, Candidates standing)
    {
        double year = ElectionHistory.YearOf(society, cycle);
        int partUp = chamber.PartUp(law);
        SeatsWon won = new SeatCount(society, election, law, ballot, partUp, cycle).Count();
        List<PartWon> renewed = chamber.Put(law, won, year);
        int[] seats = chamber.Seats();
        List<PartyScore> scores = new List<PartyScore>();
        for (int p = 0; p < seats.Length; p++)
        {
            if (society.Parties[p].ExistsAt(year) || seats[p] > 0)
            {
                double share = ballot.Voted == 0 ? 0 : (double)ballot.Votes[p] / ballot.Voted;
                scores.Add(new PartyScore(society.Parties[p].Id, ballot.Votes[p] * society.GroupSize, share, seats[p], Polls.Average(polls, p))
                {
                    Won = won.Seats[p], Electors = law.System == VotingSystem.Electors ? ElectorsOf(won, p) : 0,
                });
            }
        }

        List<int> government = Coalition.Of(society, seats, ballot.Votes);
        for (int p = 0; p < governing.Length && election.Governs; p++)
        {
            governing[p] = government.Contains(p);
        }

        return new ElectionOutcome
        {
            ElectionId = election.Id, Cycle = cycle, Year = year, Law = law, Scores = scores, SecondRound = won.SecondRound,
            Regions = RegionsOf(law, won), Renewed = renewed,
            CouldVote = ballot.CanVote * society.GroupSize, Voted = ballot.Voted * society.GroupSize, People = people.Total * society.GroupSize,
            Elected = standing.Winners(won, law.HasOneWinner ? -1 : RegionTrait(law), partUp, Chamber.PartsOf(law), Luck.For(society.Seed, "who" + election.Id, cycle)),
            NobodyCouldSit = !standing.Exist(),
            Government = government.ConvertAll(p => society.Parties[p].Id), ByTrait = WhoVotedWhat(ballot),
        };
    }

    private static int ElectorsOf(SeatsWon won, int party)
    {
        int electors = 0;
        foreach (int[] region in won.OfRegions!)
        {
            electors += region[party];
        }

        return electors;
    }

    private List<RegionScore> RegionsOf(ElectionLaw law, SeatsWon won)
    {
        List<RegionScore> regions = new List<RegionScore>();
        Trait? trait = society.FindTrait(law.SeatsByTrait);
        for (int region = 0; trait != null && won.OfRegions != null && region < trait.Values.Count; region++)
        {
            regions.Add(new RegionScore(trait.Values[region].Id, won.OfRegions[region]));
        }

        return regions;
    }

    // The votes by value of each trait, in people.
    private List<TraitVotes> WhoVotedWhat(Ballot ballot)
    {
        List<TraitVotes> all = new List<TraitVotes>();
        for (int t = 0; t < society.Traits.Count; t++)
        {
            List<IReadOnlyList<double>> votes = new List<IReadOnlyList<double>>();
            foreach (long[] ofValue in ballot.VotesByValue(t))
            {
                votes.Add(Array.ConvertAll(ofValue, groups => groups * society.GroupSize));
            }

            all.Add(new TraitVotes(society.Traits[t].Id, votes));
        }

        return all;
    }

    private static List<double> SharesOf(long[] counts)
    {
        long total = 0;
        foreach (long count in counts)
        {
            total += count;
        }

        return new List<long>(counts).ConvertAll(count => total == 0 ? 0 : (double)count / total);
    }
}
