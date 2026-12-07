// StateLosses.cs
//
// WHAT: finds what a state LOST at a date, so that "Release" can give it
// back (the project owner's choice B3: "Release at a later date frees the
// state and lists its former substates, all ticked; the user unticks
// those that stay with the absorber"). Two questions:
//   - LossDates: at which dates, before the release, did the state lose
//     states lying directly under it, or provinces (or cities)? The
//     latest first: usually the date it was absorbed.
//   - Find: what it lost at one of those dates, and STILL lies where that
//     date put it at the release date (a substate taken by a third state
//     later is not offered back, since releasing would take it from the
//     wrong state).
//
// WHY WORKED OUT FROM THE HISTORY, NOT SAVED (the spec's "no format
// change"): an absorption writes only ordinary dated links and values
// (StateAbsorption.cs), so the file says exactly what happened at that
// date. Reading it back finds the same answer, also for an absorption
// made by hand with "Change its link" and painting, and in files made by
// older versions of the app.
//
// "LOST AT A DATE": a state lying under it just before that date and no
// longer at it; a province whose value was the state just before and is
// another value (or none) from that date on.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A state that lay directly under the released state until a date (see the file header).</summary>
/// <param name="StateId">The lost state.</param>
/// <param name="KindId">The kind of link it had under the released state (it gets it back).</param>
/// <param name="ReceiverId">The state it went under at that date, or null when it became independent.</param>
public sealed record LostSubstate(string StateId, string KindId, string? ReceiverId);

/// <summary>What a state lost at one date and could get back at a release date (see the file header).</summary>
/// <param name="Substates">The states that lay under it, still where that date put them.</param>
/// <param name="ItemIds">The provinces and cities it lost, still with the value that date gave them.</param>
public sealed record StateLossesAt(IReadOnlyList<LostSubstate> Substates, IReadOnlyList<string> ItemIds);

/// <summary>Finds what a state lost through history (see the file header).</summary>
public static class StateLosses
{
    /// <summary>
    /// The dates before a release date at which a state lost substates or
    /// provinces, the latest first. Example: Burgundy, absorbed by France
    /// in 1477, released in 1600: gives Year 1477.
    /// </summary>
    /// <param name="history">The attributes with their history.</param>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="stateId">The state to release.</param>
    /// <param name="releaseDateId">The release date.</param>
    /// <returns>The dates, latest first; empty when nothing was lost (or a part is missing).</returns>
    public static List<HistoryDate> LossDates(TimedAttributes history, string attributeId, string stateId, string releaseDateId)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        HistoryDate? release = history.Timeline.Find(releaseDateId);
        HashSet<string> dateIds = new HashSet<string>(StringComparer.Ordinal);
        if (attribute == null || attribute.Kind != AttributeKind.States || release == null)
        {
            return new List<HistoryDate>();
        }

        Dictionary<string, double> orders = DateOrders.Of(history.Timeline);

        // States: walk each state's own links in date order.
        foreach (PoliticalState state in attribute.States)
        {
            string? upper = state.UpperId;
            foreach (StateLinkChange change in SortedLinks(state, orders))
            {
                if (orders[change.DateId] < release.Order && upper == stateId && change.UpperId != stateId)
                {
                    dateIds.Add(change.DateId);
                }

                upper = change.UpperId;
            }
        }

