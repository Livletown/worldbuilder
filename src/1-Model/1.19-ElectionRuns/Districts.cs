// Districts.cs
//
// WHAT: the seats of a parliament elected in districts, one seat each: whoever
// comes first in the district, at once or after a second round.
//
// WHERE THE DISTRICTS COME FROM: the people are not counted district by
// district. Each district of a region votes like its region, except that each
// party is stronger or weaker there by a lucky number that belongs to the
// district for ever (Society.LocalDifferences: at the usual level 4, a party
// with 30 % in the region has between 23 % and 38 % in two districts out of
// three). A stronghold therefore stays a stronghold.
//
// WITHOUT THESE DIFFERENCES the first party of a region would take all its
// seats, which no real country with many districts shows.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Elects one person per district (see the file header).</summary>
internal sealed class Districts
{
    /// <summary>The spread of these differences, for each level of the setting.</summary>
    public const double DifferencePerLevel = 0.12;

    private readonly Society society;
    private readonly OfficeElection election;
    private readonly Ballot ballot;
    private readonly PartyLuck luck;
    private readonly Dictionary<(int Region, int First, int Second), double> duels = new Dictionary<(int, int, int), double>();

    /// <summary>Prepares the count.</summary>
    /// <param name="society">The society.</param>
    /// <param name="election">The election.</param>
    /// <param name="ballot">The votes.</param>
    public Districts(Society society, OfficeElection election, Ballot ballot)
    {
        this.society = society;
        this.election = election;
        this.ballot = ballot;
        luck = new PartyLuck(society, "district" + election.Id);
    }

    /// <summary>The seats of each party in one region.</summary>
    /// <param name="region">The region.</param>
    /// <param name="districts">The numbers of its districts that vote: all of them, or a part when the seats are renewed in parts.</param>
    /// <param name="twoRounds">True for a second round where nobody has half of the votes.</param>
    /// <returns>The seats of each party.</returns>
    public int[] SeatsIn(int region, IReadOnlyList<int> districts, bool twoRounds)
    {
        int parties = society.Parties.Count;
        int[] won = new int[parties];
        foreach (int district in districts)
        {
            double[] differences = luck.Bells(Luck.For(society.Seed, "district" + election.Id, region, district), region, district);
            double[] strength = new double[parties];
            double[] votes = new double[parties];
            double sum = 0;
            for (int p = 0; p < parties; p++)
            {
                strength[p] = PlainNumbers.Exp(society.LocalDifferences * DifferencePerLevel * differences[p]);
                votes[p] = ballot.VotesOfRegion[region][p] * strength[p];
                sum += votes[p];
            }

            if (sum > 0)
            {
                won[Winner(region, votes, sum, strength, twoRounds)]++;
            }
        }

        return won;
    }

    private int Winner(int region, double[] votes, double sum, double[] strength, bool twoRounds)
    {
        (int first, int second) = FirstTwo(votes);
        if (!twoRounds || second < 0 || votes[first] > sum / 2)
        {
            return first;
        }

        if (!duels.TryGetValue((region, first, second), out double share))
        {
            share = ballot.SecondRound(region, first, second);
            duels[(region, first, second)] = share;
        }

        // The district likes each of the two more or less than its region does.
        return share * strength[first] >= (1 - share) * strength[second] ? first : second;
    }

    /// <summary>The two parties with the most votes.</summary>
    /// <param name="votes">The votes of each party.</param>
    /// <returns>Their places; the second is -1 when nobody else has a vote. On a tie, the first in the list.</returns>
    public static (int First, int Second) FirstTwo(double[] votes)
    {
        int first = -1;
        int second = -1;
        for (int p = 0; p < votes.Length; p++)
        {
            if (votes[p] > 0 && (first < 0 || votes[p] > votes[first]))
            {
                second = first;
                first = p;
            }
            else if (votes[p] > 0 && (second < 0 || votes[p] > votes[second]))
            {
                second = p;
            }
        }

        return (first, second);
    }
}
