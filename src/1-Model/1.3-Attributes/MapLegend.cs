// MapLegend.cs
//
// WHAT: the legend of one attribute's map mode (step 8): the list of
// colours the map uses, each with its meaning in words and the number of
// provinces that have it. Examples:
//   - culture (a category):  [blue] Breton, 12 provinces; [red] Norman, 7;
//   - population (a number): a gradient from 0 (white) to 50,000 (dark red),
//     plus the smallest and largest values found on the map;
//   - Geography: Region (a group level): one line per region.
// A last line, "(no value)", counts provinces that have no value and are
// shown in the screen's neutral grey.
//
// WHY HERE, IN THE MODEL: a legend says what the map's colours MEAN, which
// is a fact about the map, not about the screen. The window's legend box
// (subset 3.3) and, later, exported pictures (step 11, subset 3.4) both read
// this one list, so they can never disagree. The colours come from the same
// rules as the map itself (AttributeColours.cs).
//
// The legend is computed in one pass over the provinces (a few milliseconds
// for 10,000), so it is simply made again after every change.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Attributes;

/// <summary>One line of a legend: a colour, what it means, and how many provinces (and, in the window since step 10c, cities) have it.</summary>
/// <param name="Colour">The colour on the map, or null for "no value" (the screen's neutral grey).</param>
/// <param name="Label">What the colour means, for example "Breton" or "yes".</param>
/// <param name="ProvinceCount">How many provinces of the map have this colour (since step 10c the window counts cities too).</param>
public sealed record LegendEntry(MapColour? Colour, string Label, int ProvinceCount)
{
    /// <summary>For a line of a map mode of states: the state's ID, so the screen can show its flag (format 1.20); otherwise null.</summary>
    public string? StateId { get; init; }
}

/// <summary>
/// The legend of one attribute's map mode (see the file header).
/// Example: <c>MapLegend legend = MapLegend.For(book, cultureId, null, map.ProvinceIds);</c>
/// </summary>
public sealed class MapLegend
{
    /// <summary>The label of the line that counts provinces without a value.</summary>
    public const string NoValueLabel = "(no value)";

    private MapLegend(string title, IReadOnlyList<LegendEntry> entries, NumberScale? scale, double? smallest, double? largest, int numberCount, string note)
    {
        Title = title;
        Entries = entries;
        Scale = scale;
        SmallestValue = smallest;
        LargestValue = largest;
        NumberCount = numberCount;
        Note = note;
    }

    /// <summary>The title, for example "Culture" or "Geography: Region".</summary>
    public string Title { get; }

    /// <summary>
    /// The lines, in the user's order; "(no value)" last, only when some
    /// province has no value. A number attribute has no coloured lines (see Scale).
    /// </summary>
    public IReadOnlyList<LegendEntry> Entries { get; }

    /// <summary>For a number attribute: its colour scale (shown as a gradient bar); otherwise null.</summary>
    public NumberScale? Scale { get; }

    /// <summary>For a number attribute: the smallest value found on the map, or null when no province has one.</summary>
    public double? SmallestValue { get; }

    /// <summary>For a number attribute: the largest value found on the map, or null when no province has one.</summary>
    public double? LargestValue { get; }

    /// <summary>For a number attribute: how many provinces have a number; otherwise 0.</summary>
    public int NumberCount { get; }

    /// <summary>A sentence to show under the title, or "" for none. Example: "Each province has its own colour."</summary>
    public string Note { get; }

    /// <summary>The legend of the plain map mode, where each province has its own colour.</summary>
    /// <param name="provinceCount">How many provinces the map has.</param>
    /// <returns>A legend with a note and no lines (the colours mean nothing).</returns>
    public static MapLegend ForPlainProvinces(int provinceCount)
    {
        string note = "Each province has its own colour (" + provinceCount + " provinces).";
        return new MapLegend("Provinces", new LegendEntry[0], null, null, null, 0, note);
    }

