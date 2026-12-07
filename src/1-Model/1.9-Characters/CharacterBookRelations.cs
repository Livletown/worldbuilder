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
// Changes, each giving a NEW book: WithRelationKind / Changed / Without
// (removing a kind removes its relations and leagues too, in the same new
// book), WithRelation / Changed / Without, WithLeague / Changed / Without,
// and WithoutRelationsOfStates (when states are removed).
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

    /// <summary>A copy with one more kind of relation.</summary>
    /// <param name="kind">The new kind (a new ID).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithRelationKind(RelationKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        List<RelationKind> list = new List<RelationKind>(relationKinds) { kind };
        return WithRelationLists(list, relations, leagues);
    }

    /// <summary>A copy where one kind is replaced by a changed version (same ID: a new name or colour).</summary>
    /// <param name="kind">The changed kind.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no kind has this ID.</exception>
    public CharacterBook WithRelationKindChanged(RelationKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        int index = relationKinds.FindIndex(known => known.Id == kind.Id);
        if (index < 0)
        {
            throw new ArgumentException("No kind of relation has the ID '" + kind.Id + "'.", nameof(kind));
        }

        List<RelationKind> list = new List<RelationKind>(relationKinds);
        list[index] = kind;
        return WithRelationLists(list, relations, leagues);
    }

    /// <summary>A copy without one kind, and without every relation and league of that kind.</summary>
    /// <param name="kindId">The kind's ID.</param>
    /// <returns>The new book (this book when there is no such kind).</returns>
    public CharacterBook WithoutRelationKind(string kindId)
    {
        if (FindRelationKind(kindId) == null)
        {
            return this;
        }

        return WithRelationLists(relationKinds.FindAll(kind => kind.Id != kindId), relations.FindAll(relation => relation.KindId != kindId),
            leagues.FindAll(league => league.KindId != kindId));
    }

    /// <summary>A copy with one more relation between two states.</summary>
    /// <param name="relation">The new relation (a new ID, a kind that exists).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithRelation(StateRelation relation)
    {
        ArgumentNullException.ThrowIfNull(relation);
        List<StateRelation> list = new List<StateRelation>(relations) { relation };
        return WithRelationLists(relationKinds, list, leagues);
    }

    /// <summary>A copy where one relation is replaced by a changed version (same ID: another kind or other numbers).</summary>
    /// <param name="relation">The changed relation.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no relation has this ID, or the result would break a rule.</exception>
    public CharacterBook WithRelationChanged(StateRelation relation)
    {
        ArgumentNullException.ThrowIfNull(relation);
        int index = relations.FindIndex(known => known.Id == relation.Id);
        if (index < 0)
        {
            throw new ArgumentException("No relation has the ID '" + relation.Id + "'.", nameof(relation));
        }

        List<StateRelation> list = new List<StateRelation>(relations);
        list[index] = relation;
        return WithRelationLists(relationKinds, list, leagues);
    }

    /// <summary>A copy without one relation between two states.</summary>
    /// <param name="relationId">The relation's ID.</param>
    /// <returns>The new book (this book when there is no such relation).</returns>
    public CharacterBook WithoutRelation(string relationId)
    {
        List<StateRelation> list = relations.FindAll(relation => relation.Id != relationId);
        return list.Count == relations.Count ? this : WithRelationLists(relationKinds, list, leagues);
    }

    /// <summary>A copy with one more league.</summary>
    /// <param name="league">The new league (a new ID, a kind that exists).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithLeague(League league)
    {
        ArgumentNullException.ThrowIfNull(league);
        List<League> list = new List<League>(leagues) { league };
        return WithRelationLists(relationKinds, relations, list);
    }

    /// <summary>A copy where one league is replaced by a changed version (same ID: a new name, kind or members).</summary>
    /// <param name="league">The changed league.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no league has this ID, or the result would break a rule.</exception>
    public CharacterBook WithLeagueChanged(League league)
    {
        ArgumentNullException.ThrowIfNull(league);
        int index = leagues.FindIndex(known => known.Id == league.Id);
        if (index < 0)
        {
            throw new ArgumentException("No league has the ID '" + league.Id + "'.", nameof(league));
        }

        List<League> list = new List<League>(leagues);
        list[index] = league;
        return WithRelationLists(relationKinds, relations, list);
    }

    /// <summary>A copy without one league.</summary>
    /// <param name="leagueId">The league's ID.</param>
    /// <returns>The new book (this book when there is no such league).</returns>
    public CharacterBook WithoutLeague(string leagueId)
    {
        List<League> list = leagues.FindAll(league => league.Id != leagueId);
        return list.Count == leagues.Count ? this : WithRelationLists(relationKinds, relations, list);
    }

    /// <summary>
    /// A copy without the relations that join the given states, and without
    /// these states' stays in leagues (the states were removed, in the same
    /// undo step). The leagues themselves stay, even when emptied. Entries of
    /// states that were already missing (kept from a file) are not touched.
    /// </summary>
    /// <param name="stateIds">The IDs of the removed states.</param>
    /// <returns>The new book (this book when none of these states has a relation or a stay).</returns>
    public CharacterBook WithoutRelationsOfStates(ICollection<string> stateIds)
    {
        ArgumentNullException.ThrowIfNull(stateIds);
        List<StateRelation> keptRelations = relations.FindAll(relation => !stateIds.Contains(relation.FirstStateId) && !stateIds.Contains(relation.SecondStateId));
        bool changed = keptRelations.Count != relations.Count;
        List<League> keptLeagues = new List<League>();
        foreach (League league in leagues)
        {
            List<LeagueMember> members = new List<LeagueMember>();
            foreach (LeagueMember member in league.Members)
            {
                if (!stateIds.Contains(member.StateId))
                {
                    members.Add(member);
                }
            }

            if (members.Count == league.Members.Count)
            {
                keptLeagues.Add(league);
                continue;
            }

            changed = true;
            keptLeagues.Add(new League(league.Id, league.Name, league.KindId, members) { Extras = league.Extras });
        }

        return changed ? WithRelationLists(relationKinds, keptRelations, keptLeagues) : this;
    }

    // A new book with other relation lists and everything else of this book.
    private CharacterBook WithRelationLists(IEnumerable<RelationKind> kindList, IEnumerable<StateRelation> relationList, IEnumerable<League> leagueList)
    {
        return new CharacterBook(characters, marriages, lineages, functions, holdings, characterAttributes, stateAttributes, stateValues,
            kindList, relationList, leagueList);
    }

    // A span's start for sorting: no start counts as the earliest of all.
    private static double StartOf(DatedSpan span)
    {
        return span.Start ?? double.NegativeInfinity;
    }
}
