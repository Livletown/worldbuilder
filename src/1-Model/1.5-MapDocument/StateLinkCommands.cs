// StateLinkCommands.cs
//
// WHAT: two commands on the LINKS between states (format 1.12, the
// project owner's choice B2: "state A is under state B from date X", with
// a kind the user created):
//   - SetStateLinkCommand: from a date on, a state lies under another state,
//     as a chosen kind of link (or under none: independent). Without a
//     date, its link at the start changes. Example: from 1477, Burgundy is
//     a substate of France instead of a vassal.
//   - CancelStateLinkCommand: takes a dated link change away again.
// A change at a date that gives back the link the state already had just
// before is not written (the history keeps only real changes), and a
// change that would make the links go round in a circle at any date
// (A under B under A) is refused.
//
// WHY TIME COMMANDS: a dated link belongs to the stored attribute, not to
// the attribute as seen at the date shown. Only the whole history holds
// it (the same reason as MoveGroupCommands.cs). Each is one undo step.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// From a date on (or from the start), a state lies under another state, or under none (see the file header).
/// Example: <c>new SetStateLinkCommand("at-1", "st-burgundy", "st-france", "lk-substate", "dt-1477")</c>.
/// </summary>
public sealed class SetStateLinkCommand : ITimeCommand
{
    private readonly string attributeId;
    private readonly string stateId;
    private readonly string? upperId;
    private readonly string? kindId;
    private readonly string? dateId;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="stateId">The state whose link changes.</param>
    /// <param name="upperId">The state it lies under from then on, or null for none.</param>
    /// <param name="kindId">The kind of link; null exactly when <paramref name="upperId"/> is null.</param>
    /// <param name="dateId">The date the link starts at, or null for the start.</param>
    public SetStateLinkCommand(string attributeId, string stateId, string? upperId, string? kindId, string? dateId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(stateId);
        if ((upperId == null) != (kindId == null))
        {
            throw new ArgumentException("A link needs both an upper state and a kind, or neither.", nameof(kindId));
        }

        this.attributeId = attributeId;
        this.stateId = stateId;
        this.upperId = upperId;
        this.kindId = kindId;
        this.dateId = dateId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return upperId == null ? "Make state independent" : "Link state"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        PoliticalState? state = attribute?.FindState(stateId);
        if (attribute == null || state == null)
        {
            return TimeEdit.Refused("This state no longer exists.");
        }

        if (upperId == stateId)
        {
            return TimeEdit.Refused("A state cannot lie under itself.");
        }

        if ((upperId != null && attribute.FindState(upperId) == null) || (kindId != null && attribute.FindLinkKind(kindId) == null))
        {
            return TimeEdit.Refused("This upper state or kind of link no longer exists.");
        }

        HistoryDate? date = dateId == null ? null : history.Timeline.Find(dateId);
        if (dateId != null && date == null)
        {
            return TimeEdit.Refused("This date no longer exists.");
        }

        PoliticalState linked = StateLinks.LinkedAt(state, date, DateOrders.Of(history.Timeline), upperId, kindId);
        return StateLinks.Store(history, attribute, linked);
    }
}

/// <summary>
/// Takes a state's dated link change away (see the file header).
/// Example: <c>new CancelStateLinkCommand("at-1", "st-burgundy", "dt-1477")</c>.
/// </summary>
public sealed class CancelStateLinkCommand : ITimeCommand
{
    private readonly string attributeId;
    private readonly string stateId;
    private readonly string dateId;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="stateId">The state.</param>
    /// <param name="dateId">The date of the change to take away.</param>
    public CancelStateLinkCommand(string attributeId, string stateId, string dateId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(stateId);
        ArgumentNullException.ThrowIfNull(dateId);
        this.attributeId = attributeId;
        this.stateId = stateId;
        this.dateId = dateId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Cancel link change"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        PoliticalState? state = attribute?.FindState(stateId);
        if (attribute == null || state == null)
        {
            return TimeEdit.Refused("This state no longer exists.");
        }

        List<StateLinkChange> changes = new List<StateLinkChange>(state.LinkChanges);
        if (changes.RemoveAll(change => change.DateId == dateId) == 0)
        {
            return TimeEdit.Refused("This state does not change its link at that date.");
        }

        return StateLinks.Store(history, attribute, state.WithLinkChanges(changes));
    }
}

// What the link commands share (also used by absorption and release,
// StateAbsorption.cs and StateRelease.cs): writing a link at a date, and
// storing changed states after the checks.
internal static class StateLinks
{
    // The state with the link "under upperId, as kindId" from a date on
    // (from the start when the date is null). At a date, it replaces a
    // change already there, and none is written when it gives back the
    // link of just before (the history keeps only real changes).
    public static PoliticalState LinkedAt(PoliticalState state, HistoryDate? date, IReadOnlyDictionary<string, double> orders,
        string? upperId, string? kindId)
    {
        if (date == null)
        {
            return state.WithLink(upperId, kindId);
        }

        List<StateLinkChange> changes = new List<StateLinkChange>(state.LinkChanges);
        changes.RemoveAll(change => change.DateId == date.Id);
        StateLinkChange? before = AttributeDefinition.LinkChangeInEffect(state.WithLinkChanges(changes), orders, date.Order);
        string? upperBefore = before == null ? state.UpperId : before.UpperId;
        string? kindBefore = before == null ? state.KindId : before.KindId;
        if (upperBefore != upperId || kindBefore != kindId)
        {
            changes.Add(new StateLinkChange(date.Id, upperId, kindId));
            changes.Sort((first, second) => orders[first.DateId].CompareTo(orders[second.DateId]));
        }

        return state.WithLinkChanges(changes);
    }

    // Stores one changed state; refused when nothing changes.
    public static TimeEdit Store(TimedAttributes history, AttributeDefinition attribute, PoliticalState changed)
    {
        TimeEdit edit = StoreMany(history, attribute, new List<PoliticalState> { changed });
        if (edit.History != null && edit.History.Starting.Find(attribute.Id)!.SameAs(attribute))
        {
            // Refused rather than done: an empty step would sit in the undo list.
            return TimeEdit.Refused("Nothing changes: the state already has this link at that date.");
        }

        return edit;
    }

    // Stores several changed states at once, refused when the links would
    // go round in a circle at the start or at any date. Unlike Store, a
    // result with nothing changed is given back as done: the caller may
    // change values too, and decides itself.
    public static TimeEdit StoreMany(TimedAttributes history, AttributeDefinition attribute, IReadOnlyList<PoliticalState> changed)
    {
        Dictionary<string, PoliticalState> byId = new Dictionary<string, PoliticalState>(StringComparer.Ordinal);
        foreach (PoliticalState state in changed)
        {
            byId[state.Id] = state;
        }

        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState state in attribute.States)
        {
            states.Add(byId.TryGetValue(state.Id, out PoliticalState? newer) ? newer : state);
        }

        // The attribute's own rules refuse a circle at the start (with a
        // message for files); the history check below finds one at a date.
        AttributeDefinition result;
        try
        {
            result = attribute.WithStates(attribute.LinkKinds, states);
        }
        catch (ArgumentException broken)
        {
            return TimeEdit.Refused(broken.Message.Contains("circle", StringComparison.Ordinal)
                ? "This link would put the state under itself (through other states) at the start."
                : broken.Message);
        }

        string? circleDate = history.DateWithStateCircle(result);
        if (circleDate != null)
        {
            return TimeEdit.Refused("This link would put the state under itself (through other states) at " + circleDate + ".");
        }

        return TimeEdit.Done(result.SameAs(attribute) ? history : history.WithStoredAttribute(result));
    }
}
