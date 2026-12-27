// FunctionMapModes.cs
//
// WHAT: the map modes that come from functions (format 1.15, spec 3.1),
// shown for each States attribute after its levels:
//   - "Rulers": each top state (the state shown on the "top states" map
//     mode, so a vassal drawn in its own colour shows its own ruler) in
//     its head of state's colour (CharacterColours.cs); co-rulers as
//     stripes, a personal union in one colour;
//   - "Rulers' lineages": the same, in the colour of each ruler's lineage;
//   - "Holders of <name>": for each province, the nearest state above it
//     (its own state first) that has a function with that name, in the
//     colour of its holders. Functions belong to one state each, so
//     functions with the same name are matched across states (spec 3.1,
//     inferred): "Holders of Hand of the King" shows every Hand at once,
//     and "Holders of Duke" shows every duke when dukes are named so;
//   - "Rulers' <attribute>" (format 1.16, spec 3.1): one per character
//     attribute, the same states as "Rulers", in the colour of each
//     ruler's value at the number looked at ("Rulers' Religion");
//     FunctionMapModesValues.cs;
//   - "<state attribute>" (format 1.18, spec 2.4): one per state
//     attribute and level of states, each province in the colour of the
//     value of its state shown on that level: StateValueMapModes.cs.
//     These modes show values, not holders: ItemsShown and ShownInWords
//     (FunctionMapModesLegend.cs) are the doors that work for every mode;
//   - "relations of <state>" (format 1.19, spec 2.5): the partners of a
//     chosen state, in the colours of the kinds of relation:
//     RelationMapModes.cs.
//
// WHICH NAMES GET A "HOLDERS" MODE (inferred, to keep the list short):
// every name of a function that is not head of state, and the names of
// heads of state that several states share ("Duke"); a head's name used
// by one state only ("King of Runios") is already on "Rulers".
//
// KEYS: a map mode is an attribute plus a "level key" (MapModeEntry,
// subset 3.3; StateLevels.cs for "depth-0"...). These modes use the keys
// "rulers", "rulers-lineage", "holders:" followed by the name and
// "ruler-value:" followed by the character attribute's ID, so they
// travel through map mode lists, saved looks and exports without new fields.
//
// THE NUMBER LOOKED AT: the order number of the date shown. With the
// starting values shown (no date), minus infinity: only holdings with no
// start number and holders with no birth number count, the same rule as
// "who is alive" (LifeSpan.cs) uses.
//
// The words and the legend of these modes are in FunctionMapModesLegend.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The map modes that come from functions (see the file header).</summary>
public static partial class FunctionMapModes
{
    /// <summary>The key of the "Rulers" map mode.</summary>
    public const string RulersKey = "rulers";

    /// <summary>The key of the "Rulers' lineages" map mode.</summary>
    public const string RulersLineageKey = "rulers-lineage";

    /// <summary>The start of the key of a "Holders of ..." map mode; the function's name follows.</summary>
    public const string HoldersPrefix = "holders:";

    /// <summary>True when a level key is one of these map modes.</summary>
    /// <param name="key">A level key, or null.</param>
    /// <returns>True for "rulers", "rulers-lineage", "holders:...", "ruler-value:...", "state-value:..." and "relations...".</returns>
    public static bool IsFunctionMode(string? key)
    {
        return key == RulersKey || key == RulersLineageKey || (key != null && key.StartsWith(HoldersPrefix, StringComparison.Ordinal))
            || IsRulerValueKey(key) || IsStateValueKey(key) || IsRelationsKey(key);
    }