    /// <summary>
    /// A legend made of ready lines, for map modes that do not colour by an
    /// attribute's values (format 1.15: rulers and holders of functions).
    /// </summary>
    /// <param name="title">The title, for example "States: rulers".</param>
    /// <param name="entries">The lines, in the order to show.</param>
    /// <param name="note">A sentence under the title, or "".</param>
    /// <returns>The legend.</returns>
    public static MapLegend FromLines(string title, IReadOnlyList<LegendEntry> entries, string note)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(note);
        return new MapLegend(title, new List<LegendEntry>(entries), null, null, null, 0, note);
    }

    /// <summary>The legend of one attribute's map mode.</summary>
    /// <param name="book">The attribute book of the map.</param>
    /// <param name="attributeId">The attribute shown.</param>
    /// <param name="levelId">For a group family: the level shown; for States: a level key (StateLevels.cs); otherwise null.</param>
    /// <param name="provinceIds">The IDs of every province of the map (values of other IDs are ignored).</param>
    /// <returns>The legend; an empty one with a note when the attribute does not exist.</returns>
    public static MapLegend For(AttributeBook book, string attributeId, string? levelId, IEnumerable<string> provinceIds)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        AttributeDefinition? attribute = book.Find(attributeId);
        if (attribute == null)
        {
            return new MapLegend("", new LegendEntry[0], null, null, null, 0, "This attribute no longer exists.");
        }

        string title = TitleOf(attribute, levelId);
        if (attribute.Kind == AttributeKind.FromNewerApp)
        {
            return new MapLegend(title, new LegendEntry[0], null, null, null, 0, "Made by a newer version of the app: not shown.");
        }

        // One pass over the provinces: count each value's line (by its key,
        // see KeyOf) and, for numbers, find the smallest and largest value.
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        int withoutValue = 0;
        double? smallest = null;
        double? largest = null;
        foreach (string provinceId in provinceIds)
        {
            AttributeValue? value = book.ValueOf(attributeId, provinceId);
            string? key = value == null || !value.Fits(attribute) ? null : KeyOf(attribute, value, levelId);
            if (key == null)
            {
                withoutValue++;
                continue;
            }

            counts[key] = counts.GetValueOrDefault(key) + 1;
            CountOtherGroups(attribute, value!, levelId, counts);
            if (attribute.Kind == AttributeKind.Number)
            {
                smallest = smallest == null ? value!.Number : Math.Min(smallest.Value, value!.Number);
                largest = largest == null ? value.Number : Math.Max(largest.Value, value.Number);
            }
        }

        List<LegendEntry> entries = LinesOf(attribute, levelId, counts);
        if (withoutValue > 0)
        {
            entries.Add(new LegendEntry(null, NoValueLabel, withoutValue));
        }

        string note = attribute.Kind == AttributeKind.Text ? "The Selection tab shows the texts." : "";
        return new MapLegend(title, entries, attribute.Scale, smallest, largest, counts.GetValueOrDefault("number"), note);
    }

    /// <summary>The title of a map mode, for example "Culture" or "Geography: Region".</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="levelId">For a group family: the level shown; for States: a level key (StateLevels.cs); otherwise null.</param>
    /// <returns>The title; "(no name)" stands for an empty name.</returns>
    public static string TitleOf(AttributeDefinition attribute, string? levelId)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
        if (attribute.Kind == AttributeKind.States && StateLevels.TryReadLevel(levelId, out int level))
        {
            return name + ": " + StateLevels.NameOf(level);
        }

        if (attribute.Kind != AttributeKind.Groups || levelId == null)
        {
            return name;
        }

        int index = attribute.LevelIndex(levelId);
        string levelName = index < 0 || attribute.Levels[index].Name.Length == 0 ? "(no name)" : attribute.Levels[index].Name;
        return name + ": " + levelName;
    }

    // Overlapping families (format 1.11): a province striped in several
    // groups of the level shown counts in each of them, not only in its
    // main group (KeyOf gives the main one).
    private static void CountOtherGroups(AttributeDefinition attribute, AttributeValue value, string? levelId,
        Dictionary<string, int> counts)
    {
        if (attribute.Kind != AttributeKind.Groups || levelId == null || !attribute.GroupsMayOverlap)
        {
            return;
        }

        List<ProvinceGroup> all = attribute.GroupsAtLevel(value.ChoiceId!, levelId);
        for (int i = 1; i < all.Count; i++)
        {
            counts[all[i].Id] = counts.GetValueOrDefault(all[i].Id) + 1;
        }
    }

    // The key of the legend line a value belongs to: the choice's ID, the
    // group's ID on the shown level, the state's ID shown on the level, "yes"/"no", "text", or "number". Null
    // means the value shows no colour (an empty text, or no group on that level).
    private static string? KeyOf(AttributeDefinition attribute, AttributeValue value, string? levelId)
    {
        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                return value.ChoiceId;
            case AttributeKind.Number:
                return "number";
            case AttributeKind.YesNo:
                return value.Yes ? "yes" : "no";
            case AttributeKind.Text:
                return value.Text!.Length > 0 ? "text" : null;
            case AttributeKind.Groups:
                ProvinceGroup? group = levelId == null ? attribute.FindGroup(value.ChoiceId!) : attribute.GroupAtLevel(value.ChoiceId!, levelId);
                return group?.Id;
            case AttributeKind.States:
                return AttributeColours.StateShown(attribute, value, levelId)?.Id;
            default:
                return null;
        }
    }

    // The coloured lines of the legend, in the user's order. Choices and
    // groups are listed even when no province has them (count 0), so the
    // legend also shows which colours are still free to use.
    private static List<LegendEntry> LinesOf(AttributeDefinition attribute, string? levelId, Dictionary<string, int> counts)
    {
        List<LegendEntry> lines = new List<LegendEntry>();
        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                foreach (CategoryChoice choice in attribute.Choices)
                {
                    lines.Add(new LegendEntry(choice.Colour, NameOrPlaceholder(choice.Name), counts.GetValueOrDefault(choice.Id)));
                }

                break;
            case AttributeKind.YesNo:
                lines.Add(new LegendEntry(attribute.YesColour, "yes", counts.GetValueOrDefault("yes")));
                lines.Add(new LegendEntry(attribute.NoColour, "no", counts.GetValueOrDefault("no")));
                break;
            case AttributeKind.Text:
                lines.Add(new LegendEntry(AttributeColours.TextColour, "has a text", counts.GetValueOrDefault("text")));
                break;
            case AttributeKind.Groups:
                foreach (ProvinceGroup group in attribute.Groups)
                {
                    if (levelId == null || group.LevelId == levelId)
                    {
                        lines.Add(new LegendEntry(group.Colour, NameOrPlaceholder(group.Name), counts.GetValueOrDefault(group.Id)));
                    }
                }

                break;
            case AttributeKind.States:
                // Only the states shown somewhere (format 1.12): a map may
                // hold thousands of states, and which level a state is on
                // changes with the date, so "free colours" mean little here.
                bool onLevel = StateLevels.TryReadLevel(levelId, out int level);
                foreach (PoliticalState state in attribute.States)
                {
                    if (counts.ContainsKey(state.Id))
                    {
                        MapColour colour = onLevel ? StateColours.ColourOf(attribute, state, level) : state.Colour;
                        lines.Add(new LegendEntry(colour, NameOrPlaceholder(state.Name), counts[state.Id]) { StateId = state.Id });
                    }
                }

                break;
            case AttributeKind.Number:
                // No lines: a number is shown as a gradient bar (Scale).
                break;
        }

        return lines;
    }

    private static string NameOrPlaceholder(string name)
    {
        return name.Length > 0 ? name : "(no name)";
    }
}
