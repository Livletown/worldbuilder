// TimelinePeriod.cs
//
// WHAT: one coloured period of the timeline (format 1.26): an era, a
// regime, a reign... with a name, a colour, a first and a last date, a
// row, and a short text written inside its band. Example, from the
// project owner's model picture: "1st Empire", red, 1804 to 1815.
//
// WHY ROWS: periods inside periods (the kings of the "Restoration") go on
// a row under the main band, as in the picture. Row 0 is the main band,
// row 1 the one under it, and so on (at most MaxRow). The author picks the
// row; two periods of one row may overlap: the panel then draws the later
// one in the list over the other (it keeps the rows the author chose), so
// overlapping periods are best put on different rows.
//
// Never changed in place: "with" expressions make changed copies.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// A coloured period of the timeline (see the file header).
/// Example: <c>new TimelinePeriod("tp-1", "1st Empire", new TimelineDate(1804), new TimelineDate(1815))</c>.
/// </summary>
public sealed record TimelinePeriod
{
    /// <summary>The lowest row a period can be put in (0 is the main band).</summary>
    public const int MaxRow = 4;

    /// <summary>The colour of a new period: a light blue.</summary>
    public static readonly MapColour DefaultColour = new MapColour(120, 200, 230);

    private readonly int row;

    /// <summary>Creates a period.</summary>
    /// <param name="id">A unique ID, for example from <see cref="TimelineBook.NewPeriodId"/> ("tp-...").</param>
    /// <param name="name">Its name; not empty.</param>
    /// <param name="start">Its first date.</param>
    /// <param name="end">Its last date; not before the first.</param>
    /// <exception cref="ArgumentException">An empty ID or name, or an end before the start.</exception>
    public TimelinePeriod(string id, string name, TimelineDate start, TimelineDate end)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        if (name.Trim().Length == 0)
        {
            throw new ArgumentException("A period needs a name.", nameof(name));
        }

        if (end.Position < start.Position)
        {
            throw new ArgumentException("A period cannot end before it starts.", nameof(end));
        }

        Id = id;
        Name = name;
        Start = start;
        End = end;
    }

    /// <summary>The period's unique ID.</summary>
    public string Id { get; }

    /// <summary>Its name, written in its band.</summary>
    public string Name { get; }

    /// <summary>Its first date.</summary>
    public TimelineDate Start { get; }

    /// <summary>Its last date.</summary>
    public TimelineDate End { get; }

    /// <summary>Its colour.</summary>
    public MapColour Colour { get; init; } = DefaultColour;

    /// <summary>Its row: 0 the main band, 1 the row under it... up to <see cref="MaxRow"/>.</summary>
    /// <exception cref="ArgumentException">A row out of range.</exception>
    public int Row
    {
        get => row;
        init
        {
            if (value < 0 || value > MaxRow)
            {
                throw new ArgumentException("A row is from 0 to " + MaxRow + ".", nameof(Row));
            }

            row = value;
        }
    }

    /// <summary>A short text written in the band under the name (lines end with "\n"; "" for none).</summary>
    public string Text { get; init; } = "";

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>A copy with other dates (same ID, name, colour, row, text and kept fields).</summary>
    /// <param name="start">The new first date.</param>
    /// <param name="end">The new last date; not before the first.</param>
    /// <returns>The moved period.</returns>
    public TimelinePeriod WithDates(TimelineDate start, TimelineDate end)
    {
        return new TimelinePeriod(Id, Name, start, end) { Colour = Colour, Row = Row, Text = Text, Extras = Extras };
    }
}
