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
// renamed attribute keeps its saved map mode. The meaning items' keys are
// "v:" followed by the value in words ("v:Catholic"), so the names on the
// map can be written without the book ("Catholic").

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

            // "|" separates the items of a region's key (FunctionColouring, subset 3.1).
            string itemKey = ValueItemPrefix + label.Replace("|", "/", StringComparison.Ordinal);
            if (seen.Add(itemKey))
            {
                items.Add((itemKey, colour.Value, label));
            }
        }

        return items;
    }

    // A ruler's value in words for the status line, or null when they have none.
    private static string? ValueInWords(Character holder, CharacterBook book, string key, double at)
    {
        AttributeDefinition? attribute = CharacterAttributeOf(key, book);
        AttributeValue? value = attribute == null ? null : holder.ValueAt(attribute.Id, at);
        return value == null || !value.Fits(attribute!) ? null : AttributeColours.Describe(attribute!, value);
    }
}
