// CharacterDate.cs
//
// WHAT: one date in a character's life (birth, death, marriage, divorce):
// a NUMBER on the same scale as the history dates' numbers (1032), plus an
// optional TEXT shown instead of the number ("c. 1032", "spring 1032").
// Both may be missing: an empty date means "not known".
//
// WHY A NUMBER AND NOT A HISTORY DATE (the project owner's choice A2, spec
// 1.2): a map may hold thousands of people; if each birth were an entry of
// the history's date list, that list would become unusable. A number on the
// same scale still tells the app who is alive and how old at the date
// shown. The text lets the author stay vague without the app guessing.
//
// It is a "record": two dates with the same number and text are equal.

using System;
using System.Globalization;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A date in a character's life (see the file header).
/// Example: <c>new CharacterDate(1032, "c. 1032")</c>; <c>CharacterDate.Unknown</c> for none.
/// </summary>
public sealed record CharacterDate
{
    /// <summary>A date not known: no number, no text.</summary>
    public static readonly CharacterDate Unknown = new CharacterDate(null, "");

    /// <summary>Creates a date.</summary>
    /// <param name="number">The number on the history's scale, or null when not known.</param>
    /// <param name="text">The text shown instead of the number, or "" for none (spaces around it are removed).</param>
    /// <exception cref="ArgumentException">When the number is not a finite number.</exception>
    public CharacterDate(double? number, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (number != null && !double.IsFinite(number.Value))
        {
            throw new ArgumentException("A date's number must be a finite number.", nameof(number));
        }

        Number = number;
        Text = text.Trim();
    }

    /// <summary>The number on the history's scale (1032), or null when not known.</summary>
    public double? Number { get; }

    /// <summary>The text shown instead of the number ("c. 1032"), or "" for none.</summary>
    public string Text { get; }

    /// <summary>True when neither a number nor a text is given.</summary>
    public bool IsUnknown
    {
        get { return Number == null && Text.Length == 0; }
    }

    /// <summary>
    /// What to show: the text when there is one, else the number, else "?".
    /// Example: (1032, "") shows "1032"; (1032, "c. 1032") shows "c. 1032".
    /// </summary>
    public string Shown
    {
        get
        {
            if (Text.Length > 0)
            {
                return Text;
            }

            return Number == null ? "?" : NumberText(Number.Value);
        }
    }

    /// <summary>Writes a number the same way on every computer ("1032", "1032.5", "-250").</summary>
    /// <param name="number">The number.</param>
    /// <returns>Its text, with a dot for decimals whatever the computer's language.</returns>
    public static string NumberText(double number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reads a number typed by the user: digits, an optional minus sign and a dot or comma for decimals.
    /// Example: "1032" gives 1032; "" gives null (no number); "abc" fails.
    /// </summary>
    /// <param name="text">The text typed.</param>
    /// <param name="number">The number read, or null for an empty text.</param>
    /// <returns>False when the text is neither empty nor a finite number.</returns>
    public static bool TryReadNumber(string text, out double? number)
    {
        ArgumentNullException.ThrowIfNull(text);
        number = null;
        string trimmed = text.Trim().Replace(',', '.');
        if (trimmed.Length == 0)
        {
            return true;
        }

        if (!double.TryParse(trimmed, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double read)
            || !double.IsFinite(read))
        {
            return false;
        }

        number = read;
        return true;
    }
}
