// Population.cs
//
// WHAT: how many groups of people there are of each kind, and how they are
// shared out at the start.
//
// WHY COUNTS AND NOT ONE OBJECT PER GROUP: two groups of the same kind have the
// same chances, so only their number matters. 40 million people in groups of
// 1,000 with 3 traits are 40,000 groups, but perhaps 60 counts.
//
// THE START: for each kind, the share of its value in each trait, multiplied
// (given the value of the trait it varies with). Shares are then rounded to
// whole groups by the method of the largest remainders, so that the start is
// exactly what the user typed, without luck.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The people, counted in groups by kind (see the file header).</summary>
internal sealed class Population
{
    private Population(Kinds kinds, long[] groups)
    {
        Kinds = kinds;
        Groups = groups;
    }

    /// <summary>The kinds of people.</summary>
    public Kinds Kinds { get; }

    /// <summary>How many groups there are of each kind. The simulation changes these numbers.</summary>
    public long[] Groups { get; }

    /// <summary>How many groups there are in all.</summary>
    public long Total
    {
        get
        {
            long total = 0;
            foreach (long groups in Groups)
            {
                total += groups;
            }

            return total;
        }
    }

    /// <summary>The people at the start.</summary>
    /// <param name="society">The society.</param>
    /// <returns>The population.</returns>
    public static Population AtStart(Society society)
    {
        Kinds kinds = new Kinds(society.Traits);
        long total = (long)Math.Round(society.People / society.GroupSize);
        double[] shares = StartingShares(kinds);
        long[] groups = new long[kinds.Count];
        List<int> byRemainder = new List<int>();
        long given = 0;
        for (int kind = 0; kind < kinds.Count; kind++)
        {
            groups[kind] = (long)Math.Floor(shares[kind] * total);
            given += groups[kind];
            byRemainder.Add(kind);
        }

        // The groups left over go to the kinds that lost most by rounding down.
        byRemainder.Sort((a, b) =>
        {
            int byLoss = ((shares[b] * total) - groups[b]).CompareTo((shares[a] * total) - groups[a]);
            return byLoss != 0 ? byLoss : a.CompareTo(b);
        });
        for (int i = 0; given < total && i < byRemainder.Count; i++)
        {
            groups[byRemainder[i]]++;
            given++;
        }

        return new Population(kinds, groups);
    }

    /// <summary>The share of each kind at the start; they add up to 1.</summary>
    /// <param name="kinds">The kinds.</param>
    /// <returns>One share per kind.</returns>
    public static double[] StartingShares(Kinds kinds)
    {
        double[] shares = new double[kinds.Count];
        Array.Fill(shares, 1.0);
        for (int t = 0; t < kinds.Traits.Count; t++)
        {
            Trait trait = kinds.Traits[t];
            if (trait.Values.Count == 0)
            {
                continue;
            }

            int varies = kinds.TraitIndex(trait.StartsVaryWith);
            bool usable = varies >= 0 && varies < t && kinds.Traits[varies].Values.Count > 0;  // only a trait before this one, or two could wait for each other
            for (int kind = 0; kind < kinds.Count; kind++)
            {
                string given = usable ? kinds.Traits[varies].Values[kinds.ValueOf(kind, varies)].Id : "";
                shares[kind] *= ShareOf(trait, given, kinds.ValueOf(kind, t));
            }
        }

        return shares;
    }

    /// <summary>How many groups have each value of a trait.</summary>
    /// <param name="trait">The trait's place.</param>
    /// <returns>One number per value.</returns>
    public long[] ByValue(int trait)
    {
        long[] counts = new long[Math.Max(1, Kinds.Traits[trait].Values.Count)];
        for (int kind = 0; kind < Groups.Length; kind++)
        {
            counts[Kinds.ValueOf(kind, trait)] += Groups[kind];
        }

        return counts;
    }

    // The share of one value among people with the given value; equal shares when nothing was typed.
    private static double ShareOf(Trait trait, string given, int value)
    {
        double sum = 0;
        foreach (TraitValue one in trait.Values)
        {
            sum += Math.Max(0, trait.Starts.Of(NumberTable.Key(given, one.Id)));
        }

        return sum <= 0
            ? 1.0 / trait.Values.Count
            : Math.Max(0, trait.Starts.Of(NumberTable.Key(given, trait.Values[value].Id))) / sum;
    }
}
