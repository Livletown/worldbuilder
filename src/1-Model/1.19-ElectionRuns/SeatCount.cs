// SeatCount.cs
//
// WHAT: turns the votes of an election into seats, by its law
// (ElectionLaw.System).
//
// THE STEPS for several seats: the seats are first shared between the regions
// (or estates, or the substates of the map), by RegionSeats.cs; then, in each region, in proportion
// to its votes, district by district, all to the first party, or by lot. The
// threshold and the bonus look at the whole country.
//
// SEATS RENEWED IN PARTS: every seat has a number, region after region, and
// belongs to the part "its number modulo the parts" (0, 1, 2, 0, 1, 2...). Two
// seats of one state are thus never renewed the same year, when there are more
// parts than seats of a state, as in the Senate of the United States.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>What a count gives.</summary>
/// <param name="Seats">The seats won by each party.</param>
/// <param name="InOrder">The party of each seat won, in the order of the seats.</param>
/// <param name="OfRegions">The seats (or electors) won by each party in each region; null without regions.</param>
/// <param name="SecondRound">The second round of a single winner; null without one.</param>
internal sealed record SeatsWon(int[] Seats, List<int> InOrder, List<int[]>? OfRegions, SecondRoundScore? SecondRound);

/// <summary>From votes to seats (see the file header).</summary>
internal sealed class SeatCount
{
    private readonly Society society;
    private readonly OfficeElection election;
    private readonly ElectionLaw law;
    private readonly Ballot ballot;
    private readonly int part;  // the part of the seats renewed, or -1 for all of them
    private readonly int cycle;
    private readonly RegionSeats sharing;

    /// <summary>Prepares the count.</summary>
    /// <param name="society">The society.</param>
    /// <param name="election">The election.</param>
    /// <param name="law">The law in force.</param>
    /// <param name="ballot">The votes.</param>
    /// <param name="part">The part of the seats renewed, or -1 for all of them.</param>
    /// <param name="cycle">The cycle, for what is drawn by lot.</param>
    public SeatCount(Society society, OfficeElection election, ElectionLaw law, Ballot ballot, int part, int cycle)
    {
        this.society = society;
        this.election = election;
        this.law = law;
        this.ballot = ballot;
        this.part = part;
        this.cycle = cycle;
        sharing = new RegionSeats(society, law, ballot);
    }

    /// <summary>Counts the seats.</summary>
    /// <returns>Who won what.</returns>
    public SeatsWon Count()
    {
        if (law.System == VotingSystem.Electors)
        {
            return ByElectors();
        }

        return law.HasOneWinner ? OneWinner(law.System == VotingSystem.OneWinnerTwoRounds) : ManySeats();
    }

    private SeatsWon ManySeats()
    {
        int seats = Math.Clamp(law.Seats, 1, ElectionLaw.MostSeats);
        List<int> inOrder = new List<int>();
        List<List<int>> numbers;  // for each region, which of its seats are at stake
        if (law.System == VotingSystem.ProportionalWithBonus)
        {
            // The bonus belongs to no region: a part of the seats is then only a smaller number of them.
            seats = part < 0 ? seats : NumbersUp(0, seats).Count;
            int first = Districts.FirstTwo(AsNumbers(ballot.Votes)).First;
            int bonus = first < 0 ? 0 : (int)Math.Round(seats * Math.Clamp(law.Bonus, 0, 100) / 100);
            for (int i = 0; i < bonus; i++)
            {
                inOrder.Add(first);
            }

            numbers = new List<int>(sharing.Of(seats - bonus)).ConvertAll(count => Range(count));
        }
        else
        {
            numbers = new List<List<int>>();
            int before = 0;
            foreach (int count in sharing.Of(seats))
            {
                numbers.Add(part < 0 ? Range(count) : NumbersUp(before, count));
                before += count;
            }
        }

        Districts districts = new Districts(society, election, ballot);
        List<int[]> ofRegions = new List<int[]>();
        for (int region = 0; region < numbers.Count; region++)
        {
            int[] here = InRegion(region, numbers[region], districts);
            ofRegions.Add(here);
            for (int p = 0; p < here.Length; p++)
            {
                for (int i = 0; i < here[p]; i++)
                {
                    inOrder.Add(p);
                }
            }
        }

        int[] won = new int[society.Parties.Count];
        inOrder.ForEach(party => won[party]++);
        return new SeatsWon(won, inOrder, sharing.HasRegions ? ofRegions : null, null);
    }

