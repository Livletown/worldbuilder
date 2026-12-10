// TimelineCommands.cs
//
// WHAT: the commands that change the timeline (format 1.26), each one undo
// step: put a period (add it, or change the one with its ID: a form's
// "OK" or a drag of its band), put an event (the same for events), remove
// a period or an event, and choose the state whose rulers make a row.
//
// WHY "PUT" FOR BOTH ADDING AND CHANGING: the form and the dragging hand
// over the whole period as it should be; the timeline then puts it in
// place. The name in the undo list still says which it was ("Add period"
// or "Change period"), worked out when the command is made.

using System;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds a period, or changes the one with its ID (see the file header).</summary>
public sealed class PutPeriodCommand : ITimelineCommand
{
    private readonly TimelinePeriod period;

    /// <summary>Creates the command.</summary>
    /// <param name="period">The period as it should be.</param>
    /// <param name="name">The name in the undo list, for example "Move period" (null: "Put period").</param>
    public PutPeriodCommand(TimelinePeriod period, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(period);
        this.period = period;
        Name = name ?? "Put period";
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public TimelineBook Apply(TimelineBook timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        return period.Equals(timeline.FindPeriod(period.Id)) ? timeline : timeline.WithPeriod(period);
    }
}

/// <summary>Adds an event, or changes the one with its ID (see the file header).</summary>
public sealed class PutEventCommand : ITimelineCommand
{
    private readonly TimelineEvent item;

    /// <summary>Creates the command.</summary>
    /// <param name="item">The event as it should be.</param>
    /// <param name="name">The name in the undo list, for example "Move event" (null: "Put event").</param>
    public PutEventCommand(TimelineEvent item, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        this.item = item;
        Name = name ?? "Put event";
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public TimelineBook Apply(TimelineBook timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        return item.Equals(timeline.FindEvent(item.Id)) ? timeline : timeline.WithEvent(item);
    }
}

/// <summary>Removes a period or an event of the timeline.</summary>
public sealed class RemoveFromTimelineCommand : ITimelineCommand
{
    private readonly string id;

    /// <summary>Creates the command.</summary>
    /// <param name="id">The ID of the period or event.</param>
    public RemoveFromTimelineCommand(string id)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        this.id = id;
    }

    /// <inheritdoc />
    public string Name => id.StartsWith("te-", StringComparison.Ordinal) ? "Remove event" : "Remove period";

    /// <inheritdoc />
    public TimelineBook Apply(TimelineBook timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        return timeline.Without(id);
    }
}

/// <summary>Chooses the state whose rulers make a row of the timeline (or none).</summary>
public sealed class SetRulersRowCommand : ITimelineCommand
{
    private readonly string? stateId;

    /// <summary>Creates the command.</summary>
    /// <param name="stateId">The state's ID, or null for no rulers row.</param>
    public SetRulersRowCommand(string? stateId)
    {
        this.stateId = string.IsNullOrEmpty(stateId) ? null : stateId;
    }

    /// <inheritdoc />
    public string Name => "Show rulers on the timeline";

    /// <inheritdoc />
    public TimelineBook Apply(TimelineBook timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        return timeline.RulersStateId == stateId ? timeline : timeline.WithRulersOf(stateId);
    }
}
