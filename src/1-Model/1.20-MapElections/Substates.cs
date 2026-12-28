// Substates.cs
//
// WHAT: the states under a state, read as a trait of its people: who lives in
// Ohio, who lives in Texas. Elections can then be held substate by substate:
// electors for a president, two seats each in a senate (ElectionLaw.SeatsByTrait).
//
// THE VALUES KEEP THE IDS of the substates ("st-..."), as the other traits taken
// from the map do (StateOnMap.cs). A province belongs to the first value met when
// going up from its own state: a county counts for its substate. Land held by the
// state itself is a value too, with the state's own ID.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>Substates as a trait (see the file header).</summary>
public static class Substates
{
    /// <summary>The usual name of such a trait.</summary>
    public const string UsualName = "Substates";

    /// <summary>The most substates told apart; the smallest others are counted together.</summary>
    public const int Most = 100;

    /// <summary>What a trait of substates is made from.</summary>
    /// <param name="book">The provinces' values at a date.</param>
    /// <param name="stateId">The state.</param>
    /// <returns>One source for each depth that tells people apart: the substates, then the states under them...</returns>
    public static List<TraitSource> Sources(AttributeBook book, string stateId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<TraitSource> sources = new List<TraitSource>();
        AttributeDefinition? attribute = AttributeOf(book, stateId);
        if (attribute == null)
        {
            return sources;
        }

        List<string> provinces = StateOnMap.ProvincesOf(book, stateId);
        int deepest = 0;
        foreach (string province in provinces)
        {
            deepest = Math.Max(deepest, DepthOf(attribute, stateId, book.ValueOf(attribute.Id, province)?.ChoiceId));
        }

        int found = 1;
        for (int depth = 1; depth <= deepest; depth++)
        {
            HashSet<string> states = new HashSet<string>(StringComparer.Ordinal);
            foreach (string province in provinces)
            {
                states.Add(StateAt(attribute, stateId, depth, book.ValueOf(attribute.Id, province)?.ChoiceId) ?? "");
            }

            if (states.Count <= found)
            {
                continue;  // nothing more is told apart at this depth: an empire of one kingdom, but of four duchies
            }

            found = states.Count;
            sources.Add(new TraitSource(attribute.Id, null, depth == 1 ? UsualName : UsualName + ", level " + depth) { UnderStateId = stateId, Depth = depth });
        }

        return sources;
    }

    /// <summary>The trait of a country that holds the substates of its state.</summary>
    /// <param name="book">The attributes of the map.</param>
    /// <param name="society">The country.</param>
    /// <returns>The trait; null when it has none.</returns>
    public static Trait? TraitIn(AttributeBook book, Society society)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(society);
        return new List<Trait>(society.Traits).Find(trait => IsOfSubstates(book, trait));
    }

    /// <summary>Whether the values of a trait are states of the map.</summary>
    /// <param name="book">The attributes of the map.</param>
    /// <param name="trait">The trait.</param>
    /// <returns>True when they are.</returns>
    public static bool IsOfSubstates(AttributeBook book, Trait trait)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(trait);
        return trait.AttributeId != null && book.Find(trait.AttributeId)?.Kind == AttributeKind.States;
    }

    /// <summary>The attribute that holds a state.</summary>
    /// <param name="book">The attributes.</param>
    /// <param name="stateId">The state.</param>
    /// <returns>The attribute, or null.</returns>
    internal static AttributeDefinition? AttributeOf(AttributeBook book, string stateId)
    {
        return new List<AttributeDefinition>(book.Attributes).Find(one => one.Kind == AttributeKind.States && one.FindState(stateId) != null);
    }

    /// <summary>How many levels under a state another one is.</summary>
    /// <param name="attribute">The attribute that holds the states.</param>
    /// <param name="stateId">The state at the top.</param>
    /// <param name="ownState">The other state.</param>
    /// <returns>0 for the state itself, 1 for a substate...; -1 when it is not under it.</returns>
    internal static int DepthOf(AttributeDefinition attribute, string stateId, string? ownState)
    {
        return ownState == null ? -1 : attribute.UpperChain(ownState).FindIndex(state => state.Id == stateId);
    }

    /// <summary>The state a province counts for, some levels under a state.</summary>
    /// <param name="attribute">The attribute that holds the states.</param>
    /// <param name="stateId">The state at the top.</param>
    /// <param name="depth">1 for its own substates, 2 for those under them...</param>
    /// <param name="ownState">The state that holds the province.</param>
    /// <returns>The state at that depth, or the lowest one when there are fewer levels; null when it is not under the state at the top.</returns>
    internal static string? StateAt(AttributeDefinition attribute, string stateId, int depth, string? ownState)
    {
        List<PoliticalState> chain = ownState == null ? new List<PoliticalState>() : attribute.UpperChain(ownState);
        int top = chain.FindIndex(state => state.Id == stateId);
        return top < 0 ? null : chain[Math.Max(0, top - depth)].Id;
    }

    /// <summary>The value of a trait of substates for a province: the first one met from its own state up.</summary>
    /// <param name="attribute">The attribute that holds the states.</param>
    /// <param name="trait">The trait.</param>
    /// <param name="ownState">The state that holds the province.</param>
    /// <returns>The value's ID, or null.</returns>
    internal static string? ValueIn(AttributeDefinition attribute, Trait trait, string? ownState)
    {
        return ownState == null ? null : attribute.UpperChain(ownState).Find(state => trait.FindValue(state.Id) != null)?.Id;
    }
}
