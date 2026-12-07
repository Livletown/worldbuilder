// FunctionMapModesValues.cs
//
// WHAT: another part of the FunctionMapModes class ("partial class"): the
// "Rulers' <attribute>" map modes (format 1.16, spec 3.1: "one per
// character attribute, applied to the ruler", e.g. ruler's religion).
// The states shown are the same as on "Rulers" (each top state, a vassal
// drawn in its own colour showing its own ruler); each is coloured by its
// ruler's value of the attribute AT THE NUMBER LOOKED AT, with the
// attribute's own colours (a choice's colour, the number scale, the yes
// and no colours, the text colour; AttributeColours.cs in subset 1.3).
//
// CO-RULERS: one colour per DIFFERENT value: two Catholic co-rulers give
// one Catholic colour, a Catholic and a Pagan give stripes. A ruler with
// no value is left out; nobody with a value leaves the province grey.
//
// KEYS: "ruler-value:" followed by the character attribute's ID, so a
// renamed attribute keeps its saved map mode; these modes come after the
// "Holders of ..." ones, so older maps keep their number keys. The meaning
// items' keys are "v:" followed by the choice's ID for a category (two
// choices with the same name stay apart), else by the value in words
// ("v:12", "v:yes"); ItemLabel turns a key back into words for the names
// on the map.
//
// THE NUMBER LOOKED AT: as for "Rulers", the date shown's order number;
// with the starting values shown, minus infinity, so only values "from
// the start" count.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The "Rulers' &lt;attribute&gt;" map modes (see the file header).</summary>
public static partial class FunctionMapModes
{
    /// <summary>The start of the key of a "Rulers' &lt;attribute&gt;" map mode; the character attribute's ID follows.</summary>
    public const string RulerValuePrefix = "ruler-value:";

    /// <summary>The start of the key of one value's meaning item ("v:Catholic").</summary>
    public const string ValueItemPrefix = "v:";

    /// <summary>True when a level key is a "Rulers' &lt;attribute&gt;" mode.</summary>
    /// <param name="key">A level key, or null.</param>
    /// <returns>True for "ruler-value:...".</returns>
    public static bool IsRulerValueKey(string? key)
    {
        return key != null && key.StartsWith(RulerValuePrefix, StringComparison.Ordinal);
    }

    /// <summary>The key of the "Rulers' &lt;attribute&gt;" mode of a character attribute.</summary>
    /// <param name="attributeId">The character attribute's ID.</param>
    /// <returns>The key, for example "ruler-value:at-1".</returns>
    public static string RulerValueKeyOf(string attributeId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        return RulerValuePrefix + attributeId;
    }

    /// <summary>The character attribute a "Rulers' &lt;attribute&gt;" mode shows, or null (another mode, or the attribute is gone).</summary>
    /// <param name="key">The mode's key.</param>
    /// <param name="book">The characters and their attributes.</param>
    /// <returns>The attribute, or null.</returns>
    public static AttributeDefinition? CharacterAttributeOf(string? key, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return IsRulerValueKey(key) ? book.FindCharacterAttribute(key!.Substring(RulerValuePrefix.Length)) : null;
    }

    // One key per character attribute that can be shown (not a newer app's kind; hidden only when asked).
    private static List<string> RulerValueKeys(CharacterBook book, bool showHidden)
    {
        List<string> keys = new List<string>();
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            if (attribute.Kind != AttributeKind.FromNewerApp && (showHidden || !attribute.Hidden))
            {
                keys.Add(RulerValueKeyOf(attribute.Id));
            }
        }

        return keys;
    }

    // The attribute's name for a title, "(no name)" or "(attribute)" when unknown.
    private static string AttributeNameOf(string key, CharacterBook? book)
    {
        AttributeDefinition? attribute = book == null ? null : CharacterAttributeOf(key, book);
        if (attribute == null)
        {
            return "(attribute)";
        }

        return attribute.Name.Length > 0 ? attribute.Name : "(no name)";
    }

    // One item per different value of the rulers (see the file header).
    private static List<(string Key, MapColour Colour, string Label)> ValueMeaningOf(List<Character> holders, CharacterBook book, string key, double at)
    {
        List<(string, MapColour, string)> items = new List<(string, MapColour, string)>();
        AttributeDefinition? attribute = CharacterAttributeOf(key, book);
        if (attribute == null)
        {
            return items;
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Character holder in holders)
        {
            AttributeValue? value = holder.ValueAt(attribute.Id, at);
            MapColour? colour = AttributeColours.ColourOf(attribute, value);
            if (colour == null)
            {
                continue;  // no value (or one that does not fit): left out
            }

            string label = AttributeColours.Describe(attribute, value);
            string itemKey = ValueItemPrefix + ItemKeyText(attribute, value!, label);
            if (seen.Add(itemKey))
            {
                items.Add((itemKey, colour.Value, label));
            }
        }

        return items;
    }

    /// <summary>
    /// The words of a value's item key, for the names on the map. Example:
    /// "v:cf-sun" on "Rulers' Faith" gives "Sun Church"; "v:12" gives "12".
    /// Works for the state attributes' modes too (format 1.18).
    /// </summary>
    /// <param name="itemKey">An item key starting with "v:".</param>
    /// <param name="modeKey">The mode's key ("ruler-value:..." or "state-value:...").</param>
    /// <param name="book">The characters and their attributes.</param>
    /// <returns>The words.</returns>
    public static string ItemLabel(string itemKey, string modeKey, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(itemKey);
        ArgumentNullException.ThrowIfNull(book);
        string text = itemKey.StartsWith(ValueItemPrefix, StringComparison.Ordinal) ? itemKey.Substring(ValueItemPrefix.Length) : itemKey;
        AttributeDefinition? attribute = CharacterAttributeOf(modeKey, book) ?? StateAttributeOf(modeKey, book);
        if (attribute == null || attribute.Kind != AttributeKind.Category)
        {
            return text;
        }

        CategoryChoice? choice = attribute.FindChoice(text);
        return choice == null ? text : AttributeColours.Describe(attribute, AttributeValue.FromChoice(choice.Id));
    }

    // What follows "v:" in an item key (see the file header). "|" separates
    // the items of a region's key (FunctionColouring, subset 3.1), so it is
    // never left in.
    private static string ItemKeyText(AttributeDefinition attribute, AttributeValue value, string label)
    {
        string text = attribute.Kind == AttributeKind.Category ? value.ChoiceId! : label;
        return text.Replace("|", "/", StringComparison.Ordinal);
    }

    // A ruler's value in words for the status line, or null when they have none.
    private static string? ValueInWords(Character holder, CharacterBook book, string key, double at)
    {
        AttributeDefinition? attribute = CharacterAttributeOf(key, book);
        if (attribute == null)
        {
            return null;
        }

        AttributeValue? value = holder.ValueAt(attribute.Id, at);
        if (value == null || !value.Fits(attribute))
        {
            return null;
        }

        return AttributeColours.Describe(attribute, value);
    }
}
