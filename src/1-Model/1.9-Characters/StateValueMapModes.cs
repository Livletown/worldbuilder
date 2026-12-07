// StateValueMapModes.cs
//
// WHAT: another part of the FunctionMapModes class ("partial class"): the
// map modes of the STATE attributes (format 1.18, spec 2.4: "each state
// attribute is a map mode, states coloured by their value"), listed under
// every States attribute that has states, after its other modes.
//
// ONE MODE PER DEPTH (the project owner's choice, 7 December 2026): each
// state attribute gets one mode per level of states, like the States
// attribute's own modes: "States: Political system (top states)",
// "States: Political system (1 level down)", and so on. On a level's
// mode, a province is coloured by the value of the state shown for it on
// that level (StateShownOnLevel, subset 1.3: the state above its own
// state on that level, its own state when that one is higher, a vassal
// drawn in its own colour stopping there), at the number looked at. That
// state's OWN value only: a state without one leaves the province grey,
// even when a state above it has one (look at the higher level's mode for
// that). The provinces themselves never get the value (spec 2.4).
//
// KEYS: "state-value:" followed by the level, a colon and the state
// attribute's ID ("state-value:1:at-7"), so a renamed attribute keeps its
// saved map mode. The top level is written without its number
// ("state-value:at-7"), which is also the key 0.29.0 to 0.33.0 saved for
// their single mode, so a saved look keeps working. A level is read only
// when what follows its colon is an attribute ID made by the app ("at-"),
// so an ID typed by hand such as "2:x" is never taken for a level.
// The meaning items' keys are the same
// as on "Rulers' <attribute>" (FunctionMapModesValues.cs): "v:" followed
// by the choice's ID for a category, else by the value in words.
//
// WHY IN THIS CLASS: these modes go through exactly the same doors as the
// rulers' modes (a States attribute, a level key, a number looked at; the
// colouring, legend and status line of subset 3.1 and 3.3), so they reuse
// them instead of adding a third path.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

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

    /// <summary>The key of a state attribute's map mode on one level.</summary>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <param name="level">The level, 0 for the top states.</param>
    /// <returns>The key, for example "state-value:at-1" (top states) or "state-value:2:at-1".</returns>
    public static string StateValueKeyOf(string attributeId, int level = 0)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        if (level <= 0)
        {
            return StateValuePrefix + attributeId;
        }

        return StateValuePrefix + level.ToString(CultureInfo.InvariantCulture) + ":" + attributeId;
    }

    /// <summary>The state attribute a mode shows, or null (another mode, or the attribute is gone).</summary>
    /// <param name="key">The mode's key.</param>
    /// <param name="book">The book holding the state attributes.</param>
    /// <returns>The attribute, or null.</returns>
    public static AttributeDefinition? StateAttributeOf(string? key, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return TryReadStateValueKey(key, out string attributeId, out _) ? book.FindStateAttribute(attributeId) : null;
    }

    /// <summary>
    /// Reads a state attribute mode's key. Example: "state-value:2:at-1"
    /// gives "at-1" and 2; "state-value:at-1" gives "at-1" and 0.
    /// </summary>
    /// <param name="key">The key, or null.</param>
    /// <param name="attributeId">The state attribute's ID ("" when not such a key).</param>
    /// <param name="level">The level (0 when not such a key).</param>
    /// <returns>True for a state attribute mode's key.</returns>
    public static bool TryReadStateValueKey(string? key, out string attributeId, out int level)
    {
        attributeId = "";
        level = 0;
        if (!IsStateValueKey(key))
        {
            return false;
        }

        string rest = key!.Substring(StateValuePrefix.Length);
        int colon = rest.IndexOf(':', StringComparison.Ordinal);
        bool appId = rest.Substring(colon + 1).StartsWith(StableIds.AttributePrefix, StringComparison.Ordinal);
        if (colon > 0 && appId && int.TryParse(rest.Substring(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out int read))
        {
            level = read;
            rest = rest.Substring(colon + 1);
        }

        attributeId = rest;
        return true;
    }

    /// <summary>
    /// The state whose value colours a province on a level's mode, and that
    /// value (see the file header): the state shown on that level, if it
    /// has a fitting value at the number. Example: a province of Dijon in
    /// Burgundy in France, on the top level, gives France and France's value.
    /// </summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="ownStateId">The province's own state, or null (nothing).</param>
    /// <param name="book">The state attributes and values.</param>
    /// <param name="attribute">The state attribute.</param>
    /// <param name="level">The level shown, 0 for the top states.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>The state and its value, or null when that state has none (grey).</returns>
    public static (PoliticalState State, AttributeValue Value)? StateValueShown(AttributeDefinition states, string? ownStateId, CharacterBook book,
        AttributeDefinition attribute, int level, double at)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(attribute);
        PoliticalState? state = ownStateId == null ? null : states.StateShownOnLevel(ownStateId, level);
        if (state == null)
        {
            return null;
        }

        AttributeValue? value = book.StateValueAt(state.Id, attribute.Id, at);
        return value != null && value.Fits(attribute) ? (state, value) : null;
    }

    // One key per state attribute that can be shown (not a newer app's
    // kind; hidden only when asked) and per level, the levels of one
    // attribute together, top states first.
    private static List<string> StateValueKeys(CharacterBook book, bool showHidden, int deepestLevel)
    {
        List<string> keys = new List<string>();
        foreach (AttributeDefinition attribute in book.StateAttributes)
        {
            if (attribute.Kind == AttributeKind.FromNewerApp || (attribute.Hidden && !showHidden))
            {
                continue;
            }

            for (int level = 0; level <= deepestLevel; level++)
            {
                keys.Add(StateValueKeyOf(attribute.Id, level));
            }
        }

        return keys;
    }

    // The mode's name: "Political system (top states)", "(state attribute) (1 level down)" when unknown.
    private static string StateAttributeNameOf(string key, CharacterBook? book)
    {
        TryReadStateValueKey(key, out string attributeId, out int level);
        AttributeDefinition? attribute = book?.FindStateAttribute(attributeId);
        string name = attribute == null ? "(state attribute)" : attribute.Name.Length > 0 ? attribute.Name : "(no name)";
        return name + " (" + StateLevels.NameOf(level) + ")";
    }

    // The attribute and the level a mode shows, and the state and value it gives a province (null: grey).
    private static (PoliticalState State, AttributeValue Value)? ShownFor(AttributeDefinition states, string? ownStateId, CharacterBook book,
        string key, double at, out AttributeDefinition? attribute)
    {
        TryReadStateValueKey(key, out string attributeId, out int level);
        attribute = book.FindStateAttribute(attributeId);
        return attribute == null ? null : StateValueShown(states, ownStateId, book, attribute, level, at);
    }

    // The one item of a province on a state attribute's mode (none: grey).
    private static List<(string Key, MapColour Colour, string Label)> StateValueMeaningOf(AttributeDefinition states, string? ownStateId,
        CharacterBook book, string key, double at)
    {
        List<(string, MapColour, string)> items = new List<(string, MapColour, string)>();
        (PoliticalState State, AttributeValue Value)? shown = ShownFor(states, ownStateId, book, key, at, out AttributeDefinition? attribute);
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
        (PoliticalState State, AttributeValue Value)? shown = ShownFor(states, ownStateId, book, key, at, out AttributeDefinition? attribute);
        if (shown == null)
        {
            return "no value";
        }

        string stateName = shown.Value.State.Name.Length > 0 ? shown.Value.State.Name : "(no name)";
        return AttributeColours.Describe(attribute!, shown.Value.Value) + " (" + stateName + ")";
    }
}
