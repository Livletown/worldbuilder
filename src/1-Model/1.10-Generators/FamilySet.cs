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
/// <param name="Lineage">The founder's lineage; null for an ancestor of the map who has none.</param>
/// <param name="FounderId">The founder's ID: a new person, or an ancestor chosen in the map.</param>
/// <param name="IsNew">True when the lineage and the founder were made by this run.</param>
public sealed record FamilyOfSet(Lineage? Lineage, string FounderId, bool IsNew);

/// <summary>How the people of the last generation share the founding couples.</summary>
/// <param name="People">How many people this generation has.</param>
/// <param name="Average">How many founding couples each of them descends from, on average.</param>
/// <param name="FromAll">How many of them descend from every founding couple.</param>
public sealed record SharedAncestry(int People, double Average, int FromAll);

/// <summary>A marriage between two families of the set.</summary>
/// <param name="Marriage">The marriage.</param>
/// <param name="SharedAncestor">How many generations back the spouses share an ancestor (Kinship.cs), or null when they are not related.</param>
public sealed record MarriageBetweenFamilies(Marriage Marriage, int? SharedAncestor);

/// <summary>The families made by one run of FamilySetGenerator (see the file header).</summary>
/// <param name="Seed">The seed used.</param>
/// <param name="Families">The families, in the order they were founded.</param>
/// <param name="People">The new people, parents before children (the order "Keep" adds them in).</param>
/// <param name="Joined">The map's own characters who marry in (already in the map, so "Keep" does not add them).</param>
/// <param name="Marriages">Every new marriage.</param>
/// <param name="Between">Those of them between members of the families (of two families, or of two branches when the ancestors are mixed).</param>
/// <param name="FamilyIndexes">Person's ID to the place of their family in Families; spouses from outside are not in it.</param>
/// <param name="Ancestry">How the last generation shares the founding couples.</param>
/// <param name="SpouseLineages">The new lineages that some of the spouses from outside come from.</param>
/// <param name="Preview">The map's characters with the new ones added: what the preview shows.</param>
/// <param name="Note">A remark for the user, or "" (for example "Stopped at 5,000 people").</param>
public sealed record FamilySet(long Seed, IReadOnlyList<FamilyOfSet> Families, IReadOnlyList<Character> People, IReadOnlyList<Character> Joined,
    IReadOnlyList<Marriage> Marriages, IReadOnlyList<MarriageBetweenFamilies> Between,
    IReadOnlyDictionary<string, int> FamilyIndexes, SharedAncestry Ancestry, IReadOnlyList<Lineage> SpouseLineages, CharacterBook Preview, string Note)
{
    /// <summary>The new lineages (not those of ancestors): the families', in their order, then those of spouses.</summary>
    /// <returns>A new list.</returns>
    public List<Lineage> Lineages()
    {
        List<Lineage> lineages = new List<Lineage>();
        foreach (FamilyOfSet family in Families)
        {
            if (family.IsNew && family.Lineage != null)
            {
                lineages.Add(family.Lineage);
            }
        }

        lineages.AddRange(SpouseLineages);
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
