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
//     and "Holders of Duke" shows every duke when dukes are named so.
//
// WHICH NAMES GET A "HOLDERS" MODE (inferred, to keep the list short):
// every name of a function that is not head of state, and the names of
// heads of state that several states share ("Duke"); a head's name used
// by one state only ("King of Runios") is already on "Rulers".
//
// KEYS: a map mode is an attribute plus a "level key" (MapModeEntry,
// subset 3.3; StateLevels.cs for "depth-0"...). These modes use the keys
// "rulers", "rulers-lineage" and "holders:" followed by the name, so they
// travel through map mode lists, saved looks and exports without new fields.
//
// THE NUMBER LOOKED AT: the order number of the date shown. With the
// starting values shown (no date), minus infinity: only holdings with no
// start number and holders with no birth number count, the same rule as
// "who is alive" (LifeSpan.cs) uses.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The map modes that come from functions (see the file header).</summary>
public static class FunctionMapModes
{
    /// <summary>The key of the "Rulers" map mode.</summary>
    public const string RulersKey = "rulers";

    /// <summary>The key of the "Rulers' lineages" map mode.</summary>
    public const string RulersLineageKey = "rulers-lineage";

    /// <summary>The start of the key of a "Holders of ..." map mode; the function's name follows.</summary>
    public const string HoldersPrefix = "holders:";

    /// <summary>True when a level key is one of these map modes.</summary>
    /// <param name="key">A level key, or null.</param>
    /// <returns>True for "rulers", "rulers-lineage" and "holders:...".</returns>
    public static bool IsFunctionMode(string? key)
    {
        return key == RulersKey || key == RulersLineageKey || (key != null && key.StartsWith(HoldersPrefix, StringComparison.Ordinal));
    }

    /// <summary>
    /// The keys of a States attribute's function map modes, in the order to
    /// list them: none when no state of it has a function.
    /// Example: ["rulers", "rulers-lineage", "holders:Chancellor"].
    /// </summary>
    /// <param name="states">A States attribute.</param>
    /// <param name="book">The characters and functions.</param>
    /// <returns>A new list.</returns>
    public static List<string> KeysOf(AttributeDefinition states, CharacterBook book)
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

        return keys;
    }

    /// <summary>The name of a mode, for lists and legends. Example: "rulers", "holders of Chancellor".</summary>
    /// <param name="key">One of the keys (see <see cref="IsFunctionMode"/>).</param>
    /// <returns>The name.</returns>
    public static string NameOf(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key == RulersKey)
        {
            return "rulers";
        }

        if (key == RulersLineageKey)
        {
            return "rulers' lineages";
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
        if (key == RulersKey || key == RulersLineageKey)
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
    /// left out); otherwise one per holder.
    /// </summary>
    /// <param name="holders">The holders shown (HoldersShown).</param>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="key">The mode's key.</param>
    /// <returns>A new list, empty when nothing is shown (the province is grey).</returns>
    public static List<(string Key, MapColour Colour, string Label)> MeaningOf(List<Character> holders, CharacterBook book, string key)
    {
        ArgumentNullException.ThrowIfNull(holders);
        ArgumentNullException.ThrowIfNull(book);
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
                items.Add((holder.Id, CharacterColours.Of(holder.Id), holder.ShownName));
            }
        }

        return items;
    }

    /// <summary>
    /// The holders in words, for the status line. Example: "Robert and Hugh",
    /// "nobody", "Robert (House Capet)" on "Rulers' lineages".
    /// </summary>
    /// <param name="holders">The holders shown.</param>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="key">The mode's key.</param>
    /// <returns>A short text.</returns>
    public static string InWords(List<Character> holders, CharacterBook book, string key)
    {
        ArgumentNullException.ThrowIfNull(holders);
        ArgumentNullException.ThrowIfNull(book);
        if (holders.Count == 0)
        {
            return "nobody";
        }

        List<string> names = new List<string>();
        foreach (Character holder in holders)
        {
            Lineage? lineage = key == RulersLineageKey ? book.FindLineage(holder.LineageId) : null;
            names.Add(lineage == null ? holder.ShownName : holder.ShownName + " (" + lineage.FullName + ")");
        }

        return names.Count == 1 ? names[0] : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
    }

    /// <summary>
    /// The legend of a mode at a number: one line per holder (or lineage),
    /// counting the provinces of each; a striped province counts in each of
    /// its lines. Provinces showing nobody count in "(no value)".
    /// </summary>
    /// <param name="attributes">The attribute book at the date shown.</param>
    /// <param name="statesId">The States attribute's ID.</param>
    /// <param name="book">The characters and functions.</param>
    /// <param name="key">The mode's key.</param>
    /// <param name="at">The number looked at.</param>
    /// <param name="provinceIds">The provinces (and cities) to count.</param>
    /// <returns>The legend.</returns>
    public static MapLegend LegendOf(AttributeBook attributes, string statesId, CharacterBook book, string key, double at, IEnumerable<string> provinceIds)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(provinceIds);
        AttributeDefinition? states = attributes.Find(statesId);
        if (states == null || states.Kind != AttributeKind.States)
        {
            return MapLegend.FromLines("", new List<LegendEntry>(), "This attribute no longer exists.");
        }

        List<string> order = new List<string>();
        Dictionary<string, LegendEntry> lines = new Dictionary<string, LegendEntry>(StringComparer.Ordinal);
        int nobody = 0;
        foreach (string provinceId in provinceIds)
        {
            AttributeValue? value = attributes.ValueOf(statesId, provinceId);
            string? own = value == null || !value.Fits(states) ? null : value.ChoiceId;
            List<(string Key, MapColour Colour, string Label)> meaning = MeaningOf(HoldersShown(states, own, book, key, at), book, key);
            if (meaning.Count == 0)
            {
                nobody++;
            }

            foreach ((string lineKey, MapColour colour, string label) in meaning)
            {
                if (!lines.TryGetValue(lineKey, out LegendEntry? line))
                {
                    order.Add(lineKey);
                    line = new LegendEntry(colour, label, 0);
                }

                lines[lineKey] = line with { ProvinceCount = line.ProvinceCount + 1 };
            }
        }

        List<LegendEntry> entries = new List<LegendEntry>();
        foreach (string lineKey in order)
        {
            entries.Add(lines[lineKey]);
        }

        if (nobody > 0)
        {
            entries.Add(new LegendEntry(null, MapLegend.NoValueLabel, nobody));
        }

        return MapLegend.FromLines(TitleOf(states, key), entries, "");
    }

    /// <summary>The title of a mode. Example: "States: rulers".</summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="key">The mode's key.</param>
    /// <returns>The title.</returns>
    public static string TitleOf(AttributeDefinition states, string key)
    {
        ArgumentNullException.ThrowIfNull(states);
        return (states.Name.Length > 0 ? states.Name : "(no name)") + ": " + NameOf(key);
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
