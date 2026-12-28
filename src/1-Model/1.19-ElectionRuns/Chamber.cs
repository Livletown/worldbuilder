// Chamber.cs
//
// WHAT: who sits in an office between two elections, when only a part of its
// seats is renewed each time (a third of the Senate every two years). Without
// parts, an election fills every seat again and there is nothing to remember.
//
// WHEN EVERYTHING IS RENEWED ALL THE SAME: at the first election, and after a
// reform that changes the number of seats or of parts.
//
// A PARTY THAT ENDS between two elections leaves its seats to the one that took
// its place; without any, its members stay under its old name until their term ends.

using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The members of one office over time (see the file header).</summary>
internal sealed class Chamber
{
    private readonly Society society;
    private int[][] seats = System.Array.Empty<int[]>();  // [part][party]
    private int seatsOfLaw;
    private int nextPart;

    /// <summary>Creates an empty chamber.</summary>
    /// <param name="society">The society.</param>
    public Chamber(Society society)
    {
        this.society = society;
    }

    /// <summary>Which part of the seats the next election renews.</summary>
    /// <param name="law">The law of that election.</param>
    /// <returns>The part, from 0 on; -1 for all the seats.</returns>
    public int PartUp(ElectionLaw law)
    {
        int parts = PartsOf(law);
        return parts == 1 || seats.Length != parts || seatsOfLaw != law.Seats ? -1 : nextPart;
    }

    /// <summary>In how many parts a law renews the seats: 1 for a single seat, never more parts than seats.</summary>
    /// <param name="law">The law.</param>
    /// <returns>1 or more.</returns>
    public static int PartsOf(ElectionLaw law)
    {
        return law.HasOneWinner ? 1 : System.Math.Clamp(law.Parts, 1, System.Math.Max(1, law.Seats));
    }

    /// <summary>Notes the result of an election.</summary>
    /// <param name="law">Its law.</param>
    /// <param name="won">Who won what.</param>
    /// <param name="year">The year.</param>
    /// <returns>For each part of the seats that was renewed: its number and the seats each party won in it.</returns>
    public List<PartWon> Put(ElectionLaw law, SeatsWon won, double year)
    {
        int parts = PartsOf(law);
        int up = PartUp(law);
        List<PartWon> renewed = new List<PartWon>();
        if (up >= 0)
        {
            PassOnSeats(year);
            seats[up] = won.Seats;
            renewed.Add(new PartWon(up, won.Seats));
            nextPart = (up + 1) % parts;
            return renewed;
        }

        // Everything is new: one seat after the other goes to part 0, 1, 2, 0, 1, 2...
        seats = new int[parts][];
        for (int part = 0; part < parts; part++)
        {
            seats[part] = new int[society.Parties.Count];
        }

        for (int i = 0; i < won.InOrder.Count; i++)
        {
            seats[i % parts][won.InOrder[i]]++;
        }

        for (int part = 0; part < parts; part++)
        {
            renewed.Add(new PartWon(part, seats[part]));
        }

        seatsOfLaw = law.Seats;
        nextPart = 0;
        return renewed;
    }

    /// <summary>All the seats of each party now.</summary>
    /// <returns>One number per party.</returns>
    public int[] Seats()
    {
        int[] all = new int[society.Parties.Count];
        foreach (int[] part in seats)
        {
            for (int p = 0; p < all.Length; p++)
            {
                all[p] += part[p];
            }
        }

        return all;
    }

    private void PassOnSeats(double year)
    {
        for (int part = 0; part < seats.Length; part++)
        {
            int[] now = new int[society.Parties.Count];
            for (int p = 0; p < now.Length; p++)
            {
                now[HeirOf(p, year)] += seats[part][p];
            }

            seats[part] = now;
        }
    }

    // The party that sits in its place this year, or itself.
    private int HeirOf(int party, double year)
    {
        int now = party;
        for (int step = 0; step < society.Parties.Count && !society.Parties[now].ExistsAt(year); step++)  // never longer than the list: a file could go in circles
        {
            string id = society.Parties[now].Id;
            int next = new List<Party>(society.Parties).FindIndex(one => new List<string>(one.Replaces).Contains(id));
            if (next < 0)
            {
                return party;
            }

            now = next;
        }

        return society.Parties[now].ExistsAt(year) ? now : party;
    }
}
