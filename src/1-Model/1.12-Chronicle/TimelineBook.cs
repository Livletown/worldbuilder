// TimelineBook.cs
//
// WHAT: the timeline of one map (format 1.26): its periods (coloured
// bands), its events (boxes under the axis), and which state's rulers are
// shown as a row of their own (the project owner's choice C: "your own
// periods, plus a row made from a state's rulers"). The rulers themselves
// are not stored here: they come from the state's head-of-state function
// (subset 1.9, Reigns.cs), so they always match the Characters window.
//
// Never changed in place: each With... gives a new book, so undo only
// keeps the old one (commands in subset 1.5, TimelineCommands.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// The timeline of a map (see the file header).
/// Example: <c>TimelineBook.Empty.WithPeriod(period).WithEvent(waterloo)</c>.
/// </summary>
public sealed class TimelineBook
{
    /// <summary>A map with no timeline.</summary>
    public static readonly TimelineBook Empty = new TimelineBook(new List<TimelinePeriod>(), new List<TimelineEvent>(), null);

    private readonly List<TimelinePeriod> periods;
    private readonly List<TimelineEvent> events;

    /// <summary>Creates a timeline (the lists are copied).</summary>
    /// <param name="periods">The periods; no two with one ID.</param>
    /// <param name="events">The events; no two with one ID.</param>
    /// <param name="rulersStateId">The state whose rulers make a row, or null for no such row.</param>
    /// <exception cref="ArgumentException">Two periods or two events with one ID.</exception>
    public TimelineBook(IEnumerable<TimelinePeriod> periods, IEnumerable<TimelineEvent> events, string? rulersStateId)
    {
        ArgumentNullException.ThrowIfNull(periods);
        ArgumentNullException.ThrowIfNull(events);
        this.periods = new List<TimelinePeriod>(periods);
        this.events = new List<TimelineEvent>(events);
        CheckUnique(this.periods.ConvertAll(period => period.Id), "period");
        CheckUnique(this.events.ConvertAll(item => item.Id), "event");
        RulersStateId = string.IsNullOrEmpty(rulersStateId) ? null : rulersStateId;
    }

    /// <summary>The periods, in the order they were added.</summary>
    public IReadOnlyList<TimelinePeriod> Periods => periods;

    /// <summary>The events, in the order they were added.</summary>
    public IReadOnlyList<TimelineEvent> Events => events;

    /// <summary>The state whose rulers make a row of the timeline, or null.</summary>
    public string? RulersStateId { get; }

    /// <summary>Fields of the timeline written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>True when there is nothing to save: no period, no event, no rulers row, no kept field.</summary>
    public bool IsEmpty => periods.Count == 0 && events.Count == 0 && RulersStateId == null && Extras.Count == 0;

    /// <summary>Makes a new period ID. Example: "tp-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID.</returns>
    public static string NewPeriodId()
    {
        return StableIds.NewIdLike("tp");
    }

    /// <summary>Makes a new event ID. Example: "te-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID.</returns>
    public static string NewEventId()
    {
        return StableIds.NewIdLike("te");
    }

    /// <summary>Finds a period.</summary>
    /// <param name="id">Its ID.</param>
    /// <returns>The period, or null.</returns>
    public TimelinePeriod? FindPeriod(string id)
    {
        return periods.Find(period => period.Id == id);
    }

    /// <summary>Finds an event.</summary>
    /// <param name="id">Its ID.</param>
    /// <returns>The event, or null.</returns>
    public TimelineEvent? FindEvent(string id)
    {
        return events.Find(item => item.Id == id);
    }

    /// <summary>A copy with a period added, or put in place of the one with its ID.</summary>
    /// <param name="period">The new or changed period.</param>
    /// <returns>The new book.</returns>
    public TimelineBook WithPeriod(TimelinePeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        List<TimelinePeriod> copy = new List<TimelinePeriod>(periods);
        int index = copy.FindIndex(old => old.Id == period.Id);
        if (index >= 0)
        {
            copy[index] = period;
        }
        else
        {
            copy.Add(period);
        }

        return new TimelineBook(copy, events, RulersStateId) { Extras = Extras };
    }

    /// <summary>A copy with an event added, or put in place of the one with its ID.</summary>
    /// <param name="item">The new or changed event.</param>
    /// <returns>The new book.</returns>
    public TimelineBook WithEvent(TimelineEvent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        List<TimelineEvent> copy = new List<TimelineEvent>(events);
        int index = copy.FindIndex(old => old.Id == item.Id);
        if (index >= 0)
        {
            copy[index] = item;
        }
        else
        {
            copy.Add(item);
        }

        return new TimelineBook(periods, copy, RulersStateId) { Extras = Extras };
    }

    /// <summary>A copy without a period or an event (whichever has the ID).</summary>
    /// <param name="id">The ID of a period or an event.</param>
    /// <returns>The new book; the same book when nothing has the ID.</returns>
    public TimelineBook Without(string id)
    {
        if (FindPeriod(id) == null && FindEvent(id) == null)
        {
            return this;
        }

        return new TimelineBook(periods.FindAll(period => period.Id != id), events.FindAll(item => item.Id != id), RulersStateId)
        {
            Extras = Extras,
        };
    }

    /// <summary>A copy showing another state's rulers as a row (null for no rulers row).</summary>
    /// <param name="stateId">The state's ID, or null.</param>
    /// <returns>The new book.</returns>
    public TimelineBook WithRulersOf(string? stateId)
    {
        return new TimelineBook(periods, events, stateId) { Extras = Extras };
    }

    private static void CheckUnique(List<string> ids, string what)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in ids)
        {
            if (!seen.Add(id))
            {
                throw new ArgumentException("Two of the timeline's " + what + "s have the ID '" + id + "'.");
            }
        }
    }
}
