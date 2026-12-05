// AttributeColours.cs
//
// WHAT: the map-mode rules: which colour a province gets when the map is
// coloured by one attribute, and how its value is written in words (for
// the status line and the side panel).
//
// WHY HERE, IN THE MODEL: the colour of "Breton" or of "12,000 people" is a
// fact about the map, the same on screen and, later, in exported pictures
// (subset 3.4). The screen (3.1) only turns the MapColour into pixels.
//
// Rules, per kind (Alban's choice of kinds, 5 December 2026):
//   - category: the chosen choice's colour;
//   - number: a blend between the scale's two colours (NumberScale.cs);
//   - yes/no: the yes or the no colour;
//   - text: one colour (TextColour) for "has a text"; the text itself is read
//     in the side panel, since words cannot be turned into colours;
//   - no value, or a kind from a newer app: no colour (null); the screen
//     then uses its own neutral grey.

using System;
using System.Globalization;

namespace FantasyMap.Model.Attributes;

/// <summary>Colours and words for attribute values (see the file header).</summary>
public static class AttributeColours
{
    /// <summary>The colour of a province that has a text, in a text attribute's map mode (soft blue).</summary>
    public static readonly MapColour TextColour = new MapColour(0x8F, 0xB3, 0xD9);

    /// <summary>The colour a province gets in an attribute's map mode.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The province's value, or null when it has none.</param>
    /// <returns>The colour, or null for "no colour" (no value).</returns>
    public static MapColour? ColourOf(AttributeDefinition attribute, AttributeValue? value)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        if (value == null || !value.Fits(attribute))
        {
            return null;
        }

        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                return attribute.FindChoice(value.ChoiceId!)!.Colour;
            case AttributeKind.Number:
                return attribute.Scale!.ColourOf(value.Number);
            case AttributeKind.YesNo:
                return value.Yes ? attribute.YesColour : attribute.NoColour;
            case AttributeKind.Text:
                return value.Text!.Length > 0 ? TextColour : null;
            default:
                return null;
        }
    }

    /// <summary>A value in words, for example "Breton", "12000", "yes".</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value, or null.</param>
    /// <returns>The words, or "(none)" when there is no value.</returns>
    public static string Describe(AttributeDefinition attribute, AttributeValue? value)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        if (value == null || !value.Fits(attribute))
        {
            return "(none)";
        }

        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                string name = attribute.FindChoice(value.ChoiceId!)!.Name;
                return name.Length > 0 ? name : "(a choice without a name)";
            case AttributeKind.Number:
                return FormatNumber(value.Number);
            case AttributeKind.YesNo:
                return value.Yes ? "yes" : "no";
            case AttributeKind.Text:
                return value.Text!;
            default:
                return "(made by a newer version of the app)";
        }
    }

    /// <summary>
    /// Writes a number the same way on every computer, with a dot for
    /// decimals ("1234.5"), whatever the computer's language settings.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The shortest text that reads back as the same number.</returns>
    public static string FormatNumber(double number)
    {
        return number.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reads a number typed by the user: a dot or a comma for decimals
    /// ("12.5" or "12,5"), spaces ignored. No thousands separators, so
    /// "1,000" means one, not a thousand (a comma is a decimal sign in
    /// French and many other languages).
    /// </summary>
    /// <param name="text">The typed text.</param>
    /// <param name="number">The number, or 0 when the text is not a number.</param>
    /// <returns>True when the text is a finite number.</returns>
    public static bool TryReadNumber(string? text, out double number)
    {
        number = 0;
        if (text == null)
        {
            return false;
        }

        string cleaned = text.Replace(" ", "").Replace(",", ".");
        bool ok = double.TryParse(cleaned, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture, out number);
        return ok && double.IsFinite(number);
    }
}
