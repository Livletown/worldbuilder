// TimelineDate.cs
//
// WHAT: a date on the timeline (format 1.26): a year, or a month of a year,
// or a day of a month, as the project owner asked ("event at d/m/y, or m/y,
// or y"). Written the French way, day first: "18/5/1804", "5/1804", "1804".
// A year may be negative ("-250") for worlds that count before a year 0.
//
// WHERE IT GOES ON THE AXIS: the timeline's axis uses the same numbers as
// the history dates (a date "Year 1066" has the number 1066), so the
// timeline and the map's dates line up. A year starts at its own number;
// a month adds twelfths; a day adds a thirty-first of a month:
//   Position = Year + (Month - 1) / 12 + (Day - 1) / (12 * 31)
// So "1/7/1804" sits half-way through 1804 (1804.5). WHY 31 days for every
// month: the app knows no calendar (fantasy worlds have their own), so
// every month is given the same room; only the ORDER of dates matters.
//
// It is a "record": two dates with the same parts count as equal.

using System;
using System.Globalization;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// A year, month/year or day/month/year on the timeline (see the file header).
/// Example: <c>new TimelineDate(1804, 5, 18)</c> is "18/5/1804".
/// </summary>
public sealed record TimelineDate
{
    /// <summary>How many days every month is given on the axis (see the file header).</summary>
    public const int DaysPerMonth = 31;

    /// <summary>
    /// The largest year allowed, before or after year 0 (one billion): far
    /// beyond any world's history, and small enough that a date dragged or
    /// counted in days never leaves the range of whole numbers.
    /// </summary>
    public const int MaxYear = 1_000_000_000;

    /// <summary>Creates a date.</summary>
    /// <param name="year">The year (may be negative).</param>
    /// <param name="month">The month, 1 to 12, or null for a whole year.</param>
    /// <param name="day">The day, 1 to 31, or null; a day needs a month.</param>
    /// <exception cref="ArgumentException">A year beyond <see cref="MaxYear"/>, a month or day out of range, or a day without a month.</exception>
    public TimelineDate(int year, int? month = null, int? day = null)
    {
        if (year < -MaxYear || year > MaxYear)
        {
            throw new ArgumentException("A year is from -1,000,000,000 to 1,000,000,000.", nameof(year));
        }

        if (month != null && (month < 1 || month > 12))
        {
            throw new ArgumentException("A month is from 1 to 12.", nameof(month));
        }

        if (day != null && (month == null || day < 1 || day > DaysPerMonth))
        {
            throw new ArgumentException("A day is from 1 to 31, and needs a month.", nameof(day));
        }

        Year = year;
        Month = month;
        Day = day;
    }

    /// <summary>The year.</summary>
    public int Year { get; }

    /// <summary>The month (1 to 12), or null for a whole year.</summary>
    public int? Month { get; }

    /// <summary>The day (1 to 31), or null.</summary>
    public int? Day { get; }

    /// <summary>The date's place on the axis (see the file header). Example: 1/7/1804 gives 1804.5.</summary>
    public double Position
    {
        get
        {
            double position = Year;
            if (Month != null)
            {
                position += (Month.Value - 1) / 12.0;
            }

            if (Day != null)
            {
                position += (Day.Value - 1) / (12.0 * DaysPerMonth);
            }

            return position;
        }
    }

    /// <summary>The date as the author writes it: "18/5/1804", "5/1804" or "1804".</summary>
    /// <returns>The text.</returns>
    public override string ToString()
    {
        string year = Year.ToString(CultureInfo.InvariantCulture);
        if (Month == null)
        {
            return year;
        }

        string month = Month.Value.ToString(CultureInfo.InvariantCulture) + "/" + year;
        return Day == null ? month : Day.Value.ToString(CultureInfo.InvariantCulture) + "/" + month;
    }

    /// <summary>Reads a date written "1804", "5/1804" or "18/5/1804" (a dot may stand for "/"; spaces are ignored).</summary>
    /// <param name="text">The text typed.</param>
    /// <param name="date">The date read, or null when the text is not a date.</param>
    /// <returns>True when the text is a date.</returns>
    public static bool TryParse(string? text, out TimelineDate? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string[] parts = text.Replace(" ", "").Replace('.', '/').Split('/');
        if (parts.Length > 3)
        {
            return false;
        }

        int[] numbers = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            // Only the year (the last part) may have a minus sign.
            NumberStyles style = i == parts.Length - 1 ? NumberStyles.AllowLeadingSign : NumberStyles.None;
            if (!int.TryParse(parts[i], style, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return false;
            }
        }

        int year = numbers[parts.Length - 1];
        int? month = parts.Length >= 2 ? numbers[parts.Length - 2] : null;
        int? day = parts.Length == 3 ? numbers[0] : null;
        if ((month != null && (month < 1 || month > 12)) || (day != null && (day < 1 || day > DaysPerMonth)) || Math.Abs((long)year) > MaxYear)
        {
            return false;
        }

        date = new TimelineDate(year, month, day);
        return true;
    }

    /// <summary>
    /// The date nearest to a place on the axis, as precise as asked: a
    /// whole year, a month, or a day (used when a band or box is dragged).
    /// </summary>
    /// <param name="position">A place on the axis, such as 1804.5.</param>
    /// <param name="withMonth">True for a month (and a year); false for a year only.</param>
    /// <param name="withDay">True for a day too (needs withMonth).</param>
    /// <returns>The nearest date of that precision.</returns>
    public static TimelineDate Nearest(double position, bool withMonth, bool withDay)
    {
        position = Math.Clamp(position, -MaxYear, MaxYear);  // a drag never goes past the years allowed
        if (!withMonth)
        {
            return new TimelineDate((int)Math.Round(position, MidpointRounding.AwayFromZero));
        }

        // Count in the smallest unit asked (months or days) from year 0, rounded.
        int unitsPerYear = withDay ? 12 * DaysPerMonth : 12;
        long units = (long)Math.Round(position * unitsPerYear, MidpointRounding.AwayFromZero);
        int year = (int)Math.Floor(units / (double)unitsPerYear);
        int inYear = (int)(units - (long)year * unitsPerYear);
        int month = (withDay ? inYear / DaysPerMonth : inYear) + 1;
        int? day = withDay ? inYear % DaysPerMonth + 1 : null;
        return new TimelineDate(year, month, day);
    }
}