        // Provinces and cities: walk each one's values in date order.
        foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in history.Log.ChangesOf(attributeId))
        {
            string? value = history.Starting.ValueOf(attributeId, entry.Key)?.ChoiceId;
            foreach (ValueChange change in SortedValues(entry.Value, orders))
            {
                if (orders[change.DateId] < release.Order && value == stateId && change.Value != null && change.Value.ChoiceId != stateId)
                {
                    dateIds.Add(change.DateId);
                }

                value = change.Value?.ChoiceId;
            }
        }

        List<HistoryDate> dates = new List<HistoryDate>();
        foreach (string dateId in dateIds)
        {
            dates.Add(history.Timeline.Find(dateId)!);
        }

        dates.Sort((first, second) => second.Order.CompareTo(first.Order));
        return dates;
    }

    /// <summary>
    /// What a state lost at one date and still lies where that date put it
    /// at the release date (see the file header).
    /// </summary>
    /// <param name="history">The attributes with their history.</param>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="stateId">The state to release.</param>
    /// <param name="lossDateId">The date of the losses (one of <see cref="LossDates"/>).</param>
    /// <param name="releaseDateId">The release date.</param>
    /// <returns>The losses; empty lists when a part is missing.</returns>
    public static StateLossesAt Find(TimedAttributes history, string attributeId, string stateId, string lossDateId, string releaseDateId)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        HistoryDate? loss = history.Timeline.Find(lossDateId);
        HistoryDate? release = history.Timeline.Find(releaseDateId);
        List<LostSubstate> substates = new List<LostSubstate>();
        List<string> itemIds = new List<string>();
        if (attribute == null || attribute.Kind != AttributeKind.States || loss == null || release == null || loss.Order >= release.Order)
        {
            return new StateLossesAt(substates, itemIds);
        }

        Dictionary<string, double> orders = DateOrders.Of(history.Timeline);
        Dictionary<string, string?> uppersAtRelease = attribute.UppersAt(orders, release.Order);
        foreach (PoliticalState state in attribute.States)
        {
            LostSubstate? lost = LostAt(state, loss, orders, stateId);
            if (lost != null && uppersAtRelease[state.Id] == lost.ReceiverId)
            {
                substates.Add(lost);
            }
        }

        IReadOnlyDictionary<string, AttributeValue> valuesAtRelease = history.StateAt(release.Id).ValuesOf(attributeId);
        foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in history.Log.ChangesOf(attributeId))
        {
            string? receiver = ItemLostAt(history, attributeId, entry.Key, entry.Value, loss, orders, stateId);
            if (receiver != null)
            {
                valuesAtRelease.TryGetValue(entry.Key, out AttributeValue? now);
                if (now?.ChoiceId == receiver)
                {
                    itemIds.Add(entry.Key);
                }
            }
        }

        itemIds.Sort(StringComparer.Ordinal);
        return new StateLossesAt(substates, itemIds);
    }

    // The state as lost at that date: it lay under "stateId" just before
    // and has a change at the date that takes it elsewhere; else null.
    private static LostSubstate? LostAt(PoliticalState state, HistoryDate date, IReadOnlyDictionary<string, double> orders, string stateId)
    {
        StateLinkChange? atDate = null;
        List<StateLinkChange> others = new List<StateLinkChange>();
        foreach (StateLinkChange change in state.LinkChanges)
        {
            if (change.DateId == date.Id)
            {
                atDate = change;
            }
            else
            {
                others.Add(change);
            }
        }

        if (atDate == null || atDate.UpperId == stateId)
        {
            return null;
        }

        StateLinkChange? before = AttributeDefinition.LinkChangeInEffect(state.WithLinkChanges(others), orders, date.Order);
        string? upperBefore = before == null ? state.UpperId : before.UpperId;
        string? kindBefore = before == null ? state.KindId : before.KindId;
        return upperBefore == stateId && kindBefore != null ? new LostSubstate(state.Id, kindBefore, atDate.UpperId) : null;
    }

    // The value a province or city got at that date, when it held "stateId"
    // just before and something else from then on; else null. A province
    // left with no value counts as not lost (nothing to take it back from).
    private static string? ItemLostAt(TimedAttributes history, string attributeId, string itemId, IReadOnlyList<ValueChange> changes,
        HistoryDate date, IReadOnlyDictionary<string, double> orders, string stateId)
    {
        string? value = history.Starting.ValueOf(attributeId, itemId)?.ChoiceId;
        foreach (ValueChange change in SortedValues(changes, orders))
        {
            if (change.DateId == date.Id)
            {
                string? next = change.Value?.ChoiceId;
                return value == stateId && next != null && next != stateId ? next : null;
            }

            value = change.Value?.ChoiceId;
        }

        return null;
    }

    private static List<StateLinkChange> SortedLinks(PoliticalState state, IReadOnlyDictionary<string, double> orders)
    {
        List<StateLinkChange> sorted = new List<StateLinkChange>();
        foreach (StateLinkChange change in state.LinkChanges)
        {
            if (orders.ContainsKey(change.DateId))
            {
                sorted.Add(change);
            }
        }

        sorted.Sort((first, second) => orders[first.DateId].CompareTo(orders[second.DateId]));
        return sorted;
    }

    private static List<ValueChange> SortedValues(IReadOnlyList<ValueChange> changes, IReadOnlyDictionary<string, double> orders)
    {
        List<ValueChange> sorted = new List<ValueChange>();
        foreach (ValueChange change in changes)
        {
            if (orders.ContainsKey(change.DateId))
            {
                sorted.Add(change);
            }
        }

        sorted.Sort((first, second) => orders[first.DateId].CompareTo(orders[second.DateId]));
        return sorted;
    }
}
