// UsualNumbers.cs
//
// WHAT: numbers of seats to begin with, when the user wants to write those of each
// region by hand: the ones its people would give at the start of the history.
// WHY: twenty boxes at zero are a chore; twenty likely numbers are only corrected.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>First numbers of seats for each region (see the file header).</summary>
public static class UsualNumbers
{
    /// <summary>The seats (or the electors) of each region at the start.</summary>
    /// <param name="society">The country.</param>
    /// <param name="trait">The trait whose values are the regions.</param>
    /// <param name="law">The law: how many seats, how many for each at first, the same number or not.</param>
    /// <returns>One number per value.</returns>
    public static int[] For(Society society, Trait trait, ElectionLaw law)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(trait);
        ArgumentNullException.ThrowIfNull(law);
        if (trait.Values.Count == 0)
        {
            return Array.Empty<int>();
        }

        int all = law.System == VotingSystem.Electors ? Math.Clamp(law.ElectorCount, 1, ElectionLaw.MostSeats) : law.Seats;
        int place = new List<Trait>(society.Traits).FindIndex(one => one.Id == trait.Id);
        double[] people = ElectionRun.SharesAtStart(society)[place];
        if (law.Sharing == SeatSharing.Same)
        {
            people = new double[trait.Values.Count];
            Array.Fill(people, 1.0);
        }

        int each = Math.Clamp(law.SeatsForEach, 0, all / trait.Values.Count);
        return Array.ConvertAll(SeatShares.ForRegions(people, all - (each * trait.Values.Count)), seats => seats + each);
    }
}
