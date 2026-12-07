// StateValueMapModes.cs
//
// WHAT: another part of the FunctionMapModes class ("partial class"): the
// map modes of the STATE attributes (format 1.18, spec 2.4: "each state
// attribute is a map mode, states coloured by their value"), one per
// state attribute, listed under every States attribute that has states,
// after its other modes ("States: Political system").
//
// WHICH STATE GIVES A PROVINCE ITS COLOUR (inferred, the owner can change
// it): the province's own state if it has a value of the attribute at the
// number looked at, else the state just above it, and so on up to the top
// state; nobody with a value leaves the province grey. So a law set only
// on a kingdom colours its duchies too, while a duchy with its own value
// shows its own. The provinces themselves never get the value (spec 2.4:
// "a state's attribute is NOT given to its provinces"); only the colour on
// this map mode follows the states above.
//
// KEYS: "state-value:" followed by the state attribute's ID, so a renamed
// attribute keeps its saved map mode. The meaning items' keys are the same
// as on "Rulers' <attribute>" (FunctionMapModesValues.cs): "v:" followed
// by the choice's ID for a category, else by the value in words.
//
// WHY IN THIS CLASS: these modes go through exactly the same doors as the
// rulers' modes (a States attribute, a level key, a number looked at; the
// colouring, legend and status line of subset 3.1 and 3.3), so they reuse
// them instead of adding a third path.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The state attribute map modes (see the file header).</summary>
public static partial class FunctionMapModes
{
    /// <summary>The start of the key of a state attribute's map mode; the state attribute's ID follows.</summary>
    public const string StateValuePrefix = "state-value:";

    /// <summary>True when a level key is a state attribute's map mode.</summary>
    /// <param name="key">A level key, or null.</param>
    /// <returns>True for "state-value:...".</returns>
    public static bool IsStateValueKey(string? key)
    {
        return key != null && key.StartsWith(StateValuePrefix, StringComparison.Ordinal);
    }

    /// <summary>The key of the map mode of a state attribute.</summary>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <returns>The key, for example "state-value:at-1".</returns>
    public static string StateValueKeyOf(string attributeId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        return StateValuePrefix + attributeId;
    }

    /// <summary>The state attribute a mode shows, or null (another mode, or the attribute is gone).</summary>
    /// <param name="key">The mode's key.</param>
    /// <param name="book">The book holding the state attributes.</param>
    /// <returns>The attribute, or null.</returns>
    public static AttributeDefinition? StateAttributeOf(string? key, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return IsStateValueKey(key) ? book.FindStateAttribute(key!.Substring(StateValuePrefix.Length)) : null;
    }

    /// <summary>
    /// The state whose value colours a province, and that value (see the
    /// file header): the nearest state from the province's own state upward
    /// that has a fitting value at the number. Example: a province of Dijon
    /// (no value) in France ("Monarchy") gives France and "Monarchy".
    /// </summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="ownStateId">The province's own state, or null (nothing).</param>
    /// <param name="book">The state attributes and values.</param>
    /// <param name="attribute">The state attribute.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>The state and its value, or null when no state above the province has one.</returns>
    public static (PoliticalState State, AttributeValue Value)? StateValueShown(AttributeDefinition states, string? ownStateId, CharacterBook book,
        AttributeDefinition attribute, double at)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(attribute);
        if (ownStateId == null)
        {
            return null;
        }

        foreach (PoliticalState state in states.UpperChain(ownStateId))
        {
            AttributeValue? value = book.StateValueAt(state.Id, attribute.Id, at);
            if (value != null && value.Fits(attribute))
            {
                return (state, value);
            }
        }

        return null;
    }

    // One key per state attribute that can be shown (not a newer app's kind; hidden only when asked).
    private static List<string> StateValueKeys(CharacterBook book, bool showHidden)
    {
        List<string> keys = new List<string>();
        foreach (AttributeDefinition attribute in book.StateAttributes)
        {
            if (attribute.Kind != AttributeKind.FromNewerApp && (showHidden || !attribute.Hidden))
            {
                keys.Add(StateValueKeyOf(attribute.Id));
            }
        }

        return keys;
    }

    // The state attribute's name for a title, "(no name)" or "(state attribute)" when unknown.
    private static string StateAttributeNameOf(string key, CharacterBook? book)
    {
        AttributeDefinition? attribute = book == null ? null : StateAttributeOf(key, book);
        if (attribute == null)
        {
            return "(state attribute)";
        }

        return attribute.Name.Length > 0 ? attribute.Name : "(no name)";
    }

    // The one item of a province on a state attribute's mode (none: grey).
    private static List<(string Key, MapColour Colour, string Label)> StateValueMeaningOf(AttributeDefinition states, string? ownStateId,
        CharacterBook book, string key, double at)
    {
        List<(string, MapColour, string)> items = new List<(string, MapColour, string)>();
        AttributeDefinition? attribute = StateAttributeOf(key, book);
        (PoliticalState State, AttributeValue Value)? shown = attribute == null ? null : StateValueShown(states, ownStateId, book, attribute, at);
        MapColour? colour = shown == null ? null : AttributeColours.ColourOf(attribute!, shown.Value.Value);
        if (colour == null)
        {
            return items;
        }

        string label = AttributeColours.Describe(attribute!, shown!.Value.Value);
        items.Add((ValueItemPrefix + ItemKeyText(attribute!, shown.Value.Value, label), colour.Value, label));
        return items;
    }

    // "Republic (Runios)" for the status line, or "no value".
    private static string StateValueInWords(AttributeDefinition states, string? ownStateId, CharacterBook book, string key, double at)
    {
        AttributeDefinition? attribute = StateAttributeOf(key, book);
        (PoliticalState State, AttributeValue Value)? shown = attribute == null ? null : StateValueShown(states, ownStateId, book, attribute, at);
        if (shown == null)
        {
            return "no value";
        }

        string stateName = shown.Value.State.Name.Length > 0 ? shown.Value.State.Name : "(no name)";
        return AttributeColours.Describe(attribute!, shown.Value.Value) + " (" + stateName + ")";
    }
}
