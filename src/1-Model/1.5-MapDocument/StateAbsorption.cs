// StateAbsorption.cs
//
// WHAT: "Absorb" (the project owner's characters-and-states spec, 2.3):
// from a date on, one state takes in another. Example: in 1477, France
// absorbs Burgundy.
//   - The states lying directly under Burgundy at that date now lie under
//     France, each with the kind of link it had (a substate of Burgundy
//     becomes a substate of France).
//   - Burgundy itself, as the user chooses: it becomes a state under
//     France (a chosen kind of link, such as "substate"), or it ENDS: it
//     lies under no state, and its own provinces and cities go to France.
//     A state that ended is simply a state with no province and no state
//     under it from then on: it is not drawn, and "Release" can bring it
//     back (StateRelease.cs).
//
// WHY ORDINARY DATED LINKS AND VALUES (no new part in the file): earlier
// dates still show the old situation, since everything is written "from
// this date on", exactly as if the user had changed each link and painted
// the provinces by hand. One undo step takes it all back.
//
// REFUSED: a state absorbing itself, or a state that lies under it at that
// date (France cannot absorb its own overlord: make it independent first,
// otherwise France would end up under itself).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// From a date on, one state absorbs another (see the file header).
/// Example: <c>new AbsorbStateCommand("at-1", "st-france", "st-burgundy", "dt-1477", null)</c>:
/// Burgundy ends and its provinces go to France.
/// </summary>
public sealed class AbsorbStateCommand : ITimeCommand
{
    private readonly string attributeId;
    private readonly string absorberId;
    private readonly string absorbedId;
    private readonly string? dateId;
    private readonly string? keptKindId;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="absorberId">The state that absorbs.</param>
    /// <param name="absorbedId">The state absorbed.</param>
    /// <param name="dateId">The date of the absorption, or null for the start.</param>
    /// <param name="keptKindId">
    /// The kind of link under which the absorbed state lies under the absorber
    /// from then on; null when it ends (its provinces go to the absorber).
    /// </param>
    public AbsorbStateCommand(string attributeId, string absorberId, string absorbedId, string? dateId, string? keptKindId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(absorberId);
        ArgumentNullException.ThrowIfNull(absorbedId);
        this.attributeId = attributeId;
        this.absorberId = absorberId;
        this.absorbedId = absorbedId;
        this.dateId = dateId;
        this.keptKindId = keptKindId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Absorb state"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        if (attribute == null || attribute.FindState(absorberId) == null || attribute.FindState(absorbedId) == null)
        {
            return TimeEdit.Refused("This state no longer exists.");
        }

        if (absorberId == absorbedId)
        {
            return TimeEdit.Refused("A state cannot absorb itself.");
        }

        if (keptKindId != null && attribute.FindLinkKind(keptKindId) == null)
        {
            return TimeEdit.Refused("This kind of link no longer exists.");
        }

        HistoryDate? date = dateId == null ? null : history.Timeline.Find(dateId);
        if (dateId != null && date == null)
        {
            return TimeEdit.Refused("This date no longer exists.");
        }

        // The states as they lie at that date (the stored attribute is the start).
        Dictionary<string, double> orders = DateOrders.Of(history.Timeline);
        AttributeDefinition atDate = date == null ? attribute : attribute.WithStateLinksAt(orders, date.Order);
        foreach (PoliticalState upper in atDate.UpperChain(absorberId))
        {
            if (upper.Id == absorbedId)
            {
                return TimeEdit.Refused(atDate.FindState(absorberId)!.Name + " lies under " + upper.Name
                    + " at that date: make it independent first.");
            }
        }

        TimeEdit links = StateLinks.StoreMany(history, attribute, ChangedStates(attribute, atDate, date, orders));
        if (links.History == null)
        {
            return links;
        }

        TimedAttributes result = links.History;
        int moved = 0;
        if (keptKindId == null)
        {
            (result, moved) = StateItems.Move(result, attributeId, absorbedId, absorberId, date, null);
        }

        if (moved == 0 && ReferenceEquals(result, history))
        {
            return TimeEdit.Refused("Nothing changes: the state is already absorbed this way at that date.");
        }

        return TimeEdit.Done(result);
    }

    // The absorbed state's direct substates go under the absorber (same
    // kind); the absorbed state goes under it too, or under none (it ends).
    private List<PoliticalState> ChangedStates(AttributeDefinition stored, AttributeDefinition atDate, HistoryDate? date,
        IReadOnlyDictionary<string, double> orders)
    {
        List<PoliticalState> changed = new List<PoliticalState>();
        foreach (PoliticalState state in atDate.States)
        {
            if (state.UpperId == absorbedId)
            {
                changed.Add(StateLinks.LinkedAt(stored.FindState(state.Id)!, date, orders, absorberId, state.KindId));
            }
        }

        string? newUpper = keptKindId == null ? null : absorberId;
        changed.Add(StateLinks.LinkedAt(stored.FindState(absorbedId)!, date, orders, newUpper, keptKindId));
        return changed;
    }
}

// Moves provinces and cities from one state to another at a date (or at
// the start), written "from this date on" like an ordinary edit, so their
// later changes stay. Shared by absorption and release.
internal static class StateItems
{
    // "onlyIds": when given, only these items move (and only if they hold
    // "fromId" at that date). Gives the new history and how many moved.
    public static (TimedAttributes History, int Moved) Move(TimedAttributes history, string attributeId, string fromId, string toId,
        HistoryDate? date, ICollection<string>? onlyIds)
    {
        AttributeBook before = history.StateAt(date?.Id);
        List<KeyValuePair<string, AttributeValue?>> moves = new List<KeyValuePair<string, AttributeValue?>>();
        foreach (KeyValuePair<string, AttributeValue> entry in before.ValuesOf(attributeId))
        {
            if (entry.Value.ChoiceId == fromId && (onlyIds == null || onlyIds.Contains(entry.Key)))
            {
                moves.Add(new KeyValuePair<string, AttributeValue?>(entry.Key, AttributeValue.FromState(toId)));
            }
        }

        if (moves.Count == 0)
        {
            return (history, 0);
        }

        AttributeBook after = before.WithValues(attributeId, moves);
        return (history.WithEdit(before, after, date?.Id), moves.Count);
    }
}
