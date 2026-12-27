// CharacterBookRelationChanges.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// CHANGES of the relations between states (format 1.19), each giving a
// NEW book: WithRelationKind / WithRelationKindChanged / WithoutRelationKind
// (removing a kind removes its relations and leagues too, in the same new
// book), WithRelation / WithRelationChanged / WithoutRelation, WithLeague /
// WithLeagueChanged / WithoutLeague, and WithoutRelationsOfStates (when
// states are removed). The lists and the questions about them are in
// CharacterBookRelations.cs; kept apart so each file stays short.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The changes of the relations between states (see the file header).</summary>
public sealed partial class CharacterBook
{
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
            kindList, relationList, leagueList, flags, claims);
    }
}
