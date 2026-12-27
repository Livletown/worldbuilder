// FunctionMapModesLegend.cs
//
// WHAT: another part of the FunctionMapModes class ("partial class"): the
// words and the legend of the map modes that come from functions (format
// 1.15): what a province shows on any mode (ItemsShown, ShownInWords;
// format 1.18 adds the state attributes' modes, which show values, not
// holders; format 1.19 the relations mode, which shows partners), the
// holders in words for the status line ("Robert and Hugh"), and the
// legend, one line per holder (or lineage, or value) with the
// number of provinces of each. Kept apart so each file stays short.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>Words and legend of the function map modes (see the file header).</summary>
public static partial class FunctionMapModes
{
    /// <summary>
    /// What a province shows on any of these modes: one item per colour (a
    /// key, a colour, a label), none for grey. On a state attribute's mode,
    /// the value of its state (StateValueMapModes.cs); on the others, the
    /// meaning of the holders shown (MeaningOf of HoldersShown).
    /// </summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="ownStateId">The province's own state, or null.</param>
    /// <param name="book">The characters, functions and state values.</param>
    /// <param name="key">The mode's key.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>A new list.</returns>
    public static List<(string Key, MapColour Colour, string Label)> ItemsShown(AttributeDefinition states, string? ownStateId, CharacterBook book,
        string key, double at)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(key);
        if (IsStateValueKey(key))
        {
            return StateValueMeaningOf(states, ownStateId, book, key, at);
        }

        if (IsRelationsKey(key))
        {
            return RelationMeaningOf(states, ownStateId, book, key, at);  // RelationMapModes.cs
        }

        return MeaningOf(HoldersShown(states, ownStateId, book, key, at), book, key, at);
    }

    /// <summary>
    /// What a province shows on any of these modes, in words for the status
    /// line. Example: "Robert and Hugh" on "Rulers", "Republic (Runios)" on
    /// "Political system", "no value" or "nobody" when grey.
    /// </summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="ownStateId">The province's own state, or null.</param>
    /// <param name="book">The characters, functions and state values.</param>
    /// <param name="key">The mode's key.</param>
    /// <param name="at">The number looked at.</param>
    /// <returns>A short text.</returns>
    public static string ShownInWords(AttributeDefinition states, string? ownStateId, CharacterBook book, string key, double at)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(key);
        if (IsStateValueKey(key))
        {
            return StateValueInWords(states, ownStateId, book, key, at);
        }

        if (IsRelationsKey(key))
        {
            return RelationInWords(states, ownStateId, book, key, at);  // RelationMapModes.cs
        }

        return InWords(HoldersShown(states, ownStateId, book, key, at), book, key, at);
    }

    /// <summary>
    /// The holders in words, for the status line. Example: "Robert and Hugh",
    /// "nobody", "Robert (House Capet)" on "Rulers' lineages", "Robert
    /// (Catholic)" on "Rulers' Religion".
    /// </summary>
    /// <param name="holders">The holders shown.</param>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="key">The mode's key.</param>
    /// <param name="at">The number looked at (for the rulers' values).</param>
    /// <returns>A short text.</returns>
    public static string InWords(List<Character> holders, CharacterBook book, string key, double at)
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
            string? valueWords = IsRulerValueKey(key) ? ValueInWords(holder, book, key, at) : null;
            string? extra = lineage?.FullName ?? valueWords;
            string name = book.WholeNameOf(holder);
            names.Add(extra == null ? name : name + " (" + extra + ")");
        }

        return names.Count == 1 ? names[0] : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
    }

    /// <summary>
    /// The legend of a mode at a number: one line per holder (or lineage, or
    /// value on a rulers' or state attribute's mode), counting the provinces
    /// of each; a striped province counts in each of its lines. Provinces
    /// showing nobody count in "(no value)".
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
            List<(string Key, MapColour Colour, string Label)> meaning = ItemsShown(states, own, book, key, at);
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

        return MapLegend.FromLines(TitleOf(states, key, book), entries, "");
    }
}
