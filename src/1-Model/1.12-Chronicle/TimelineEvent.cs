// TimelineEvent.cs
//
// WHAT: one event of the timeline (format 1.26), shown in a box under the
// axis, linked to its place. Two kinds, which the project owner wants kept
// apart ("event at d/m/y" and "event from X to Y are two different things"):
//   - an event AT a date (Until is null): a line goes from the box to one
//     point of the axis. Example: "Battle of Waterloo", at 18/6/1815;
//   - an event FROM a date TO a date (Until is set): the box is linked to
//     a stretch of the axis. Example: "World War", from 1914 to 1918.
//
// Never changed in place: "with" expressions make changed copies.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// An event of the timeline (see the file header).
/// Example: <c>new TimelineEvent("te-1", "Waterloo", new TimelineDate(1815, 6, 18))</c>.
/// </summary>
public sealed record TimelineEvent
{
    /// <summary>The colour of a new event's box: an orange red.</summary>
    public static readonly MapColour DefaultColour = new MapColour(230, 90, 60);

    /// <summary>Creates an event.</summary>
    /// <param name="id">A unique ID, for example from <see cref="TimelineBook.NewEventId"/> ("te-...").</param>
    /// <param name="title">Its title; not empty.</param>
    /// <param name="at">Its date, or its first date for an event over a span.</param>
    /// <param name="until">Its last date for an event over a span (not before the first), or null for an event at one date.</param>
    /// <exception cref="ArgumentException">An empty ID or title, or a last date before the first.</exception>
    public TimelineEvent(string id, string title, TimelineDate at, TimelineDate? until = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(at);
        if (title.Trim().Length == 0)
        {
            throw new ArgumentException("An event needs a title.", nameof(title));
        }

        if (until != null && until.Position < at.Position)
        {
            throw new ArgumentException("An event cannot end before it starts.", nameof(until));
        }

        Id = id;
        Title = title;
        At = at;
        Until = until;
    }

    /// <summary>The event's unique ID.</summary>
    public string Id { get; }

    /// <summary>Its title, in bold at the top of its box.</summary>
    public string Title { get; }

    /// <summary>Its date, or its first date for an event over a span.</summary>
    public TimelineDate At { get; }

    /// <summary>Its last date for an event over a span; null for an event at one date.</summary>
    public TimelineDate? Until { get; }

    /// <summary>True for an event from a date to a date.</summary>
    public bool IsSpan => Until != null;

    /// <summary>The colour of its box's frame and link.</summary>
    public MapColour Colour { get; init; } = DefaultColour;

    /// <summary>A short text about the event, shown when the mouse rests on its box and in its form (lines end with "\n"; "" for none).</summary>
    public string Text { get; init; } = "";

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The dates in words: "18/6/1815", or "1914 - 1918" for a span.</summary>
    public string DatesInWords => Until == null ? At.ToString() : At + " - " + Until;

    /// <summary>A copy with other dates (same ID, title, colour, text and kept fields).</summary>
    /// <param name="at">The new date (or first date).</param>
    /// <param name="until">The new last date, or null for an event at one date.</param>
    /// <returns>The moved event.</returns>
    public TimelineEvent WithDates(TimelineDate at, TimelineDate? until)
    {
        return new TimelineEvent(Id, Title, at, until) { Colour = Colour, Text = Text, Extras = Extras };
    }
}
