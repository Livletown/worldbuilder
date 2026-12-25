// FamilySet.cs
//
// WHAT: what the generator of several families made, for the preview and
// for "Keep": the new lineages, people and marriages, which marriages join
// two of the families, and how closely those spouses are related.
//
// A set is never changed after it is made.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>One family of the set: its lineage and the couple it began with.</summary>
/// <param name="Lineage">The new lineage.</param>
/// <param name="FounderId">The founder's ID (the one who belongs to the lineage).</param>
public sealed record FamilyOfSet(Lineage Lineage, string FounderId);

/// <summary>A marriage between two families of the set.</summary>
/// <param name="Marriage">The marriage.</param>
/// <param name="SharedAncestor">How many generations back the spouses share an ancestor (Kinship.cs), or null when they are not related.</param>
public sealed record MarriageBetweenFamilies(Marriage Marriage, int? SharedAncestor);

/// <summary>The families made by one run of FamilySetGenerator (see the file header).</summary>
/// <param name="Seed">The seed used.</param>
/// <param name="Families">The families, in the order they were founded.</param>
/// <param name="People">The new people, parents before children (the order "Keep" adds them in).</param>
/// <param name="Marriages">Every new marriage.</param>
/// <param name="Between">Those of them that join two of the families.</param>
/// <param name="Preview">The map's characters with the new ones added: what the preview shows.</param>
/// <param name="Note">A remark for the user, or "" (for example "Stopped at 5,000 people").</param>
public sealed record FamilySet(long Seed, IReadOnlyList<FamilyOfSet> Families, IReadOnlyList<Character> People,
    IReadOnlyList<Marriage> Marriages, IReadOnlyList<MarriageBetweenFamilies> Between, CharacterBook Preview, string Note)
{
    /// <summary>The new lineages, in the order of the families.</summary>
    /// <returns>A new list.</returns>
    public List<Lineage> Lineages()
    {
        List<Lineage> lineages = new List<Lineage>();
        foreach (FamilyOfSet family in Families)
        {
            lineages.Add(family.Lineage);
        }

        return lineages;
    }

    /// <summary>The closest kinship between the spouses of these marriages, in generations up to a shared ancestor (Kinship.cs).</summary>
    /// <returns>2 when first cousins married; null when no spouses are related.</returns>
    public int? ClosestKinship()
    {
        int? closest = null;
        foreach (MarriageBetweenFamilies marriage in Between)
        {
            if (marriage.SharedAncestor != null && (closest == null || marriage.SharedAncestor < closest))
            {
                closest = marriage.SharedAncestor;
            }
        }

        return closest;
    }

    /// <summary>How many of the marriages between families join relatives.</summary>
    /// <returns>The count.</returns>
    public int CountBetweenRelatives()
    {
        int count = 0;
        foreach (MarriageBetweenFamilies marriage in Between)
        {
            if (marriage.SharedAncestor != null)
            {
                count++;
            }
        }

        return count;
    }
}
