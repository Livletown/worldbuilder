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
// Rules, per kind (the project owner's choice of kinds, 5 December 2026):
//   - category: the chosen choice's colour;
//   - number: a blend between the scale's two colours (NumberScale.cs);
//   - yes/no: the yes or the no colour;
//   - text: one colour (TextColour) for "has a text"; the text itself is read
//     in the side panel, since words cannot be turned into colours;
//   - group family (step 7 part B): one map mode per level; a province gets
//     the colour of its group on that level (its own group, or the group
//     that contains it); no group on that level means no colour;
//   - states (format 1.12): one map mode per level; a province gets the
//     colour of the state shown on that level (StateShown below), as the
//     kind of its link asks (StateColours.cs);
//   - no value, or a kind from a newer app: no colour (null); the screen
//     then uses its own neutral grey.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Worldbuilder.Model.Attributes;

/// <summary>Colours and words for attribute values (see the file header).</summary>
public static class AttributeColours
{
    /// <summary>The colour of a province that has a text, in a text attribute's map mode (soft blue).</summary>
    public static readonly MapColour TextColour = new MapColour(0x8F, 0xB3, 0xD9);

    /// <summary>The colour a province gets in an attribute's map mode.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The province's value, or null when it has none.</param>
    /// <param name="levelId">For a group family: the level shown (null: the province's own group). Ignored otherwise.</param>
    /// <returns>The colour, or null for "no colour" (no value).</returns>
    public static MapColour? ColourOf(AttributeDefinition attribute, AttributeValue? value, string? levelId = null)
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
            case AttributeKind.Groups:
                return GroupShown(attribute, value, levelId)?.Colour;
            case AttributeKind.States:
                PoliticalState? shown = StateShown(attribute, value, levelId);
                if (shown == null)
                {
                    return null;
                }

                return StateLevels.TryReadLevel(levelId, out int level) ? StateColours.ColourOf(attribute, shown, level) : shown.Colour;
            default:
                return null;
        }
    }

    /// <summary>
    /// The colours of the stripes of a value on a level, the main colour first:
    /// in an overlapping family (format 1.11), a province whose group lies in
    /// several groups of the level shown is striped in all their colours; a
    /// state whose kind of link asks for it (format 1.33) is striped with its
    /// upper state's colour. Null when there is nothing to stripe.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The province's value, or null.</param>
    /// <param name="levelId">The level shown, or null.</param>
    /// <returns>Two colours or more, or null.</returns>
    public static List<MapColour>? StripesOf(AttributeDefinition attribute, AttributeValue? value, string? levelId)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        if (attribute.Kind == AttributeKind.States)
        {
            return StateStripesOf(attribute, value, levelId);
        }

        if (levelId == null || !attribute.GroupsMayOverlap || value == null || !value.Fits(attribute))
        {
            return null;
        }

        List<ProvinceGroup> groups = attribute.GroupsAtLevel(value.ChoiceId!, levelId);
        if (groups.Count < 2)
        {
            return null;
        }

        List<MapColour> colours = new List<MapColour>();
        foreach (ProvinceGroup group in groups)
        {
            colours.Add(group.Colour);
        }

        return colours;
    }

    // A state's own colour TWICE, then its upper state's: two stripes in
    // three stay its own, so nobody takes it for the upper state's land.
    private static List<MapColour>? StateStripesOf(AttributeDefinition states, AttributeValue? value, string? levelId)
    {
        if (value == null || !value.Fits(states) || !StateLevels.TryReadLevel(levelId, out int level))
        {
            return null;
        }

        PoliticalState? shown = StateShown(states, value, levelId);
        MapColour? stripe = shown == null ? null : StateColours.StripeOf(states, shown, level);
        return stripe == null ? null : new List<MapColour> { shown!.Colour, shown.Colour, stripe.Value };
    }

    /// <summary>A value in words, for example "Breton", "12000", "yes".</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value, or null.</param>
    /// <param name="levelId">For a group family: the level shown (null: the province's own group). Ignored otherwise.</param>
    /// <returns>The words, or "(none)" when there is no value.</returns>
    public static string Describe(AttributeDefinition attribute, AttributeValue? value, string? levelId = null)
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
            case AttributeKind.Groups:
                ProvinceGroup? group = GroupShown(attribute, value, levelId);
                if (group == null)
                {
                    return "(none)";
                }

                return group.Name.Length > 0 ? group.Name : "(a group without a name)";
            case AttributeKind.States:
                PoliticalState? state = StateShown(attribute, value, levelId);
                if (state == null)
                {
                    return "(none)";
                }

                return state.Name.Length > 0 ? state.Name : "(a state without a name)";
            default:
                return "(made by a newer version of the app)";
        }
    }

    // The group of a family value shown on a level (its own group when no level is given).
    private static ProvinceGroup? GroupShown(AttributeDefinition attribute, AttributeValue value, string? levelId)
    {
        return levelId == null ? attribute.FindGroup(value.ChoiceId!) : attribute.GroupAtLevel(value.ChoiceId!, levelId);
    }

    /// <summary>
    /// The state of a States value shown on a level's map mode (format
    /// 1.12): with a level key (StateLevels.cs), the state shown on that
    /// level (AttributeDefinition.StateShownOnLevel); without one, the
    /// province's own state.
    /// </summary>
    /// <param name="attribute">A States attribute.</param>
    /// <param name="value">A value that fits it.</param>
    /// <param name="levelId">A level key, or null.</param>
    /// <returns>The state, or null.</returns>
    public static PoliticalState? StateShown(AttributeDefinition attribute, AttributeValue value, string? levelId)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        ArgumentNullException.ThrowIfNull(value);
        if (value.ChoiceId == null)
        {
            return null;
        }

        if (StateLevels.TryReadLevel(levelId, out int level))
        {
            return attribute.StateShownOnLevel(value.ChoiceId, level);
        }

        return attribute.FindState(value.ChoiceId);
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
