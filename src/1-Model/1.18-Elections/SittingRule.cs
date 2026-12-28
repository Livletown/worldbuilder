// SittingRule.cs
//
// WHAT: says who can be elected under a law. The rule is made of the same blocks
// as "who can vote" (VoterRule.cs), but it is another rule: in a country where
// all the men vote, the law may let only nobles sit; among the Haudenosaunee, the
// women chose and the men sat.
//
// TWO USUAL THINGS NEED NOT BE WRITTEN:
//   - without a rule, whoever can vote can be elected;
//   - children are not elected, unless the rule itself speaks of the ages. When a
//     people has no value above 18 years (a species that lives 15 years), all can.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Who can be elected (see the file header).</summary>
public static class SittingRule
{
    /// <summary>The age under which nobody is elected, unless the rule says so.</summary>
    public const double GrownAge = 18;

    /// <summary>Whether people can be elected.</summary>
    /// <param name="society">The country.</param>
    /// <param name="law">The law.</param>
    /// <param name="valueOf">Gives the ID of the people's value for a trait's ID, or null when they have none.</param>
    /// <returns>True when they can.</returns>
    public static bool Fits(Society society, ElectionLaw law, Func<string, string?> valueOf)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(law);
        ArgumentNullException.ThrowIfNull(valueOf);

        // Drawn by lot: the seats are drawn among those who can vote, so there is no second rule.
        bool? said = law.System == VotingSystem.ByLot ? null : law.WhoCanSit.Fits(valueOf);
        RuleGroup rule = said == null ? law.WhoVotes : law.WhoCanSit;
        if (!(said ?? rule.Fits(valueOf) ?? true))
        {
            return false;
        }

        Trait? ages = AgesOf(society);
        return ages == null || Asks(rule, ages.Id) || IsGrown(ages, valueOf(ages.Id));
    }

    /// <summary>The trait of ages of a country.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The trait, or null.</returns>
    public static Trait? AgesOf(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        foreach (Trait trait in society.Traits)
        {
            if (trait.Change == TraitChange.Ages && trait.Values.Count > 0)
            {
                return trait;
            }
        }

        return null;
    }

    /// <summary>The years of life of a value of ages.</summary>
    /// <param name="ages">The trait of ages.</param>
    /// <param name="valueId">The value.</param>
    /// <returns>The first year, and the year after the last one; (0, 0) when the trait has no such value.</returns>
    public static (double From, double Until) YearsOf(Trait ages, string? valueId)
    {
        ArgumentNullException.ThrowIfNull(ages);
        double from = 0;
        foreach (TraitValue value in ages.Values)
        {
            if (value.Id == valueId)
            {
                return (from, from + value.Years);
            }

            from += value.Years;
        }

        return (0, 0);
    }

    /// <summary>Whether a rule asks something about a trait, at any depth.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="traitId">The trait.</param>
    /// <returns>True when a question about it has values chosen.</returns>
    public static bool Asks(RuleGroup rule, string traitId)
    {
        ArgumentNullException.ThrowIfNull(rule);
        foreach (VoterRule block in rule.Blocks)
        {
            if ((block is RuleIs question && question.TraitId == traitId && question.ValueIds.Count > 0) || (block is RuleGroup inside && Asks(inside, traitId)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGrown(Trait ages, string? valueId)
    {
        double longest = 0;
        foreach (TraitValue value in ages.Values)
        {
            longest += value.Years;
        }

        return longest <= GrownAge || YearsOf(ages, valueId).Until > GrownAge;
    }
}
