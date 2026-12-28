// LocalTastes.cs
//
// WHAT: gives each substate parties it likes a little more, and others a little
// less, drawn once from the luck of the country.
//
// WHY: people who differ only by where they live would vote alike everywhere, and
// an election held substate by substate would have one winner in all of them. The
// tastes are ordinary likings: they are seen and changed in the page Parties.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MapElections;

/// <summary>Local tastes of the substates (see the file header).</summary>
public static class LocalTastes
{
    // From rather against to rather for; most often nothing.
    private static readonly double[] Points = { -1, -0.5, -0.5, 0, 0, 0, 0.5, 0.5, 1 };

    /// <summary>A country whose substates have tastes of their own.</summary>
    /// <param name="society">The country.</param>
    /// <param name="traitId">The trait whose values get tastes.</param>
    /// <returns>The country; likings already written are kept.</returns>
    public static Society In(Society society, string traitId)
    {
        ArgumentNullException.ThrowIfNull(society);
        Trait trait = society.FindTrait(traitId) ?? throw new ArgumentException("The country has no such trait.", nameof(traitId));
        SeededRandom random = new SeededRandom(society.Seed);
        NumberTable leanings = society.Leanings;
        foreach (TraitValue value in trait.Values)
        {
            foreach (Party party in society.Parties)
            {
                double points = Points[random.NextBelow(Points.Length)];
                string key = NumberTable.Key(party.Id, value.Id);
                leanings = leanings.Of(key) == 0 ? leanings.With(key, points) : leanings;
            }
        }

        return society with { Leanings = leanings };
    }
}
