// MapTraits.cs
//
// WHAT: what the map can still teach a country that already exists: its
// substates, a religion painted since then... Each becomes one more trait of its
// people, with the shares the provinces have now. Nothing else is changed: the
// parties, the offices and the other traits stay as the user made them.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>Traits taken from the map by an existing country (see the file header).</summary>
public static class MapTraits
{
    /// <summary>What the provinces of the country's state have that it has no trait for.</summary>
    /// <param name="book">The provinces' values at the date shown.</param>
    /// <param name="society">The country.</param>
    /// <returns>The sources, the substates first; empty without a state.</returns>
    public static List<TraitSource> Free(AttributeBook book, Society society)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(society);
        if (society.StateId == null)
        {
            return new List<TraitSource>();
        }

        List<TraitSource> sources = Substates.Sources(book, society.StateId);
        sources.AddRange(StateOnMap.Sources(book, StateOnMap.ProvincesOf(book, society.StateId)));
        sources.RemoveAll(source => new List<Trait>(society.Traits).Exists(trait => IsFrom(book, trait, source)));
        return sources;
    }

    /// <summary>The country with one more trait taken from the map.</summary>
    /// <param name="book">The provinces' values at the date shown.</param>
    /// <param name="society">The country; it must have a state.</param>
    /// <param name="source">What the trait is made from.</param>
    /// <param name="numberId">The number attribute that counts the people, or null.</param>
    /// <returns>The country; the new trait is the last one.</returns>
    public static Society Added(AttributeBook book, Society society, TraitSource source, string? numberId)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(source);
        List<string> provinces = StateOnMap.ProvincesOf(book, society.StateId ?? throw new ArgumentException("The country has no state.", nameof(society)));

        // Its shares are counted inside the first trait that every province has a value of: Catholics of the
        // north, Catholics of the south. The other traits know nothing of the provinces.
        Trait? first = new List<Trait>(society.Traits).Find(trait => provinces.TrueForAll(province => StateOnMap.ValueIdIn(book, trait, province) != null));
        Trait made = StateOnMap.MakeTrait(book, source, provinces, StateOnMap.PeopleOf(book, provinces, numberId), first);
        society = SocietyEditing.WithTrait(society, made);
        return source.UnderStateId == null ? society : LocalTastes.In(society, made.Id);
    }

    private static bool IsFrom(AttributeBook book, Trait trait, TraitSource source)
    {
        if (trait.AttributeId != source.AttributeId)
        {
            return false;
        }

        // A group family can give one trait for each of its levels, and so can the states under a state.
        AttributeDefinition attribute = book.Find(source.AttributeId)!;
        if (source.UnderStateId != null)
        {
            int deepest = 0;
            foreach (TraitValue value in trait.Values)
            {
                deepest = Math.Max(deepest, Substates.DepthOf(attribute, source.UnderStateId, value.Id));
            }

            return Math.Max(1, deepest) == source.Depth;
        }

        return source.LevelId == null || new List<TraitValue>(trait.Values).Exists(value => attribute.FindGroup(value.Id)?.LevelId == source.LevelId);
    }
}
