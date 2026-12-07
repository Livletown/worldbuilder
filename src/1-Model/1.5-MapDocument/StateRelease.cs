// StateRelease.cs
//
// WHAT: "Release" (the project owner's choice B3): at a date after an
// absorption, a state is freed again. Example: Burgundy, absorbed by
// France in 1477, is released in 1600.
//   - From the release date, it lies under no state (independent).
//   - The states it lost at the absorption date (StateLosses.cs) that the
//     user left ticked lie under it again, each with its old kind of link.
//     Unticked ones stay with the absorber.
//   - When asked, the provinces and cities it lost at that date, still
//     held by the state that took them, come back to it.
// The window lists these, all ticked, before the user clicks (the spec).
//
// WHY THE ABSORPTION DATE IS GIVEN: a state may have lost things at
// several dates (an absorption, an earlier war). The window offers every
// such date, the latest first, and the command gives back what was lost
// at the one chosen. With no date given, the state is only made
// independent.
//
// Like the absorption, everything is written as ordinary dated links and
// values from the release date on, so earlier dates still show the
// absorbed state; one undo step takes it back.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// At a date, a state is freed and gets back what it lost at an earlier date (see the file header).
/// Example: <c>new ReleaseStateCommand("at-1", "st-burgundy", "dt-1600", "dt-1477", new[] { "st-dijon" }, true)</c>.
/// </summary>
public sealed class ReleaseStateCommand : ITimeCommand
{
    private readonly string attributeId;
    private readonly string stateId;
    private readonly string releaseDateId;
    private readonly string? lossDateId;
    private readonly HashSet<string> substateIds;
    private readonly bool giveBackItems;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="stateId">The state released.</param>
    /// <param name="releaseDateId">The release date.</param>
    /// <param name="lossDateId">The date of the absorption (one of <see cref="StateLosses.LossDates"/>), or null to only free the state.</param>
    /// <param name="substateIds">The lost states to put back under it (the ticked ones).</param>
    /// <param name="giveBackItems">True to give back the provinces and cities it lost at that date.</param>
    public ReleaseStateCommand(string attributeId, string stateId, string releaseDateId, string? lossDateId,
        IEnumerable<string> substateIds, bool giveBackItems)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(stateId);
        ArgumentNullException.ThrowIfNull(releaseDateId);
        ArgumentNullException.ThrowIfNull(substateIds);
        this.attributeId = attributeId;
        this.stateId = stateId;
        this.releaseDateId = releaseDateId;
        this.lossDateId = lossDateId;
        this.substateIds = new HashSet<string>(substateIds, StringComparer.Ordinal);
        this.giveBackItems = giveBackItems;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Release state"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        PoliticalState? state = attribute?.FindState(stateId);
        HistoryDate? release = history.Timeline.Find(releaseDateId);
        HistoryDate? loss = lossDateId == null ? null : history.Timeline.Find(lossDateId);
        string? refusal = Problem(state, release, loss, lossDateId);
        if (refusal != null)
        {
            return TimeEdit.Refused(refusal);
        }

        StateLossesAt losses = loss == null
            ? new StateLossesAt(new List<LostSubstate>(), new List<string>(), new List<string>())
            : StateLosses.Find(history, attributeId, stateId, loss.Id, release!.Id);
        Dictionary<string, double> orders = DateOrders.Of(history.Timeline);
        List<PoliticalState> changed = new List<PoliticalState> { StateLinks.LinkedAt(state!, release!, orders, null, null) };
        foreach (LostSubstate lost in losses.Substates)
        {
            if (substateIds.Contains(lost.StateId))
            {
                changed.Add(StateLinks.LinkedAt(attribute!.FindState(lost.StateId)!, release, orders, stateId, lost.KindId));
            }
        }

        TimeEdit links = StateLinks.StoreMany(history, attribute!, changed);
        if (links.History == null)
        {
            return links;
        }

        TimedAttributes result = links.History;
        int moved = 0;
        if (giveBackItems && losses.ItemIds.Count > 0)
        {
            result = GiveBackItems(result, losses.ItemIds, release!, out moved);
        }

        if (moved == 0 && ReferenceEquals(result, history))
        {
            return TimeEdit.Refused("Nothing changes: the state is already free at that date, with nothing to give back.");
        }

        return TimeEdit.Done(result);
    }

    // Why the command cannot run, or null when it can.
    private static string? Problem(PoliticalState? state, HistoryDate? release, HistoryDate? loss, string? lossDateId)
    {
        if (state == null)
        {
            return "This state no longer exists.";
        }

        if (release == null || (lossDateId != null && loss == null))
        {
            return "This date no longer exists.";
        }

        return loss != null && loss.Order >= release.Order ? "The release must come after the date of the absorption." : null;
    }

    // Each lost item goes back from the state holding it now. Items are
    // grouped by that state, since StateItems.Move moves from one state.
    private TimedAttributes GiveBackItems(TimedAttributes history, IReadOnlyList<string> itemIds, HistoryDate release, out int moved)
    {
        IReadOnlyDictionary<string, AttributeValue> values = history.StateAt(release.Id).ValuesOf(attributeId);
        Dictionary<string, HashSet<string>> byHolder = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (string itemId in itemIds)
        {
            if (values.TryGetValue(itemId, out AttributeValue? value) && value.ChoiceId != null && value.ChoiceId != stateId)
            {
                if (!byHolder.TryGetValue(value.ChoiceId, out HashSet<string>? items))
                {
                    items = new HashSet<string>(StringComparer.Ordinal);
                    byHolder[value.ChoiceId] = items;
                }

                items.Add(itemId);
            }
        }

        moved = 0;
        TimedAttributes result = history;
        foreach (KeyValuePair<string, HashSet<string>> entry in byHolder)
        {
            (result, int count) = StateItems.Move(result, attributeId, entry.Key, stateId, release, entry.Value);
            moved += count;
        }

        return result;
    }
}
