// HistoryDate.cs
//
// WHAT: one date of the map's history (step 9): a text label the author
// writes ("Year 1066", "Third Age 3019", "Spring of the Long Winter") and a
// number that puts the date in order and places it on the timeline.
//
// WHY A LABEL AND A NUMBER (design decision 9b, 4 December 2026): the app is
// not a simulation and knows no calendar. The author may use any calendar,
// era or wording, so the label is free text; the app only needs to know
// which date comes first, which the number tells. The number may be
// negative or have decimals (-250, 1066, 1066.5), and a map may span ten
// years or two thousand. No two dates of a map share a number (Timeline.cs),
// so the order is never in doubt.
//
// It is a "record": two dates with the same content count as equal.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Time;

/// <summary>
/// One date of the history (see the file header).
/// Example: <c>new HistoryDate("dt-1", "Year 1066", 1066)</c>.
/// </summary>
public sealed record HistoryDate
{
    /// <summary>Creates a date.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewDateId ("dt-...").</param>
    /// <param name="label">The text shown to the user; not empty.</param>
    /// <param name="order">The number that sets the date's order; a finite number.</param>
    /// <param name="extras">Fields written by a newer app version, kept unchanged (null means none).</param>
    /// <exception cref="ArgumentException">When the ID or the label is empty, or the number is not finite.</exception>
    public HistoryDate(string id, string label, double order, ExtraFields? extras = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(label);
        if (label.Trim().Length == 0)
        {
            throw new ArgumentException("A date needs a label.", nameof(label));
        }

        if (!double.IsFinite(order))
        {
            throw new ArgumentException("A date's number must be a finite number.", nameof(order));
        }

        Id = id;
        Label = label;
        Order = order;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The date's unique ID.</summary>
    public string Id { get; }

    /// <summary>The text the author wrote, for example "Year 1066".</summary>
    public string Label { get; }

    /// <summary>The number that sets the date's order: a smaller number comes first.</summary>
    public double Order { get; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>A copy with another label and number (same ID and kept fields).</summary>
    /// <param name="label">The new label.</param>
    /// <param name="order">The new number.</param>
    /// <returns>The changed date.</returns>
    public HistoryDate With(string label, double order)
    {
        return new HistoryDate(Id, label, order, Extras);
    }
}
