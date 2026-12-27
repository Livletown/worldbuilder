// SeatCount.cs
//
// WHAT: turns the votes of an election into seats, by its law
// (ElectionLaw.System).
//
// THE STEPS for several seats: the seats are first shared between the regions
// (or estates); then, in each region, in proportion to its votes, or district
// by district. The threshold and the bonus look at the whole country.

using System;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>From votes to seats (see the file header).</summary>
internal static class SeatCount
{
    /// <summary>Counts the seats.</summary>
    /// <param name="society">The society.</param>
    /// <param name="election">The election.</param>
    /// <param name="law">The law in force.</param>
    /// <param name="ballot">The votes.</param>
    /// <returns>The seats of each party, and the second round of a single winner (null without one).</returns>
    public static (int[] Seats, SecondRoundScore? SecondRound) Of(Society society, OfficeElection election, ElectionLaw law, Ballot ballot)
    {
        if (law.HasOneWinner)
        {
            return OneWinner(society, ballot, law.System == VotingSystem.OneWinnerTwoRounds);
        }

        int seats = Math.Clamp(law.Seats, 1, ElectionLaw.MostSeats);
        int[] won = new int[society.Parties.Count];
        if (law.System == VotingSystem.ProportionalWithBonus)
        {
            int first = Districts.FirstTwo(AsNumbers(ballot.Votes)).First;
            int bonus = first < 0 ? 0 : (int)Math.Round(seats * Math.Clamp(law.Bonus, 0, 100) / 100);
            if (first >= 0)
            {
                won[first] = bonus;
            }

            seats -= bonus;
        }

        int[] ofRegion = SeatsOfRegions(law, ballot, seats);
        Districts districts = new Districts(society, election, ballot);
        for (int region = 0; region < ofRegion.Length; region++)
        {
            bool inDistricts = law.System == VotingSystem.DistrictsOneRound || law.System == VotingSystem.DistrictsTwoRounds;
            int[] here = inDistricts
                ? districts.SeatsIn(region, ofRegion[region], law.System == VotingSystem.DistrictsTwoRounds)
                : SeatShares.ForParties(AboveThreshold(ballot, region, law.Threshold), ofRegion[region]);
            for (int p = 0; p < won.Length; p++)
            {
                won[p] += here[p];
            }
        }

        return (won, null);
    }

    private static (int[] Seats, SecondRoundScore? SecondRound) OneWinner(Society society, Ballot ballot, bool twoRounds)
    {
        int[] won = new int[society.Parties.Count];
        (int first, int second) = Districts.FirstTwo(AsNumbers(ballot.Votes));
        if (first < 0)
        {
            return (won, null);  // nobody voted: the office stays empty
        }

        if (!twoRounds || second < 0 || ballot.Votes[first] * 2 > ballot.Voted)
        {
            won[first] = 1;
            return (won, null);
        }

        double share = ballot.SecondRound(-1, first, second);
        won[share >= 0.5 ? first : second] = 1;
        return (won, new SecondRoundScore(society.Parties[first].Id, society.Parties[second].Id, share));
    }

    private static int[] SeatsOfRegions(ElectionLaw law, Ballot ballot, int seats)
    {
        double[] weights = new double[ballot.PeopleOfRegion.Length];
        for (int region = 0; region < weights.Length; region++)
        {
            long voted = 0;
            foreach (long votes in ballot.VotesOfRegion[region])
            {
                voted += votes;
            }

            weights[region] = law.Sharing switch
            {
                _ when voted == 0 => 0,  // no seat for a region where nobody voted: it would stay empty
                SeatSharing.ByPeople => ballot.PeopleOfRegion[region],
                SeatSharing.ByVoters => ballot.CanVoteInRegion[region],
                _ => 1,
            };
        }

        return SeatShares.ForRegions(weights, seats);
    }

    // The votes of a region without the parties too small in the whole country.
    private static double[] AboveThreshold(Ballot ballot, int region, double threshold)
    {
        double[] votes = AsNumbers(ballot.VotesOfRegion[region]);
        double[] kept = new double[votes.Length];
        bool someoneIsLeft = false;
        for (int p = 0; p < votes.Length; p++)
        {
            kept[p] = ballot.Votes[p] * 100.0 >= threshold * ballot.Voted ? votes[p] : 0;
            someoneIsLeft = someoneIsLeft || kept[p] > 0;
        }

        return someoneIsLeft ? kept : votes;  // when every party of the region is too small, the threshold is ignored there: its seats must go to someone
    }

    private static double[] AsNumbers(long[] votes)
    {
        return Array.ConvertAll(votes, one => (double)one);
    }
}
