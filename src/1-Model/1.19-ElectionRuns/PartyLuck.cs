// PartyLuck.cs
//
// WHAT: one draw of luck for each party, for one purpose: its mood this year, how
// a district differs, how an institute is wrong about it.
//
// WHY EACH PARTY HAS A STREAM OF ITS OWN (rules 2, 0.99.0): with one stream for
// all, a party added at the end of the list moves every draw that follows, so a
// party founded in 1950 changed the elections of 1900. Countries made with rules 1
// keep the old way, because their history must not change (SameHistoryTests).

using System;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The luck of each party (see the file header).</summary>
internal sealed class PartyLuck
{
    private readonly int parties;
    private readonly long[]? seeds;  // null under rules 1

    /// <summary>Prepares the draws.</summary>
    /// <param name="society">The society.</param>
    /// <param name="purpose">What they are for, for example "mood".</param>
    public PartyLuck(Society society, string purpose)
    {
        parties = society.Parties.Count;
        if (society.Rules >= Society.RulesWithOwnLuck)
        {
            seeds = new long[parties];
            for (int p = 0; p < parties; p++)
            {
                seeds[p] = Luck.SeedFor(society.Seed, purpose + society.Parties[p].LuckId);
            }
        }
    }

    /// <summary>A number of the bell curve for each party.</summary>
    /// <param name="shared">The stream all the parties share under rules 1.</param>
    /// <param name="numbers">What tells these draws apart: the cycle, the district...</param>
    /// <returns>One number per party, 0 on average.</returns>
    public double[] Bells(Luck shared, params int[] numbers)
    {
        ArgumentNullException.ThrowIfNull(shared);
        double[] bells = new double[parties];
        for (int p = 0; p < parties; p++)
        {
            bells[p] = seeds == null ? shared.Bell() : Luck.From(seeds[p], numbers).Bell();
        }

        return bells;
    }
}
