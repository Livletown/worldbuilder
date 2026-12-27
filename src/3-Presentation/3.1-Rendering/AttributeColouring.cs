// AttributeColouring.cs
//
// WHAT: the map mode of one user-created attribute (step 7): each province
// gets the colour of its value (the rules are in the model, subset 1.3,
// AttributeColours.cs); a province without a value gets a neutral grey.
// For a group family (step 7 part B), one level is shown: each province
// gets the colour of its group on that level.
//
// Since step 10c cities have values too: the same map mode also colours
// each city's square (ICityColouring, used by FeaturePainter).
//
// Since 0.19.0 it also names regions (IRegionNaming): the key of a value is
// "c:" and the choice's ID for a category, "g:" and the group's ID on the
// shown level for a group family, "y:"/"n:" for yes/no, "#:" and the number,
// "t:" and the text. Only categories and groups have names to write on the
// map; the other kinds still give keys, for the borders between values.
//
// WHY A FUNCTION FOR THE BOOK: the attribute book is replaced by a new one
// at every change (it is never changed in place). Asking "what is the book
// now?" each time means this colouring never shows old values.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Colours provinces by one attribute (see the file header).</summary>
public sealed class AttributeColouring : IProvinceColouring, ICityColouring, IRegionNaming, IStripedColouring
{
    /// <summary>The colour of a province that has no value (light grey).</summary>
    public static readonly Color NoValueColour = Color.FromRgb(0xD9, 0xD9, 0xD9);

    private readonly Func<AttributeBook> currentBook;

    /// <summary>Creates the map mode of one attribute.</summary>
    /// <param name="currentBook">Gives the current attribute book, for example <c>() =&gt; editor.Attributes</c>.</param>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="levelId">For a group family: the level to show (null: each province's own group).</param>
    public AttributeColouring(Func<AttributeBook> currentBook, string attributeId, string? levelId = null)
    {
        ArgumentNullException.ThrowIfNull(currentBook);
        ArgumentNullException.ThrowIfNull(attributeId);
        this.currentBook = currentBook;
        AttributeId = attributeId;
        LevelId = levelId;
    }

    /// <summary>The attribute this map mode shows.</summary>
    public string AttributeId { get; }

    /// <summary>For a group family: the level shown; otherwise null.</summary>
    public string? LevelId { get; }

    /// <inheritdoc/>
    public string ModeKey
    {
        get { return MapLook.ModeKey(AttributeId, LevelId); }
    }

    /// <inheritdoc/>
    public object? ValuesVersion
    {
        get { return currentBook(); }
    }

