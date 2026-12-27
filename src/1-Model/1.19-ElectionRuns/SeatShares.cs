// SeatShares.cs
//
// WHAT: shares a number of seats in proportion to votes (or to people), by the
// method of the highest averages: the seats are given one by one; each goes to
// whoever has the most votes for each seat they would then have.
//   - D'Hondt (Victor D'Hondt, 1878), votes / (seats + 1): used for the parties,
//     as in most real proportional parliaments; it favours large parties a little;
//   - Sainte-Lague (André Sainte-Laguë, 1910), votes / (2 * seats + 1): used for
//     the regions, because it favours neither large nor small ones.

using System;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Shares seats in proportion (see the file header).</summary>
internal static class SeatShares
{
    /// <summary>D'Hondt's method, for parties.</summary>
    /// <param name="votes">The votes of each party.</param>
    /// <param name="seats">How many seats to share.</param>
    /// <returns>The seats of each; all 0 when nobody has a vote.</returns>
    public static int[] ForParties(double[] votes, int seats)
    {
        return HighestAverages(votes, seats, 1);
    }

    /// <summary>Sainte-Laguë's method, for regions.</summary>
    /// <param name="people">The people of each region.</param>
    /// <param name="seats">How many seats to share.</param>
    /// <returns>The seats of each.</returns>
    public static int[] ForRegions(double[] people, int seats)
    {
        return HighestAverages(people, seats, 2);
    }

    private static int[] HighestAverages(double[] votes, int seats, int step)
    {
        int[] given = new int[votes.Length];
        for (int seat = 0; seat < seats; seat++)
        {
            int best = -1;
            double highest = 0;
            for (int i = 0; i < votes.Length; i++)
            {
                double average = votes[i] / ((step * given[i]) + 1);

                // On a tie, the one with more votes, else the first in the list.
                if (average > highest || (average == highest && best >= 0 && votes[i] > votes[best]))
                {
                    best = i;
                    highest = average;
                }
            }

            if (best < 0)
            {
                return given;  // no votes at all
            }

            given[best]++;
        }

        return given;
    }
}