    private int[] InRegion(int region, List<int> numbers, Districts districts)
    {
        switch (law.System)
        {
            case VotingSystem.DistrictsOneRound:
            case VotingSystem.DistrictsTwoRounds:
                return districts.SeatsIn(region, numbers, law.System == VotingSystem.DistrictsTwoRounds);
            case VotingSystem.RegionsFirst:
                return AllToTheFirst(region, numbers.Count);
            case VotingSystem.ByLot:
                return ByLot(region, numbers.Count);
            default:
                return SeatShares.ForParties(AboveThreshold(region), numbers.Count);
        }
    }

    // The seats of a region at stake this time, by their number inside the region.
    private List<int> NumbersUp(int before, int count)
    {
        return Range(count).FindAll(number => (before + number) % law.Parts == part);
    }

    private static List<int> Range(int count)
    {
        List<int> numbers = new List<int>();
        for (int i = 0; i < count; i++)
        {
            numbers.Add(i);
        }

        return numbers;
    }

    private int[] AllToTheFirst(int region, int seats)
    {
        int[] won = new int[society.Parties.Count];
        int first = Districts.FirstTwo(AsNumbers(ballot.VotesOfRegion[region])).First;
        if (first >= 0)
        {
            won[first] = seats;
        }

        return won;
    }

    // Each seat to someone drawn among the people: a party wins it as often as it has friends there.
    private int[] ByLot(int region, int seats)
    {
        int[] won = new int[society.Parties.Count];
        double all = 0;
        foreach (long votes in ballot.VotesOfRegion[region])
        {
            all += votes;
        }

        Luck luck = Luck.For(society.Seed, "lot" + election.Id, region, cycle);
        for (int seat = 0; seat < seats && all > 0; seat++)
        {
            double drawn = luck.Fraction() * all;
            int party = 0;
            while (party < won.Length - 1 && drawn >= ballot.VotesOfRegion[region][party])
            {
                drawn -= ballot.VotesOfRegion[region][party];
                party++;
            }

            won[party]++;
        }

        return won;
    }

    // Each region gives all its electors to its first party; the most electors win, and on a tie the most votes.
    private SeatsWon ByElectors()
    {
        List<int[]> ofRegions = new List<int[]>();
        int[] electors = new int[society.Parties.Count];
        int[] ofRegion = sharing.Of(sharing.Electors);
        for (int region = 0; region < ofRegion.Length; region++)
        {
            int[] here = AllToTheFirst(region, ofRegion[region]);
            ofRegions.Add(here);
            for (int p = 0; p < here.Length; p++)
            {
                electors[p] += here[p];
            }
        }

        int winner = -1;
        for (int p = 0; p < electors.Length; p++)
        {
            bool isBetter = winner < 0 || electors[p] > electors[winner] || (electors[p] == electors[winner] && ballot.Votes[p] > ballot.Votes[winner]);
            winner = electors[p] > 0 && isBetter ? p : winner;
        }

        return Single(winner, ofRegions, null);
    }

    private SeatsWon OneWinner(bool twoRounds)
    {
        (int first, int second) = Districts.FirstTwo(AsNumbers(ballot.Votes));
        if (first < 0 || !twoRounds || second < 0 || ballot.Votes[first] * 2 > ballot.Voted)
        {
            return Single(first, null, null);  // -1: nobody voted, the office stays empty
        }

        double share = ballot.SecondRound(-1, first, second);
        return Single(share >= 0.5 ? first : second, null, new SecondRoundScore(society.Parties[first].Id, society.Parties[second].Id, share));
    }

    private SeatsWon Single(int winner, List<int[]>? ofRegions, SecondRoundScore? secondRound)
    {
        int[] won = new int[society.Parties.Count];
        List<int> inOrder = new List<int>();
        if (winner >= 0)
        {
            won[winner] = 1;
            inOrder.Add(winner);
        }

        return new SeatsWon(won, inOrder, ofRegions, secondRound);
    }

    // The votes of a region without the parties too small in the whole country.
    private double[] AboveThreshold(int region)
    {
        double[] votes = AsNumbers(ballot.VotesOfRegion[region]);
        double[] kept = new double[votes.Length];
        bool someoneIsLeft = false;
        for (int p = 0; p < votes.Length; p++)
        {
            kept[p] = ballot.Votes[p] * 100.0 >= law.Threshold * ballot.Voted ? votes[p] : 0;
            someoneIsLeft = someoneIsLeft || kept[p] > 0;
        }

        return someoneIsLeft ? kept : votes;  // when every party of the region is too small, the threshold is ignored there: its seats must go to someone
    }

    private static double[] AsNumbers(long[] votes)
    {
        return Array.ConvertAll(votes, one => (double)one);
    }
}