    /// <summary>
    /// The keys of a States attribute's function map modes, in the order to
    /// list them: the rulers' and holders' modes when a state of it has a
    /// function, then one per state attribute when it has states, then
    /// "relations" when a relation or a league names one of its states.
    /// Example: ["rulers", "rulers-lineage", "holders:Chancellor", "ruler-value:at-1", "state-value:at-2", "relations"].
    /// </summary>
    /// <param name="states">A States attribute.</param>
    /// <param name="book">The characters, functions and character attributes.</param>
    /// <param name="showHidden">False to leave out the modes of hidden character and state attributes (format 1.11 "hidden").</param>
    /// <param name="deepestLevel">The deepest level of states to give state attributes a mode for (one mode per level); null: the deepest level of these states now.</param>
    /// <returns>A new list.</returns>
    public static List<string> KeysOf(AttributeDefinition states, CharacterBook book, bool showHidden = true, int? deepestLevel = null)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        List<string> keys = new List<string>();
        bool anyHead = false;
        Dictionary<string, int> headNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        SortedSet<string> names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PoliticalState state in states.States)
        {
            foreach (StateFunction function in book.FunctionsOf(state.Id))
            {
                if (function.IsHeadOfState)
                {
                    anyHead = true;
                    headNames[function.Name] = headNames.GetValueOrDefault(function.Name) + 1;
                }
                else if (function.Name.Length > 0)
                {
                    names.Add(function.Name);
                }
            }
        }

        foreach (KeyValuePair<string, int> head in headNames)
        {
            if (head.Value > 1 && head.Key.Length > 0)
            {
                names.Add(head.Key);
            }
        }

        if (anyHead)
        {
            keys.Add(RulersKey);
            keys.Add(RulersLineageKey);
        }

        foreach (string name in names)
        {
            keys.Add(HoldersPrefix + name);
        }

        // Last (format 1.16), so the modes of older maps keep their number keys.
        if (anyHead)
        {
            keys.AddRange(RulerValueKeys(book, showHidden));  // FunctionMapModesValues.cs
        }

        // Last of all (format 1.18), for the same reason; they need states, not functions.
        if (states.States.Count > 0)
        {
            keys.AddRange(StateValueKeys(book, showHidden, deepestLevel ?? states.DeepestStateLevel()));  // StateValueMapModes.cs
        }

        // After those (format 1.19), for the same reason: the relations of a chosen state.
        if (HasRelationsMode(states, book))
        {
            keys.Add(RelationsKey);  // RelationMapModes.cs
        }

        return keys;
    }

    /// <summary>The name of a mode, for lists and legends. Example: "rulers", "holders of Chancellor", "rulers' Religion", "Political system".</summary>
    /// <param name="key">One of the keys (see <see cref="IsFunctionMode"/>).</param>
    /// <param name="book">The characters, to name a character or state attribute; null gives "rulers' (attribute)" or "(state attribute)".</param>
    /// <returns>The name.</returns>
    public static string NameOf(string key, CharacterBook? book = null)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (IsStateValueKey(key))
        {
            return StateAttributeNameOf(key, book);  // StateValueMapModes.cs
        }

        if (IsRelationsKey(key))
        {
            return RelationsNameOf(null, key);  // RelationMapModes.cs; TitleOf names the chosen state
        }

        if (IsRulerValueKey(key))
        {
            return "rulers' " + AttributeNameOf(key, book);
        }

        if (key == RulersKey)
        {
            return "rulers";
        }

        if (key == RulersLineageKey)
        {
            return "rulers' dynasties";
        }

        return "holders of " + FunctionNameOf(key);
    }

    /// <summary>
    /// The holders shown for a province's state on a mode at a number (see the file header).
    /// Example: on "Rulers", for a province of Dijon in Burgundy in France: France's head(s) of state.
    /// </summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="ownStateId">The province's own state, or null (no holders).</param>
    /// <param name="book">The characters and functions.</param>
    /// <param name="key">The mode's key.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>A new list, empty when nobody is shown.</returns>
    public static List<Character> HoldersShown(AttributeDefinition states, string? ownStateId, CharacterBook book, string key, double at)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        StateFunction? function = ownStateId == null ? null : FunctionShown(states, ownStateId, book, key);
        return function == null ? new List<Character>() : book.HoldersAt(function.Id, at);
    }

    /// <summary>The function whose holders a mode shows for a province's state, or null.</summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="ownStateId">The province's own state.</param>
    /// <param name="book">The characters and functions.</param>
    /// <param name="key">The mode's key.</param>
    /// <returns>The head of the top state shown (rulers), the nearest function with the name (holders), or null.</returns>
    public static StateFunction? FunctionShown(AttributeDefinition states, string ownStateId, CharacterBook book, string key)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(ownStateId);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(key);
        if (IsStateValueKey(key) || IsRelationsKey(key))
        {
            return null;  // a state attribute's or the relations mode shows values or partners, not holders
        }

        if (key == RulersKey || key == RulersLineageKey || IsRulerValueKey(key))
        {
            PoliticalState? top = states.StateShownOnLevel(ownStateId, 0);
            return top == null ? null : book.HeadOf(top.Id);
        }

        string name = FunctionNameOf(key);
        foreach (PoliticalState state in states.UpperChain(ownStateId))
        {
            StateFunction? found = book.FunctionsOf(state.Id).Find(function => string.Equals(function.Name, name, StringComparison.OrdinalIgnoreCase));
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// What the holders mean on a mode: one item per colour, each a key (to
    /// tell regions and legend lines apart), a colour and a label. On
    /// "Rulers' lineages", one item per lineage (holders without one are
    /// left out); on "Rulers' &lt;attribute&gt;", one per value the rulers
    /// have at the number (rulers without one are left out); otherwise one
    /// per holder.
    /// </summary>
    /// <param name="holders">The holders shown (HoldersShown).</param>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="key">The mode's key.</param>
    /// <param name="at">The number looked at (for the rulers' values, which are dated).</param>
    /// <returns>A new list, empty when nothing is shown (the province is grey).</returns>
    public static List<(string Key, MapColour Colour, string Label)> MeaningOf(List<Character> holders, CharacterBook book, string key, double at)
    {
        ArgumentNullException.ThrowIfNull(holders);
        ArgumentNullException.ThrowIfNull(book);
        if (IsRulerValueKey(key))
        {
            return ValueMeaningOf(holders, book, key, at);  // FunctionMapModesValues.cs
        }

        List<(string, MapColour, string)> items = new List<(string, MapColour, string)>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Character holder in holders)
        {
            if (key == RulersLineageKey)
            {
                Lineage? lineage = book.FindLineage(holder.LineageId);
                if (lineage != null && seen.Add(lineage.Id))
                {
                    items.Add((lineage.Id, lineage.Colour, lineage.FullName));
                }
            }
            else if (seen.Add(holder.Id))
            {
                items.Add((holder.Id, CharacterColours.Of(holder.Id), book.WholeNameOf(holder)));
            }
        }

        return items;
    }

    /// <summary>The title of a mode. Example: "States: rulers", "States: rulers' Religion", "States: relations of Runios".</summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="key">The mode's key.</param>
    /// <param name="book">The characters, to name a character attribute (null: "rulers' (attribute)").</param>
    /// <returns>The title.</returns>
    public static string TitleOf(AttributeDefinition states, string key, CharacterBook? book = null)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(key);
        string name = IsRelationsKey(key) ? RelationsNameOf(states, key) : NameOf(key, book);
        return (states.Name.Length > 0 ? states.Name : "(no name)") + ": " + name;
    }

    /// <summary>The number to look at: the date shown's order number, or minus infinity for the starting values.</summary>
    /// <param name="shownNumber">The date shown's order number, or null.</param>
    /// <returns>The number.</returns>
    public static double NumberLookedAt(double? shownNumber)
    {
        return shownNumber ?? double.NegativeInfinity;
    }

    private static string FunctionNameOf(string key)
    {
        return key.StartsWith(HoldersPrefix, StringComparison.Ordinal) ? key.Substring(HoldersPrefix.Length) : key;
    }
}
