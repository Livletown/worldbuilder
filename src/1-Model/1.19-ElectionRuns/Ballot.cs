// Ballot.cs
//
// WHAT: a vote of the whole people: of each kind, those who can vote, those who
// go, and whom they choose. Used for the elections, and at every cycle for the
// true opinion ("if they voted today").
//
// REGIONS: when the law gives seats to each value of a trait (regions,
// estates), the votes are also counted for each value; else there is one
// region, the whole country.

using System.Collections.Generic;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The votes of the people, in groups of people (see the file header).</summary>
internal sealed class Ballot
{
    private readonly Population people;
    private readonly int parties;
    private readonly int regionTrait;
    private readonly double[] weights;
    private readonly long[] byKind;  // [kind * parties + party]

    private Ballot(Population people, int parties, int regionTrait, double[] weights)
    {
        this.people = people;
        this.parties = parties;
        this.regionTrait = regionTrait;
        this.weights = weights;
        int regions = regionTrait < 0 ? 1 : System.Math.Max(1, people.Kinds.Traits[regionTrait].Values.Count);
        byKind = new long[people.Kinds.Count * parties];
        Votes = new long[parties];
        PeopleOfRegion = new long[regions];
        CanVoteInRegion = new long[regions];
        VotesOfRegion = new long[regions][];
        for (int region = 0; region < regions; region++)
        {
            VotesOfRegion[region] = new long[parties];
        }
    }

    /// <summary>How many can vote.</summary>
    public long CanVote { get; private set; }

    /// <summary>How many voted.</summary>
    public long Voted { get; private set; }

    /// <summary>The votes of each party.</summary>
    public long[] Votes { get; }

    /// <summary>How many live in each region.</summary>
    public long[] PeopleOfRegion { get; }

    /// <summary>How many can vote in each region.</summary>
    public long[] CanVoteInRegion { get; }

    /// <summary>The votes of each party in each region: [region][party].</summary>
    public long[][] VotesOfRegion { get; }

    /// <summary>Lets the people vote.</summary>
    /// <param name="people">The people.</param>
    /// <param name="mayVote">For each kind, whether it can vote.</param>
    /// <param name="turnout">For each kind, the chance that it goes.</param>
    /// <param name="weights">The weight of each party for each kind (Opinion.WeightsAt).</param>
    /// <param name="parties">How many parties there are.</param>
    /// <param name="regionTrait">The place of the trait whose values are regions, or -1.</param>
    /// <param name="luck">The draws.</param>
    /// <returns>The votes.</returns>
    public static Ballot Hold(Population people, bool[] mayVote, double[] turnout, double[] weights, int parties, int regionTrait, Luck luck)
    {
        Ballot ballot = new Ballot(people, parties, regionTrait, weights);
        long[] shares = new long[parties];
        for (int kind = 0; kind < people.Groups.Length; kind++)
        {
            long groups = people.Groups[kind];
            int region = ballot.RegionOf(kind);
            ballot.PeopleOfRegion[region] += groups;
            if (groups == 0 || !mayVote[kind])
            {
                continue;
            }

            ballot.CanVoteInRegion[region] += groups;
            ballot.CanVote += groups;
            long going = luck.Of(groups, turnout[kind]);
            luck.Share(going, new System.ReadOnlySpan<double>(weights, kind * parties, parties), shares);
            for (int p = 0; p < parties; p++)
            {
                ballot.byKind[(kind * parties) + p] = shares[p];
                ballot.VotesOfRegion[region][p] += shares[p];
                ballot.Votes[p] += shares[p];
                ballot.Voted += shares[p];
            }
        }

        return ballot;
    }

    /// <summary>The share of each party in the whole country.</summary>
    /// <returns>From 0 to 1; all 0 when nobody voted.</returns>
    public List<double> Shares()
    {
        List<double> shares = new List<double>();
        foreach (long votes in Votes)
        {
            shares.Add(Voted == 0 ? 0 : (double)votes / Voted);
        }

        return shares;
    }

    /// <summary>
    /// A second round between two parties: those who voted for one of them stay,
    /// the others choose between the two as their kind likes them.
    /// </summary>
    /// <param name="region">The region, or -1 for the whole country.</param>
    /// <param name="first">One party.</param>
    /// <param name="second">The other one.</param>
    /// <returns>The share of the first one, from 0 to 1.</returns>
    public double SecondRound(int region, int first, int second)
    {
        double forFirst = 0;
        double all = 0;
        for (int kind = 0; kind < people.Groups.Length; kind++)
        {
            if (region >= 0 && RegionOf(kind) != region)
            {
                continue;
            }

            double likesFirst = weights[(kind * parties) + first];
            double likesSecond = weights[(kind * parties) + second];
            double chance = likesFirst + likesSecond > 0 ? likesFirst / (likesFirst + likesSecond) : 0.5;
            for (int p = 0; p < parties; p++)
            {
                long votes = byKind[(kind * parties) + p];
                all += votes;
                forFirst += votes * (p == first ? 1 : p == second ? 0 : chance);
            }
        }

        return all == 0 ? 0.5 : forFirst / all;
    }

    /// <summary>The votes of the people of each value of a trait.</summary>
    /// <param name="trait">The trait's number.</param>
    /// <returns>[value][party], in groups.</returns>
    public long[][] VotesByValue(int trait)
    {
        long[][] votes = new long[System.Math.Max(1, people.Kinds.Traits[trait].Values.Count)][];
        for (int value = 0; value < votes.Length; value++)
        {
            votes[value] = new long[parties];
        }

        for (int kind = 0; kind < people.Groups.Length; kind++)
        {
            for (int p = 0; p < parties; p++)
            {
                votes[people.Kinds.ValueOf(kind, trait)][p] += byKind[(kind * parties) + p];
            }
        }

        return votes;
    }

    private int RegionOf(int kind)
    {
        return regionTrait < 0 ? 0 : people.Kinds.ValueOf(kind, regionTrait);
    }
}
