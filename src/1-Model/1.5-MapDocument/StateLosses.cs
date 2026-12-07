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
// Both read the same list of losses (AllLosses), so they always agree.
//
// WHY WORKED OUT FROM THE HISTORY, NOT SAVED (the spec's "no format
// change"): an absorption writes only ordinary dated links and values
// (StateAbsorption.cs), so the file says exactly what happened at that
// date. Reading it back finds the same answer, also for an absorption
// made by hand with "Change its link" and painting, and in files made by
// older versions of the app.
//
// "LOST AT A DATE": a state lying under it just before that date and
// under another state (or none) from that date on; a province or city
// whose value was the state just before and ANOTHER STATE from that date
// on (one left with no value is not counted: no state holds it, so there
// is nobody to take it back from).
//
// KNOWN LIMIT: only the link or value in force just before the date
// counts. Something given to the state AT that same date and taken away
// by the absorption at that date is not seen (the absorption replaced
// that change: the history no longer holds it).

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
/// <param name="ItemIds">The provinces and cities it lost, still held by the state that took them.</param>
/// <param name="HolderIds">The states holding those provinces and cities at the release date, each once.</param>
public sealed record StateLossesAt(IReadOnlyList<LostSubstate> Substates, IReadOnlyList<string> ItemIds, IReadOnlyList<string> HolderIds);

/// <summary>Finds what a state lost through history (see the file header).</summary>
public static class StateLosses
{
    // One loss: at a date, a state or an item (province or city) went from
    // the state to "ReceiverId". KindId is the lost state's old kind of
    // link; null for an item.
    private sealed record Loss(string DateId, string Id, bool IsState, string? KindId, string? ReceiverId);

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
        HistoryDate? release = history.Timeline.Find(releaseDateId);
        List<HistoryDate> dates = new List<HistoryDate>();
        if (release == null)
        {
            return dates;
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Loss loss in AllLosses(history, attributeId, stateId))
        {
            HistoryDate date = history.Timeline.Find(loss.DateId)!;
            if (date.Order < release.Order && seen.Add(date.Id))
            {
                dates.Add(date);
            }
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
    /// <returns>The losses; empty lists when a part is missing or the loss date is not before the release.</returns>
    public static StateLossesAt Find(TimedAttributes history, string attributeId, string stateId, string lossDateId, string releaseDateId)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        HistoryDate? loss = history.Timeline.Find(lossDateId);
        HistoryDate? release = history.Timeline.Find(releaseDateId);
        List<LostSubstate> substates = new List<LostSubstate>();
        List<string> itemIds = new List<string>();
        List<string> holderIds = new List<string>();
        if (attribute == null || loss == null || release == null || loss.Order >= release.Order)
        {
            return new StateLossesAt(substates, itemIds, holderIds);
        }

        Dictionary<string, string?> uppersAtRelease = attribute.UppersAt(DateOrders.Of(history.Timeline), release.Order);
        IReadOnlyDictionary<string, AttributeValue> valuesAtRelease = history.StateAt(release.Id).ValuesOf(attributeId);
        foreach (Loss lost in AllLosses(history, attributeId, stateId))
        {
            if (lost.DateId != loss.Id)
            {
                continue;
            }

            if (lost.IsState && uppersAtRelease.TryGetValue(lost.Id, out string? upper) && upper == lost.ReceiverId)
            {
                substates.Add(new LostSubstate(lost.Id, lost.KindId!, lost.ReceiverId));
            }
            else if (!lost.IsState && valuesAtRelease.TryGetValue(lost.Id, out AttributeValue? now) && now.ChoiceId == lost.ReceiverId)
            {
                itemIds.Add(lost.Id);
                if (!holderIds.Contains(lost.ReceiverId!))
                {
                    holderIds.Add(lost.ReceiverId!);
                }
            }
        }

        itemIds.Sort(StringComparer.Ordinal);
        return new StateLossesAt(substates, itemIds, holderIds);
    }

    // Every loss of the state through history: each state's links and each
    // item's values are walked in date order, remembering what held just
    // before each change.
    private static List<Loss> AllLosses(TimedAttributes history, string attributeId, string stateId)
    {
        List<Loss> losses = new List<Loss>();
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        if (attribute == null || attribute.Kind != AttributeKind.States)
        {
            return losses;
        }

        Dictionary<string, double> orders = DateOrders.Of(history.Timeline);
        foreach (PoliticalState state in attribute.States)
        {
            AddStateLosses(losses, attribute, state, orders, stateId);
        }

        foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in history.Log.ChangesOf(attributeId))
        {
            string? value = history.Starting.ValueOf(attributeId, entry.Key)?.ChoiceId;
            foreach (ValueChange change in Sorted(entry.Value, change => change.DateId, orders))
            {
                string? next = change.Value?.ChoiceId;
                if (value == stateId && next != null && next != stateId)
                {
                    losses.Add(new Loss(change.DateId, entry.Key, false, null, next));
                }

                value = next;
            }
        }

        return losses;
    }

    // One state's losses: each time it left "stateId". A lost state whose
    // old kind of link no longer exists is left out: it could not be put
    // back as it was (removing a kind already turns its links to "none").
    private static void AddStateLosses(List<Loss> losses, AttributeDefinition attribute, PoliticalState state,
        IReadOnlyDictionary<string, double> orders, string stateId)
    {
        string? upper = state.UpperId;
        string? kind = state.KindId;
        foreach (StateLinkChange change in Sorted(state.LinkChanges, change => change.DateId, orders))
        {
            if (upper == stateId && change.UpperId != stateId && kind != null && attribute.FindLinkKind(kind) != null)
            {
                losses.Add(new Loss(change.DateId, state.Id, true, kind, change.UpperId));
            }

            upper = change.UpperId;
            kind = change.KindId;
        }
    }

    // The changes whose date still exists, sorted by date.
    private static List<T> Sorted<T>(IEnumerable<T> changes, Func<T, string> dateOf, IReadOnlyDictionary<string, double> orders)
    {
        List<T> sorted = new List<T>();
        foreach (T change in changes)
        {
            if (orders.ContainsKey(dateOf(change)))
            {
                sorted.Add(change);
            }
        }

        sorted.Sort((first, second) => orders[dateOf(first)].CompareTo(orders[dateOf(second)]));
        return sorted;
    }
}
