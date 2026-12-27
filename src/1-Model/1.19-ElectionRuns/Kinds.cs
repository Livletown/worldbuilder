// Kinds.cs
//
// WHAT: numbers the kinds of people. With Religion (3 values) and Generation
// (4 values) there are 12 kinds, numbered 0 to 11; the number tells the value of
// each trait, as the digits of a clock tell hours and minutes:
//     kind = religion * 4 + generation.
//
// WHY: the people are then a plain list of 12 counts, quick to go through.
// A trait without values is as if it had one, so it never gets in the way.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The kinds of people of a society (see the file header).</summary>
internal sealed class Kinds
{
    private readonly int[] sizes;  // how many values each trait has (at least 1)
    private readonly int[] steps;  // how far apart two neighbouring values of the trait are

    /// <summary>Numbers the kinds of a society.</summary>
    /// <param name="traits">Its traits.</param>
    public Kinds(IReadOnlyList<Trait> traits)
    {
        Traits = traits;
        sizes = new int[traits.Count];
        steps = new int[traits.Count];
        int count = 1;
        for (int t = traits.Count - 1; t >= 0; t--)
        {
            sizes[t] = Math.Max(1, traits[t].Values.Count);
            steps[t] = count;
            count = checked(count * sizes[t]);
        }

        Count = count;
    }

    /// <summary>The traits.</summary>
    public IReadOnlyList<Trait> Traits { get; }

    /// <summary>How many kinds there are.</summary>
    public int Count { get; }

    /// <summary>The place of a trait in the list.</summary>
    /// <param name="traitId">The trait's ID.</param>
    /// <returns>The place, or -1.</returns>
    public int TraitIndex(string? traitId)
    {
        for (int t = 0; t < Traits.Count; t++)
        {
            if (Traits[t].Id == traitId)
            {
                return t;
            }
        }

        return -1;
    }

    /// <summary>The value (its place in the list) that a kind has for a trait.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="trait">The trait's place.</param>
    /// <returns>The value's place.</returns>
    public int ValueOf(int kind, int trait)
    {
        return kind / steps[trait] % sizes[trait];
    }

    /// <summary>The same people with another value for one trait.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="trait">The trait's place.</param>
    /// <param name="value">The new value's place.</param>
    /// <returns>The other kind.</returns>
    public int WithValue(int kind, int trait, int value)
    {
        return kind + ((value - ValueOf(kind, trait)) * steps[trait]);
    }

    /// <summary>The ID of the value a kind has for a trait.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="traitId">The trait's ID.</param>
    /// <returns>The value's ID, or null when there is no such trait, or it has no value.</returns>
    public string? ValueIdOf(int kind, string traitId)
    {
        int trait = TraitIndex(traitId);
        return trait < 0 || Traits[trait].Values.Count == 0 ? null : Traits[trait].Values[ValueOf(kind, trait)].Id;
    }

    /// <summary>For each kind, whether it can vote under a rule.</summary>
    /// <param name="rule">The rule.</param>
    /// <returns>One answer per kind.</returns>
    public bool[] WhoFits(RuleGroup rule)
    {
        bool[] fits = new bool[Count];
        for (int kind = 0; kind < Count; kind++)
        {
            int asked = kind;  // a copy for the function below
            fits[kind] = rule.Fits(traitId => ValueIdOf(asked, traitId)) ?? true;
        }

        return fits;
    }
}
