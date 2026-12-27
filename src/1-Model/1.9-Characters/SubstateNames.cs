// SubstateNames.cs
//
// WHAT: which substate is written over a province, and with which words
// (0.50.0, the project owner's request of 24 December 2026): on any map mode
// of a States attribute, provinces keep the colour they have, and the
// vassals and other lower states inside each coloured area are named.
// Example, on "top states": a province of Dijon in Burgundy in France is
// coloured as France; "Burgundy" is written over it (the next level down),
// or "Dijon" (the lowest states).
//
// THE WORDS under a name:
//   1. what the map mode is about, for the substate ITSELF: on a state
//      attribute's mode its own value ("Republic" over a province coloured
//      by its top state's "Monarchy"), on the rulers' modes its own ruler,
//      its ruler's lineage, or its ruler's value;
//   2. then the state attributes the user ticked. A category or a text is
//      written alone ("Monarchy"); a number or a yes/no needs its
//      attribute's name to mean something ("Army: 12").
// Something the substate does not have is left out.
//
// WHICH STATE COLOURS THE PROVINCE decides where "lower" starts: the level
// of the mode (StateShownOnLevel, subset 1.3); the top state on the rulers'
// modes; the state that has the function on a holders' mode; the partner or
// chosen state on the relations mode (the top state when that mode shows
// nothing for the province). A vassal drawn in its own colour is itself
// the state shown there, so only the states under IT are substates.
//
// WHY HERE (1.9): the words come from the book of characters (state values,
// rulers), like the state panel's (StateSummary.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>Finds and words the substates written on the map (see the file header).</summary>
public static class SubstateNames
{
    /// <summary>The substate written over a province, or null for none.</summary>
    /// <param name="states">The States attribute (as it is at the date shown).</param>
    /// <param name="ownStateId">The province's own state's ID, or null.</param>
    /// <param name="book">The functions and relations, which decide the state shown on the holders' and relations modes.</param>
    /// <param name="modeKey">The level key of the map mode shown ("depth-0", "state-value:at-1", "rulers", ...); null (no level) has no substates.</param>
    /// <param name="lowest">True for the lowest state (the province's own), false for the one just under the state shown.</param>
    /// <param name="at">The number looked at (relations are dated).</param>
    /// <returns>The substate; null when the province has no state, or its own state is the one shown.</returns>
    public static PoliticalState? SubstateOf(AttributeDefinition states, string? ownStateId, CharacterBook book, string? modeKey, bool lowest, double at)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        if (ownStateId == null || modeKey == null)
        {
            return null;
        }

        List<PoliticalState> chain = states.UpperChain(ownStateId);  // from the province's own state up
        string? shownId = StateColouring(states, ownStateId, chain, book, modeKey, at);
        int position = chain.FindIndex(state => state.Id == shownId);
        if (position <= 0)
        {
            return null;
        }

        return lowest ? chain[0] : chain[position - 1];
    }

    // The ID of the state whose colour, value or holders the mode shows for the province (see the file header).
    private static string? StateColouring(AttributeDefinition states, string ownStateId, List<PoliticalState> chain, CharacterBook book,
        string modeKey, double at)
    {
        if (FunctionMapModes.IsRelationsKey(modeKey))
        {
            PoliticalState? tied = FunctionMapModes.RelationStateShown(chain, book, modeKey, at);
            if (tied != null)
            {
                return tied.Id;
            }
        }
        else if (modeKey.StartsWith(FunctionMapModes.HoldersPrefix, StringComparison.Ordinal))
        {
            StateFunction? function = FunctionMapModes.FunctionShown(states, ownStateId, book, modeKey);
            if (function != null)
            {
                return function.StateId;
            }
        }

        if (!StateLevels.TryReadLevel(modeKey, out int level))
        {
            FunctionMapModes.TryReadStateValueKey(modeKey, out _, out level);  // any other mode: level 0, the top state
        }

        return states.StateShownOnLevel(ownStateId, level)?.Id;
    }

    /// <summary>
    /// The text written for a substate: its name, its overlord in brackets
    /// when its kind of link asks for it, then one line per word under it (see
    /// the file header). Example: "Burgundy\nRepublic\nArmy: 12".
    /// </summary>
    /// <param name="states">The States attribute (as it is at the date shown).</param>
    /// <param name="state">The substate.</param>
    /// <param name="book">The state attributes, their values, and the rulers.</param>
    /// <param name="modeKey">The level key of the map mode shown.</param>
    /// <param name="attributeIds">The state attributes the user ticked.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <param name="names">Short or long names of states.</param>
    /// <returns>The lines, separated by "\n"; "" for a state without a name and with nothing to say.</returns>
    public static string TextOf(AttributeDefinition states, PoliticalState state, CharacterBook book, string modeKey, IReadOnlyCollection<string> attributeIds, double at,
        StateNameStyle names)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(modeKey);
        ArgumentNullException.ThrowIfNull(attributeIds);
        List<string> lines = new List<string>();
        foreach (string line in StateColours.MapNameOf(states, state, names).Split('\n'))
        {
            AddLine(lines, line);  // "Burgundy", then "(France)" when its kind of link asks for it
        }

        AttributeDefinition? shown = FunctionMapModes.StateAttributeOf(modeKey, book);
        if (shown != null)
        {
            AddLine(lines, ValueLine(state, book, shown, at));
        }
        else
        {
            AddLine(lines, RulerLine(state, book, modeKey, at));
        }

        HashSet<string> ticked = new HashSet<string>(attributeIds, StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in book.StateAttributes)
        {
            if (ticked.Contains(attribute.Id) && attribute.Id != shown?.Id)
            {
                AddLine(lines, ValueLine(state, book, attribute, at));
            }
        }

        return string.Join("\n", lines);
    }

    // The state's own value in words, "" for none (or a value that no longer fits, or a newer app's kind).
    private static string ValueLine(PoliticalState state, CharacterBook book, AttributeDefinition attribute, double at)
    {
        AttributeValue? value = book.StateValueAt(state.Id, attribute.Id, at);
        if (value == null || !value.Fits(attribute))
        {
            return "";
        }

        string words = AttributeColours.Describe(attribute, value);
        bool needsName = attribute.Kind == AttributeKind.Number || attribute.Kind == AttributeKind.YesNo;
        return needsName && attribute.Name.Length > 0 ? attribute.Name + ": " + words : words;
    }

    // On the rulers' modes: the state's own ruler, their lineage or their value, "" otherwise.
    private static string RulerLine(PoliticalState state, CharacterBook book, string modeKey, double at)
    {
        bool rulersMode = modeKey == FunctionMapModes.RulersKey || modeKey == FunctionMapModes.RulersLineageKey
            || FunctionMapModes.IsRulerValueKey(modeKey);
        StateFunction? head = rulersMode ? book.HeadOf(state.Id) : null;
        if (head == null)
        {
            return "";
        }

        List<string> names = new List<string>();
        foreach ((string _, MapColour _, string label) in FunctionMapModes.MeaningOf(book.HoldersAt(head.Id, at), book, modeKey, at))
        {
            names.Add(label);
        }

        return string.Join(", ", names);
    }

    // Adds a line unless it is empty; line breaks inside a user's text would make lines of their own.
    private static void AddLine(List<string> lines, string text)
    {
        string oneLine = text.Replace("\r", " ").Replace("\n", " ").Trim();
        if (oneLine.Length > 0)
        {
            lines.Add(oneLine);
        }
    }
}
