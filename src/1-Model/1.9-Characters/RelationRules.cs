// RelationRules.cs
//
// WHAT: the rules the relations between states of a book must follow
// (format 1.19, spec 2.5):
//   1. every kind ID, relation ID and league ID is unique;
//   2. a relation and a league name a kind that exists in the book;
//   3. a relation joins two DIFFERENT states;
//   4. a relation, or a stay in a league, ends after it starts (when both
//      numbers are known; ending at its start would cover no number at all);
//   5. a state's stays in one league do not overlap (it cannot join a
//      league it is already in).
// Called by the book's constructor (every change) and by the file reader
// (subset 2.1), so both use the very same rules.
//
// WHAT IS NOT A RULE HERE, AND WHY: a relation's or member's STATE must
// exist. An older app (format 1.18) keeps these lists unchanged while its
// user removes states, so a newer file may name states that are gone.
// Such entries are kept and ignored, never refused (as for functions).
// Two relations of the same kind between the same states at the same time
// are allowed too: harmless, and refusing them would make editing the
// numbers of one of them awkward.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of the relations between states (see the file header).</summary>
public static class RelationRules
{
    /// <summary>Adds a plain sentence for every rule broken.</summary>
    /// <param name="kinds">The kinds of relation.</param>
    /// <param name="relations">The relations between two states.</param>
    /// <param name="leagues">The leagues.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddProblems(IReadOnlyList<RelationKind> kinds, IReadOnlyList<StateRelation> relations, IReadOnlyList<League> leagues,
        List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(relations);
        ArgumentNullException.ThrowIfNull(leagues);
        ArgumentNullException.ThrowIfNull(problems);
        HashSet<string> kindIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (RelationKind kind in kinds)
        {
            if (!kindIds.Add(kind.Id))
            {
                problems.Add("Two kinds of relation have the same ID '" + kind.Id + "'.");
            }
        }

        AddRelationProblems(kindIds, relations, problems);
        AddLeagueProblems(kindIds, leagues, problems);
    }

    /// <summary>Adds the problems of the relations between two states only (rules 1 to 4).</summary>
    /// <param name="kindIds">The IDs of the kinds that exist.</param>
    /// <param name="relations">The relations.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddRelationProblems(ICollection<string> kindIds, IReadOnlyList<StateRelation> relations, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(kindIds);
        ArgumentNullException.ThrowIfNull(relations);
        ArgumentNullException.ThrowIfNull(problems);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (StateRelation relation in relations)
        {
            if (!ids.Add(relation.Id))
            {
                problems.Add("Two relations have the same ID '" + relation.Id + "'.");
            }

            if (!kindIds.Contains(relation.KindId))
            {
                problems.Add("The relation '" + relation.Id + "' is of a kind that does not exist ('" + relation.KindId + "').");
            }

            if (relation.FirstStateId == relation.SecondStateId)
            {
                problems.Add("The relation '" + relation.Id + "' joins a state to itself; a relation joins two different states.");
            }

            if (relation.Span.CoversNothing)
            {
                problems.Add("The relation '" + relation.Id + "' ends (" + CharacterDate.NumberText(relation.Span.End!.Value) + ") before or when it starts ("
                    + CharacterDate.NumberText(relation.Span.Start!.Value) + ").");
            }
        }
    }

    /// <summary>Adds the problems of the leagues only (rules 1, 2, 4 and 5).</summary>
    /// <param name="kindIds">The IDs of the kinds that exist.</param>
    /// <param name="leagues">The leagues.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddLeagueProblems(ICollection<string> kindIds, IReadOnlyList<League> leagues, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(kindIds);
        ArgumentNullException.ThrowIfNull(leagues);
        ArgumentNullException.ThrowIfNull(problems);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (League league in leagues)
        {
            if (!ids.Add(league.Id))
            {
                problems.Add("Two leagues have the same ID '" + league.Id + "'.");
            }

            if (!kindIds.Contains(league.KindId))
            {
                problems.Add("The league '" + league.ShownName + "' is of a kind that does not exist ('" + league.KindId + "').");
            }

            AddMemberProblems(league, problems);
        }
    }

    // Rules 4 and 5 for the stays of one league.
    private static void AddMemberProblems(League league, List<string> problems)
    {
        for (int i = 0; i < league.Members.Count; i++)
        {
            LeagueMember member = league.Members[i];
            if (member.Span.CoversNothing)
            {
                problems.Add("In the league '" + league.ShownName + "', a member leaves (" + CharacterDate.NumberText(member.Span.End!.Value)
                    + ") before or when it joins (" + CharacterDate.NumberText(member.Span.Start!.Value) + ").");
                continue;
            }

            // Each pair of stays of the same state is compared once (j after i).
            for (int j = i + 1; j < league.Members.Count; j++)
            {
                LeagueMember other = league.Members[j];
                if (other.StateId == member.StateId && !other.Span.CoversNothing && member.Span.Overlaps(other.Span))
                {
                    problems.Add("In the league '" + league.ShownName + "', the state '" + member.StateId + "' is a member twice at once ("
                        + member.Span.InWords + " and " + other.Span.InWords + ").");
                }
            }
        }
    }
}
