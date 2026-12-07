// CharacterBookRelations.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// RELATIONS BETWEEN STATES (format 1.19, spec 2.5):
//   - the kinds the user creates (RelationKind.cs: alliance, war...);
//   - the relations between two states (StateRelation.cs), dated;
//   - the leagues (League.cs), whose members join and leave at numbers.
// Questions: FindRelationKind, FindRelation, FindLeague, RelationsOf (one
// state's relations), LeaguesOf (the leagues a state was ever in), TiesAt
// (a state's partners at a number, with the kind of each tie).
// The changes, each giving a NEW book, are in CharacterBookRelationChanges.cs.
//
// WHY IN THIS BOOK (and not in the attribute book, subset 1.3, where the
// states themselves live): like a function or a state's value, a relation
// names its states by ID and is dated by a plain number, not by the
// history's date list. This book already gives undo, and the map modes
// already read it at a number (FunctionMapModes.cs).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// One tie of a state at a number (see TiesAt): the partner state, the
/// kind of the tie, and the league it comes from (null for a relation
/// between two states).
/// </summary>
/// <param name="PartnerStateId">The other state's ID.</param>
/// <param name="Kind">The kind of relation (its colour colours the partner).</param>
/// <param name="League">The league both states are in, or null for a relation between the two.</param>
public sealed record RelationTie(string PartnerStateId, RelationKind Kind, League? League);

/// <summary>The relations between states part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    private readonly List<RelationKind> relationKinds;
    private readonly List<StateRelation> relations;
    private readonly List<League> leagues;
    private readonly Dictionary<string, RelationKind> relationKindsById = new Dictionary<string, RelationKind>(StringComparer.Ordinal);
    private readonly Dictionary<string, League> leaguesById = new Dictionary<string, League>(StringComparer.Ordinal);

    /// <summary>Every kind of relation, in the order they were made in.</summary>
    public IReadOnlyList<RelationKind> RelationKinds
    {
        get { return relationKinds; }
    }

    /// <summary>Every relation between two states, in the order they were made in.</summary>
    public IReadOnlyList<StateRelation> Relations
    {
        get { return relations; }
    }

    /// <summary>Every league, in the order they were made in.</summary>
    public IReadOnlyList<League> Leagues
    {
        get { return leagues; }
    }

    /// <summary>Finds a kind of relation by ID.</summary>
    /// <param name="id">The kind's ID (null gives null).</param>
    /// <returns>The kind, or null when there is none with this ID.</returns>
    public RelationKind? FindRelationKind(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return relationKindsById.TryGetValue(id, out RelationKind? found) ? found : null;
    }

    /// <summary>Finds a relation between two states by ID.</summary>
    /// <param name="id">The relation's ID.</param>
    /// <returns>The relation, or null when there is none with this ID.</returns>
    public StateRelation? FindRelation(string? id)
    {
        return id == null ? null : relations.Find(relation => relation.Id == id);
    }

    /// <summary>Finds a league by ID.</summary>
    /// <param name="id">The league's ID (null gives null).</param>
    /// <returns>The league, or null when there is none with this ID.</returns>
    public League? FindLeague(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return leaguesById.TryGetValue(id, out League? found) ? found : null;
    }

    /// <summary>Every relation that joins a state, at any time, earliest start first (no start counts as the earliest).</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>A new list.</returns>
    public List<StateRelation> RelationsOf(string stateId)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        List<StateRelation> found = relations.FindAll(relation => relation.Joins(stateId));

        // A stable sort (the list's own Sort is not stable): equal starts keep the order they were made in.
        List<StateRelation> sorted = new List<StateRelation>();
        foreach (StateRelation relation in found)
        {
            int place = sorted.Count;
            while (place > 0 && StartOf(sorted[place - 1].Span) > StartOf(relation.Span))
            {
                place--;
            }

            sorted.Insert(place, relation);
        }

        return sorted;
    }

    /// <summary>Every league a state was ever a member of, in the order the leagues were made in.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>A new list.</returns>
    public List<League> LeaguesOf(string stateId)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        List<League> found = new List<League>();
        foreach (League league in leagues)
        {
            foreach (LeagueMember member in league.Members)
            {
                if (member.StateId == stateId)
                {
                    found.Add(league);
                    break;
                }
            }
        }

        return found;
    }

    /// <summary>
    /// A state's ties at a number: one per relation that joins it and holds
    /// then, and one per other member of each league it is in then. Example:
    /// Runios allied with Westmarch and, through the Northern League, with
    /// Estval and Hightower gives three ties.
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>A new list: relations first, in the order they were made in, then leagues.</returns>
    public List<RelationTie> TiesAt(string stateId, double at)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        List<RelationTie> ties = new List<RelationTie>();
        foreach (StateRelation relation in relations)
        {
            string? partner = relation.PartnerOf(stateId);
            RelationKind? kind = FindRelationKind(relation.KindId);
            if (partner != null && kind != null && relation.Span.Covers(at))
            {
                ties.Add(new RelationTie(partner, kind, null));
            }
        }

        foreach (League league in leagues)
        {
            RelationKind? kind = FindRelationKind(league.KindId);
            if (kind == null || !league.HasMemberAt(stateId, at))
            {
                continue;
            }

            foreach (string member in league.MembersAt(at))
            {
                if (member != stateId)
                {
                    ties.Add(new RelationTie(member, kind, league));
                }
            }
        }

        return ties;
    }

    // A span's start for sorting: no start counts as the earliest of all.
    private static double StartOf(DatedSpan span)
    {
        return span.Start ?? double.NegativeInfinity;
    }
}
