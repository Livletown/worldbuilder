// Coalition.cs
//
// WHAT: who governs after an election. The first party leads. When it has not
// more than half of the seats, it takes in, one by one, the party whose voters
// are the closest to its own, until there is a majority.
//
// HOW CLOSE TWO PARTIES ARE: the distance between their columns in the grid
// "who likes which party". Two parties liked by the same people are close.
// SIMPLIFIED: no party ever refuses, and nobody governs without a majority
// when one can be found.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Forms the government (see the file header).</summary>
internal static class Coalition
{
    /// <summary>The parties that govern.</summary>
    /// <param name="society">The society.</param>
    /// <param name="seats">The seats of each party.</param>
    /// <param name="votes">The votes of each party: they decide between two with as many seats.</param>
    /// <returns>The places of the parties, the leading one first; empty when nobody has a seat.</returns>
    public static List<int> Of(Society society, int[] seats, long[] votes)
    {
        int all = 0;
        int leader = -1;
        for (int p = 0; p < seats.Length; p++)
        {
            all += seats[p];
            bool ahead = leader < 0 || seats[p] > seats[leader] || (seats[p] == seats[leader] && votes[p] > votes[leader]);
            leader = seats[p] > 0 && ahead ? p : leader;
        }

        List<int> government = new List<int>();
        if (leader < 0)
        {
            return government;
        }

        government.Add(leader);
        int together = seats[leader];
        while (together * 2 <= all)
        {
            int closest = -1;
            for (int p = 0; p < seats.Length; p++)
            {
                if (seats[p] > 0 && !government.Contains(p) && (closest < 0 || Distance(society, leader, p) < Distance(society, leader, closest)))
                {
                    closest = p;
                }
            }

            if (closest < 0)
            {
                break;
            }

            government.Add(closest);
            together += seats[closest];
        }

        return government;
    }

    // The squares of the differences, added up (the order is the same as with the root).
    private static double Distance(Society society, int a, int b)
    {
        double sum = 0;
        foreach (Trait trait in society.Traits)
        {
            foreach (TraitValue value in trait.Values)
            {
                double difference = society.Leanings.Of(NumberTable.Key(society.Parties[a].Id, value.Id))
                    - society.Leanings.Of(NumberTable.Key(society.Parties[b].Id, value.Id));
                sum += difference * difference;
            }
        }

        return sum;
    }
}
