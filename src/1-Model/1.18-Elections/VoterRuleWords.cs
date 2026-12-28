// VoterRuleWords.cs
//
// WHAT: reads a rule of blocks aloud, for the line under the blocks:
// "Sex is Man, and (Age is not Child, or Land is Owner)".
//
// WHY: a tree of blocks is easy to build and easy to get wrong ("any"
// instead of "all"). The sentence lets the user check it at a glance.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Says a rule in words (see the file header).</summary>
public static class VoterRuleWords
{
    /// <summary>The whole rule in words.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="traits">The traits, for their names.</param>
    /// <returns>The words; "Everybody" when the rule says nothing.</returns>
    public static string Of(RuleGroup rule, IReadOnlyList<Trait> traits)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(traits);
        string words = OfGroup(rule, traits);
        return words.Length == 0 ? "Everybody" : words;
    }

    private static string OfGroup(RuleGroup group, IReadOnlyList<Trait> traits)
    {
        if (group.Kind == RuleGroupKind.None && group.Blocks.Count == 1 && group.Blocks[0] is RuleIs only)
        {
            return OfQuestion(new RuleIs(only.TraitId, only.ValueIds, !only.IsNot), traits);  // "not (Sex is Man)" is said "Sex is not Man"
        }

        List<string> parts = new List<string>();
        foreach (VoterRule block in group.Blocks)
        {
            string part = block is RuleGroup inside ? OfGroup(inside, traits) : OfQuestion((RuleIs)block, traits);
            if (part.Length > 0)
            {
                // Brackets only where the words could be read in two ways.
                bool several = block is RuleGroup insideGroup && insideGroup.Kind != RuleGroupKind.None && part.Contains(", ", StringComparison.Ordinal);
                parts.Add(several ? "(" + part + ")" : part);
            }
        }

        if (parts.Count == 0)
        {
            return "";
        }

        return group.Kind switch
        {
            RuleGroupKind.All => string.Join(", and ", parts),
            RuleGroupKind.Any => string.Join(", or ", parts),
            _ => "none of these: (" + string.Join("; ", parts) + ")",
        };
    }

    private static string OfQuestion(RuleIs question, IReadOnlyList<Trait> traits)
    {
        foreach (Trait trait in traits)
        {
            if (trait.Id == question.TraitId)
            {
                List<string> names = new List<string>();
                foreach (string valueId in question.ValueIds)
                {
                    names.Add(trait.FindValue(valueId)?.Name ?? "?");
                }

                return names.Count == 0 ? "" : trait.Name + (question.IsNot ? " is not " : " is ") + string.Join(" or ", names);
            }
        }

        return "";
    }
}
