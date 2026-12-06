// AttributeDefinitionStateRules.cs
//
// WHAT: the part of AttributeDefinition ("partial class") that checks the
// rules of a States attribute (format 1.12, StateFamily.cs) when one is
// built, finds circles in links, and drops links that name a state or a
// kind of link that is gone (WithStatesCleaned).
//
// WHY A SEPARATE FILE: AttributeDefinitionStates.cs stays under the
// 300-line limit, and the rules are easier to read on their own.
//
// HOW CIRCLES ARE FOUND: from each state, walk up the links; meeting a
// state already walked in this same walk means a circle. States already
// known to reach a top state are not walked again, so each state is walked
// about once overall (a common way to find cycles in a graph whose nodes
// have at most one outgoing link).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Attributes;

public sealed partial class AttributeDefinition
{
    // The rules of StateFamily.cs; throws when one is broken.
    private static void CheckStates(StateSet set)
    {
        HashSet<string> kindIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (LinkKind kind in set.Kinds)
        {
            if (!kindIds.Add(kind.Id))
            {
                throw new ArgumentException("Two kinds of link share the ID '" + kind.Id + "'.");
            }
        }

        Dictionary<string, string?> uppers = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (PoliticalState state in set.States)
        {
            if (!uppers.TryAdd(state.Id, state.UpperId))
            {
                throw new ArgumentException("Two states share the ID '" + state.Id + "'.");
            }
        }

        foreach (PoliticalState state in set.States)
        {
            CheckLink(state, state.UpperId, state.KindId, kindIds, uppers);
            HashSet<string> dates = new HashSet<string>(StringComparer.Ordinal);
            foreach (StateLinkChange change in state.LinkChanges)
            {
                if (!dates.Add(change.DateId))
                {
                    throw new ArgumentException("The state '" + state.Name + "' changes its link twice at the same date.");
                }

                CheckLink(state, change.UpperId, change.KindId, kindIds, uppers);
            }
        }

        string? inCircle = StateInCircle(uppers);
        if (inCircle != null)
        {
            throw new ArgumentException("The links between states go round in a circle (through '" + inCircle + "').");
        }
    }

    // One link: an upper state that exists and is not the state itself, with a kind that exists.
    private static void CheckLink(PoliticalState state, string? upperId, string? kindId, HashSet<string> kindIds,
        Dictionary<string, string?> uppers)
    {
        if ((upperId == null) != (kindId == null))
        {
            throw new ArgumentException("The state '" + state.Name + "' has a link without an upper state or without a kind.");
        }

        if (upperId == null)
        {
            return;
        }

        if (upperId == state.Id || !uppers.ContainsKey(upperId))
        {
            throw new ArgumentException("The state '" + state.Name + "' lies under itself or under a state that does not exist.");
        }

        if (!kindIds.Contains(kindId!))
        {
            throw new ArgumentException("The state '" + state.Name + "' is linked by a kind of link that does not exist.");
        }
    }

    /// <summary>
    /// Looks for a circle in links given as "state ID to upper state ID"
    /// (null = under none). Example: A under B and B under A is a circle.
    /// </summary>
    /// <param name="uppers">Each state's upper state.</param>
    /// <returns>The ID of a state in a circle, or null when there is none.</returns>
    public static string? StateInCircle(IReadOnlyDictionary<string, string?> uppers)
    {
        ArgumentNullException.ThrowIfNull(uppers);

        // States already known to lead to a top state: each is walked once
        // overall, so the check stays fast with thousands of states.
        HashSet<string> safe = new HashSet<string>(StringComparer.Ordinal);
        foreach (string start in uppers.Keys)
        {
            HashSet<string> walked = new HashSet<string>(StringComparer.Ordinal);
            string? current = start;
            while (current != null && !safe.Contains(current))
            {
                if (!walked.Add(current))
                {
                    return current;
                }

                uppers.TryGetValue(current, out string? upper);
                current = upper;
            }

            safe.UnionWith(walked);
        }

        return null;
    }

    // The states with every link naming a missing state or kind turned into
    // "under none" (see WithStatesCleaned). A dated change is turned into
    // "under none" AT ITS DATE rather than dropped: dropping it would let the
    // link before it run on, which could close a circle at a later date.
    private static List<PoliticalState> CleanedLinks(List<LinkKind> kinds, List<PoliticalState> states)
    {
        HashSet<string> kindIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (LinkKind kind in kinds)
        {
            kindIds.Add(kind.Id);
        }

        HashSet<string> stateIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (PoliticalState state in states)
        {
            stateIds.Add(state.Id);
        }

        List<PoliticalState> cleaned = new List<PoliticalState>();
        foreach (PoliticalState state in states)
        {
            PoliticalState result = state;
            if (!LinkFits(state.Id, state.UpperId, state.KindId, stateIds, kindIds))
            {
                result = result.WithLink(null, null);
            }

            List<StateLinkChange> kept = new List<StateLinkChange>();
            bool anyChanged = false;
            foreach (StateLinkChange change in state.LinkChanges)
            {
                if (LinkFits(state.Id, change.UpperId, change.KindId, stateIds, kindIds))
                {
                    kept.Add(change);
                }
                else
                {
                    kept.Add(new StateLinkChange(change.DateId, null, null, change.Extras));
                    anyChanged = true;
                }
            }

            cleaned.Add(anyChanged ? result.WithLinkChanges(kept) : result);
        }

        return cleaned;
    }

    // True when a link may stay: "under none", or an existing other state with an existing kind.
    private static bool LinkFits(string stateId, string? upperId, string? kindId, HashSet<string> stateIds, HashSet<string> kindIds)
    {
        if (upperId == null && kindId == null)
        {
            return true;
        }

        return upperId != null && kindId != null && upperId != stateId && stateIds.Contains(upperId) && kindIds.Contains(kindId);
    }
}
