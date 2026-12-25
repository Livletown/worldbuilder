// DateDraft.cs (subset 3.3 Interface)
//
// WHAT: the rules for what the user types in the date window (step 9): a
// label that is not empty, and a number ("1066", "-250", "1066.5" or
// "1066,5"). Also how a date is written in the date list: "Year 1066  (1066)".
//
// WHY APART FROM THE WINDOW: these rules can then be tested without
// opening any window, and the window (DateDialog.cs) stays short.

using System;
using System.Globalization;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Checks a typed date and writes dates for the list (see the file header).</summary>
public static class DateDraft
{
    /// <summary>The name of the first entry of the date list: the values before any date.</summary>
    public const string StartingName = "Starting values (before any date)";

    /// <summary>Checks what the user typed.</summary>
    /// <param name="label">The typed label.</param>
    /// <param name="numberText">The typed number.</param>
    /// <param name="order">The number, when the text is right.</param>
    /// <returns>Null when both are right; otherwise what is wrong, in plain words.</returns>
    public static string? Check(string label, string numberText, out double order)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(numberText);
        order = 0;
        if (label.Trim().Length == 0)
        {
            return "Give the date a label, for example \"Year 1066\" or \"Fall of the Old Kingdom\".";
        }

        // A comma is read as a decimal point too: French keyboards type
        // "1066,5". But "1,066" is how English writes one thousand and
        // sixty-six: a comma followed by exactly three digits is refused
        // as unclear rather than silently read as 1.066 (review of step 9).
        string trimmed = numberText.Trim();
        int comma = trimmed.IndexOf(',');
        if (comma >= 0 && trimmed.Length - comma - 1 == 3)
        {
            return "Is \"" + trimmed + "\" a thousands separator or a decimal? Type the number without it, for example 1066 or 1066.5.";
        }

        string cleaned = trimmed.Replace(',', '.');
        if (!double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out order) || !double.IsFinite(order))
        {
            return "The number puts the dates in order; type a number such as 1066, -250 or 1066.5.";
        }

        return null;
    }

    /// <summary>Writes a number the short way, with a point for decimals ("1066", "-250", "1066.5").</summary>
    /// <param name="order">The number.</param>
    /// <returns>The text.</returns>
    public static string NumberText(double order)
    {
        return order.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>The number offered for a new date: the whole number after the last date, so that it usually goes at the end.</summary>
    /// <param name="timeline">The dates.</param>
    /// <returns>For example 1067 after 1066.5; 0 when there is no date.</returns>
    public static double NextNumber(Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        return timeline.Dates.Count == 0 ? 0 : Math.Floor(timeline.Dates[timeline.Dates.Count - 1].Order) + 1;
    }

    /// <summary>A date as shown in the date list. Example: "Year 1066  (1066)".</summary>
    /// <param name="date">The date.</param>
    /// <returns>The text.</returns>
    public static string Describe(HistoryDate date)
    {
        ArgumentNullException.ThrowIfNull(date);
        return date.Label + "  (" + NumberText(date.Order) + ")";
    }
}