    /// <inheritdoc/>
    public string? RegionKeyOf(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        AttributeBook book = currentBook();
        AttributeDefinition? attribute = book.Find(AttributeId);
        AttributeValue? value = book.ValueOf(AttributeId, provinceId);
        if (attribute == null || value == null || !value.Fits(attribute))
        {
            return null;
        }

        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                return "c:" + value.ChoiceId;
            case AttributeKind.Groups:
                ProvinceGroup? group = LevelId == null ? attribute.FindGroup(value.ChoiceId!) : attribute.GroupAtLevel(value.ChoiceId!, LevelId);
                return group == null ? null : "g:" + group.Id;
            case AttributeKind.States:
                PoliticalState? state = AttributeColours.StateShown(attribute, value, LevelId);
                return state == null ? null : "s:" + state.Id;
            case AttributeKind.YesNo:
                return value.Yes ? "y:" : "n:";
            case AttributeKind.Number:
                return "#:" + AttributeColours.FormatNumber(value.Number);
            case AttributeKind.Text:
                return value.Text!.Length > 0 ? "t:" + value.Text : null;
            default:
                return null;
        }
    }

    /// <inheritdoc/>
    public bool IsItalicRegion(string key)
    {
        AttributeDefinition? attribute = currentBook().Find(AttributeId);
        string? stateId = StateIdOfRegion(key);
        PoliticalState? state = attribute == null || stateId == null ? null : attribute.FindState(stateId);
        return state != null && StateColours.IsNamedWithUpper(attribute!, state);
    }

    /// <inheritdoc/>
    public string? StateIdOfRegion(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.StartsWith("s:", StringComparison.Ordinal) ? key.Substring(2) : null;  // "s:" + state ID, see RegionKeyOf
    }

    /// <inheritdoc/>
    public int LargerGroupsApart(string firstProvinceId, string secondProvinceId)
    {
        AttributeBook book = currentBook();
        AttributeDefinition? family = book.Find(AttributeId);
        if (family != null && family.Kind == AttributeKind.States)
        {
            return LargerStatesApart(book, family, firstProvinceId, secondProvinceId);
        }

        if (family == null || family.Kind != AttributeKind.Groups || LevelId == null)
        {
            return 0;
        }

        int shown = family.LevelIndex(LevelId);
        AttributeValue? first = book.ValueOf(AttributeId, firstProvinceId);
        AttributeValue? second = book.ValueOf(AttributeId, secondProvinceId);
        string? firstGroup = first != null && first.Fits(family) ? first.ChoiceId : null;
        string? secondGroup = second != null && second.Fits(family) ? second.ChoiceId : null;

        // From the largest level down: the first level where the two
        // provinces' groups differ tells how far apart they are.
        for (int level = family.Levels.Count - 1; level > shown && shown >= 0; level--)
        {
            string levelId = family.Levels[level].Id;
            ProvinceGroup? a = firstGroup == null ? null : family.GroupAtLevel(firstGroup, levelId);
            ProvinceGroup? b = secondGroup == null ? null : family.GroupAtLevel(secondGroup, levelId);
            if (a?.Id != b?.Id)
            {
                return level - shown;
            }
        }

        return 0;
    }

    // The same for states (format 1.12): on the map mode of level n, how
    // many levels above n the two provinces' states first differ, counting
    // from the top states down. Example: two duchies of two different
    // kingdoms, on the duchies' level (1), are 1 level apart.
    private int LargerStatesApart(AttributeBook book, AttributeDefinition states, string firstProvinceId, string secondProvinceId)
    {
        AttributeValue? first = book.ValueOf(AttributeId, firstProvinceId);
        AttributeValue? second = book.ValueOf(AttributeId, secondProvinceId);
        if (!StateLevels.TryReadLevel(LevelId, out int shown) || first?.ChoiceId == null || second?.ChoiceId == null
            || !first.Fits(states) || !second.Fits(states))
        {
            return 0;
        }

        for (int level = 0; level < shown; level++)
        {
            if (states.StateOnLevel(first.ChoiceId, level)?.Id != states.StateOnLevel(second.ChoiceId, level)?.Id)
            {
                return shown - level;
            }
        }

        return 0;
    }

    /// <inheritdoc/>
    public string NameOfRegion(string key, ProvinceMap map, StateNameStyle stateNames)
    {
        ArgumentNullException.ThrowIfNull(key);
        AttributeDefinition? attribute = currentBook().Find(AttributeId);
        if (attribute == null || key.Length < 2)
        {
            return "";
        }

        string id = key.Substring(2);
        if (key.StartsWith("c:", StringComparison.Ordinal))
        {
            return attribute.FindChoice(id)?.Name ?? "";
        }

        if (key.StartsWith("g:", StringComparison.Ordinal))
        {
            return attribute.FindGroup(id)?.Name ?? "";
        }

        if (key.StartsWith("s:", StringComparison.Ordinal))
        {
            PoliticalState? state = attribute.FindState(id);
            return state == null ? "" : StateColours.MapNameOf(attribute, state, stateNames);
        }

        return "";
    }

    /// <inheritdoc/>
    public Color ColourOf(Province province)
    {
        return ValueColourOf(province) ?? NoValueColour;
    }

    /// <inheritdoc/>
    public Color? ValueColourOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        return ColourOfValue(province.Id);
    }

    /// <inheritdoc/>
    public IReadOnlyList<Color>? StripesOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        AttributeBook book = currentBook();
        AttributeDefinition? attribute = book.Find(AttributeId);
        List<MapColour>? colours = attribute == null ? null : AttributeColours.StripesOf(attribute, book.ValueOf(AttributeId, province.Id), LevelId);
        if (colours == null)
        {
            return null;
        }

        List<Color> stripes = new List<Color>();
        foreach (MapColour colour in colours)
        {
            stripes.Add(Color.FromRgb(colour.Red, colour.Green, colour.Blue));
        }

        return stripes;
    }

    /// <inheritdoc/>
    public Color? CityColourOf(string cityId)
    {
        ArgumentNullException.ThrowIfNull(cityId);
        return ColourOfValue(cityId);
    }

    // The colour of a province's or city's value, or null when it has none.
    private Color? ColourOfValue(string id)
    {
        AttributeBook book = currentBook();
        AttributeDefinition? attribute = book.Find(AttributeId);
        if (attribute == null)
        {
            return null;
        }

        MapColour? colour = AttributeColours.ColourOf(attribute, book.ValueOf(AttributeId, id), LevelId);
        if (colour == null)
        {
            return null;
        }

        return Color.FromRgb(colour.Value.Red, colour.Value.Green, colour.Value.Blue);
    }
}
