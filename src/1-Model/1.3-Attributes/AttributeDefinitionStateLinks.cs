// AttributeDefinitionStateLinks.cs
//
// WHAT: the part of AttributeDefinition ("partial class") for the DATED
// LINKS between states (format 1.12, StateLinkChange in StateFamily.cs):
// the link in effect at a date, the states as they are at a date, and
// keeping the stored links when an edit comes back from the date shown.
//
// HOW A DATE IS GIVEN: as for groups' dated moves (AttributeDefinitionDated.cs),
// subset 1.3 knows nothing about dates; the caller (subset 1.4) passes each
// date's ordering number ("orders": date ID to number) and the number wanted.
//
// LINKS CHANGE ONLY THROUGH THEIR OWN COMMANDS: attribute commands and the
// attribute window work on the states as they are at the date shown, but
// never change links (that is SetStateLinkCommand's job, subset 1.5, which
// works on the whole history). So when an edit comes back, each state
// simply gets its stored links again (KeepStoredLinks); links that name a
// state or kind removed by the edit are dropped (WithStatesCleaned).
//
// A CIRCLE AT A DATE: the rules forbid circles at the start, and the link
// command refuses a change that makes one at any date. Deleting a date, or
// a file edited by hand, could still make one at a later date: subset 1.4
// then cuts it for good (TimedAttributes.WithStateCirclesCut). As a last
// safety, the states at a date also cut any circle left (the state that
// closes it is shown under none) rather than stopping the app.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Attributes;

public sealed partial class AttributeDefinition
{
    /// <summary>True when a state of this attribute changes its link at a date (format 1.12).</summary>
    public bool HasStateLinkChanges
    {
        get
        {
            foreach (PoliticalState state in States)
            {
                if (state.LinkChanges.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The dated link change in effect at a date: the latest one at or before it.</summary>
    /// <param name="state">The state.</param>
    /// <param name="orders">Each date's ordering number, by date ID.</param>
    /// <param name="upTo">The number of the date wanted.</param>
    /// <returns>The change, or null when none is in effect yet (the start link holds).</returns>
    public static StateLinkChange? LinkChangeInEffect(PoliticalState state, IReadOnlyDictionary<string, double> orders, double upTo)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(orders);
        StateLinkChange? best = null;
        double bestOrder = double.NegativeInfinity;
        foreach (StateLinkChange change in state.LinkChanges)
        {
            if (orders.TryGetValue(change.DateId, out double order) && order <= upTo && order >= bestOrder)
            {
                best = change;
                bestOrder = order;
            }
        }

        return best;
    }

    /// <summary>
    /// Each state's upper state at a date, as "state ID to upper state ID"
    /// (null = under none). Used to look for circles before a link is changed.
    /// </summary>
    /// <param name="orders">Each date's ordering number, by date ID.</param>
    /// <param name="upTo">The number of the date wanted; null for the start.</param>
    /// <returns>A new table.</returns>
    public Dictionary<string, string?> UppersAt(IReadOnlyDictionary<string, double> orders, double? upTo)
    {
        ArgumentNullException.ThrowIfNull(orders);
        Dictionary<string, string?> uppers = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (PoliticalState state in States)
        {
            StateLinkChange? change = upTo == null ? null : LinkChangeInEffect(state, orders, upTo.Value);
            uppers[state.Id] = change == null ? state.UpperId : change.UpperId;
        }

        return uppers;
    }

    /// <summary>
    /// The attribute as it is at a date: each state's link is the one in
    /// effect then (see the file header for circles). Other kinds, and
    /// States attributes with no dated change, come back unchanged.
    /// </summary>
    /// <param name="orders">Each date's ordering number, by date ID.</param>
    /// <param name="upTo">The number of the date wanted.</param>
    /// <returns>The attribute at that date.</returns>
    public AttributeDefinition WithStateLinksAt(IReadOnlyDictionary<string, double> orders, double upTo)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (Kind != AttributeKind.States || !HasStateLinkChanges)
        {
            return this;
        }

        Dictionary<string, string?> uppers = UppersAt(orders, upTo);
        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState state in States)
        {
            StateLinkChange? change = LinkChangeInEffect(state, orders, upTo);
            states.Add(change == null ? state : state.WithLink(change.UpperId, change.KindId));
        }

        // Cut circles one link at a time (see the file header).
        string? inCircle = StateInCircle(uppers);
        while (inCircle != null)
        {
            uppers[inCircle] = null;
            int index = states.FindIndex(state => state.Id == inCircle);
            states[index] = states[index].WithLink(null, null);
            inCircle = StateInCircle(uppers);
        }

        return WithStates(LinkKinds, states);
    }

    /// <summary>
    /// The edited attribute with this (stored) attribute's links put back
    /// (see the file header). States new in the edit keep their own links.
    /// </summary>
    /// <param name="after">The attribute as an edit left it.</param>
    /// <returns>The attribute to store.</returns>
    public AttributeDefinition KeepStoredLinks(AttributeDefinition after)
    {
        ArgumentNullException.ThrowIfNull(after);
        if (Kind != AttributeKind.States || after.Kind != AttributeKind.States)
        {
            return after;
        }

        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState edited in after.States)
        {
            PoliticalState? stored = FindState(edited.Id);
            states.Add(stored == null ? edited : edited.WithLink(stored.UpperId, stored.KindId).WithLinkChanges(stored.LinkChanges));
        }

        return after.WithStatesCleaned(after.LinkKinds, states);
    }

    /// <summary>The attribute without the dated link changes at one date (used when that date is deleted).</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The attribute; unchanged when nothing happens at that date.</returns>
    public AttributeDefinition WithoutStateLinkChangesAt(string dateId)
    {
        ArgumentNullException.ThrowIfNull(dateId);
        if (Kind != AttributeKind.States || !HasStateLinkChanges)
        {
            return this;
        }

        List<PoliticalState> states = new List<PoliticalState>();
        bool changed = false;
        foreach (PoliticalState state in States)
        {
            List<StateLinkChange> kept = new List<StateLinkChange>(state.LinkChanges);
            if (kept.RemoveAll(change => change.DateId == dateId) > 0)
            {
                changed = true;
                states.Add(state.WithLinkChanges(kept));
            }
            else
            {
                states.Add(state);
            }
        }

        return changed ? WithStates(LinkKinds, states) : this;
    }
}
