// Timeline.cs
//
// WHAT: the dates of a map's history, always sorted by their number (the
// first date first). Example: "Year 1000" (1000), "Year 1066" (1066),
// "Fall of Ash" (1204).
//
// WHY IT IS NEVER CHANGED ("immutable"), like the attribute book: every
// change gives a new timeline, so undo just keeps the old one (MapEditor,
// subset 1.5). A map has about 100 dates (design document), so a plain
// list is fast enough; no clever structure is needed.
//
// RULES: every date has its own ID and its own number. Two dates with the
// same number are refused, because then nobody could say which comes first.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Worldbuilder.Model.Time;

/// <summary>
/// The dates of a history, sorted by number (see the file header).
/// Example: <c>Timeline.Empty.WithDate(new HistoryDate("dt-1", "Year 1066", 1066))</c>.
/// </summary>
public sealed class Timeline
{
    /// <summary>A timeline with no date.</summary>
    public static readonly Timeline Empty = new Timeline(ImmutableList<HistoryDate>.Empty);

    private readonly ImmutableList<HistoryDate> dates;

    private Timeline(ImmutableList<HistoryDate> dates)
    {
        this.dates = dates;
    }

    /// <summary>The dates, the first (smallest number) first.</summary>
    public IReadOnlyList<HistoryDate> Dates
    {
        get { return dates; }
    }

    /// <summary>Makes a timeline from dates in any order.</summary>
    /// <param name="dates">The dates.</param>
    /// <returns>The timeline.</returns>
    /// <exception cref="ArgumentException">When two dates share an ID or a number.</exception>
    public static Timeline From(IEnumerable<HistoryDate> dates)
    {
        ArgumentNullException.ThrowIfNull(dates);
        Timeline result = Empty;
        foreach (HistoryDate date in dates)
        {
            result = result.WithDate(date);
        }

        return result;
    }

    /// <summary>Finds a date by ID.</summary>
    /// <param name="dateId">The ID.</param>
    /// <returns>The date, or null when there is none with that ID.</returns>
    public HistoryDate? Find(string? dateId)
    {
        foreach (HistoryDate date in dates)
        {
            if (date.Id == dateId)
            {
                return date;
            }
        }

        return null;
    }

    /// <summary>The date that has this number, if any.</summary>
    /// <param name="order">The number.</param>
    /// <returns>The date, or null.</returns>
    public HistoryDate? FindByOrder(double order)
    {
        foreach (HistoryDate date in dates)
        {
            if (date.Order == order)
            {
                return date;
            }
        }

        return null;
    }

    /// <summary>The date just before another one, or null when it is the first (or unknown).</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The previous date, or null.</returns>
    public HistoryDate? Previous(string dateId)
    {
        int index = IndexOf(dateId);
        return index > 0 ? dates[index - 1] : null;
    }

    /// <summary>The date just after another one, or null when it is the last (or unknown).</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The next date, or null.</returns>
    public HistoryDate? Next(string dateId)
    {
        int index = IndexOf(dateId);
        return index >= 0 && index < dates.Count - 1 ? dates[index + 1] : null;
    }

    /// <summary>A new timeline with one more date, put in its place by its number.</summary>
    /// <param name="date">The new date.</param>
    /// <returns>The new timeline.</returns>
    /// <exception cref="ArgumentException">When a date with the same ID or the same number exists.</exception>
    public Timeline WithDate(HistoryDate date)
    {
        ArgumentNullException.ThrowIfNull(date);
        if (Find(date.Id) != null)
        {
            throw new ArgumentException("A date with the ID '" + date.Id + "' already exists.", nameof(date));
        }

        CheckNumberIsFree(date, null);
        return new Timeline(dates.Insert(PlaceFor(dates, date.Order), date));
    }

    /// <summary>A new timeline where a date has a new label or number (it moves to its new place).</summary>
    /// <param name="date">The changed date, with the ID of an existing one.</param>
    /// <returns>The new timeline.</returns>
    /// <exception cref="ArgumentException">When no date has that ID, or another date has the same number.</exception>
    public Timeline WithChangedDate(HistoryDate date)
    {
        ArgumentNullException.ThrowIfNull(date);
        HistoryDate old = Find(date.Id)
            ?? throw new ArgumentException("No date has the ID '" + date.Id + "'.", nameof(date));
        CheckNumberIsFree(date, old.Id);
        ImmutableList<HistoryDate> without = dates.Remove(old);
        return new Timeline(without.Insert(PlaceFor(without, date.Order), date));
    }

    /// <summary>A new timeline without a date.</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The new timeline, or this same one when there is no such date.</returns>
    public Timeline WithoutDate(string dateId)
    {
        HistoryDate? old = Find(dateId);
        return old == null ? this : new Timeline(dates.Remove(old));
    }

    /// <summary>The position of a date in the list (0 for the first), or -1 when unknown.</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The position, or -1.</returns>
    public int IndexOf(string? dateId)
    {
        for (int index = 0; index < dates.Count; index++)
        {
            if (dates[index].Id == dateId)
            {
                return index;
            }
        }

        return -1;
    }

    private void CheckNumberIsFree(HistoryDate date, string? exceptId)
    {
        HistoryDate? same = FindByOrder(date.Order);
        if (same != null && same.Id != exceptId)
        {
            throw new ArgumentException("The date '" + same.Label + "' already has the number " + date.Order + ".", nameof(date));
        }
    }

    // Where a date with this number goes so the list stays sorted.
    private static int PlaceFor(ImmutableList<HistoryDate> list, double order)
    {
        int place = 0;
        while (place < list.Count && list[place].Order < order)
        {
            place++;
        }

        return place;
    }
}
