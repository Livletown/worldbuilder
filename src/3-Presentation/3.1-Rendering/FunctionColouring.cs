// FunctionColouring.cs
//
// WHAT: the map modes that come from functions of states (format 1.15):
// "Rulers", "Rulers' lineages" and "Holders of <name>". Which holders a
// province shows, and in which colours, is decided in the model
// (FunctionMapModes.cs, subset 1.9); this class only turns that into
// screen colours. Several holders at once (co-rulers) give stripes
// (IStripedColouring), like overlapping groups.
//
// It also names regions (IRegionNaming, the names written on the map):
// provinces showing the same holders form one region, named after them
// ("Robert", "Robert and Hugh", "House Capet", "Catholic" on a rulers'
// attribute mode, format 1.16, "Republic" on a state attribute's mode,
// format 1.18; the partner's name on the relations mode, format 1.19).
//
// WHY FUNCTIONS FOR THE BOOKS AND THE NUMBER: the attribute book, the
// book of characters and the date shown are replaced at every change.
// Asking for the current ones each time means this colouring never shows
// old rulers. ValuesVersion (for the names on the map) is a new object
// whenever one of the three changed, so the names are made again then.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Colours provinces by the holders of a state's function (see the file header).</summary>
public sealed class FunctionColouring : IProvinceColouring, ICityColouring, IRegionNaming, IStripedColouring
{
    private readonly Func<AttributeBook> currentBook;
    private readonly Func<CharacterBook> currentCharacters;
    private readonly Func<double?> shownNumber;

    // What ValuesVersion was made from (see the file header).
    private object? versionBook;
    private object? versionCharacters;
    private double versionNumber = double.NaN;
    private object version = new object();

    /// <summary>Creates the map mode.</summary>
    /// <param name="currentBook">Gives the attribute book at the date shown, for example <c>() =&gt; editor.Attributes</c>.</param>
    /// <param name="currentCharacters">Gives the book of characters, for example <c>() =&gt; editor.Characters</c>.</param>
    /// <param name="shownNumber">Gives the date shown's order number, or null for the starting values.</param>
    /// <param name="attributeId">The States attribute's ID.</param>
    /// <param name="key">The mode's key (FunctionMapModes.RulersKey, ...).</param>
    public FunctionColouring(Func<AttributeBook> currentBook, Func<CharacterBook> currentCharacters, Func<double?> shownNumber,
        string attributeId, string key)
    {
        ArgumentNullException.ThrowIfNull(currentBook);
        ArgumentNullException.ThrowIfNull(currentCharacters);
        ArgumentNullException.ThrowIfNull(shownNumber);
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(key);
        this.currentBook = currentBook;
        this.currentCharacters = currentCharacters;
        this.shownNumber = shownNumber;
        AttributeId = attributeId;
        Key = key;
    }

    /// <summary>The States attribute shown.</summary>
    public string AttributeId { get; }

    /// <summary>The mode's key.</summary>
    public string Key { get; }

    /// <inheritdoc/>
    public string ModeKey
    {
        // The relations mode (format 1.19) counts as ONE mode whatever state
        // is chosen, so "names on the map" set for it stays set.
        get { return MapLook.ModeKey(AttributeId, FunctionMapModes.IsRelationsKey(Key) ? FunctionMapModes.RelationsKey : Key); }
    }

    /// <inheritdoc/>
    public object? ValuesVersion
    {
        get
        {
            AttributeBook book = currentBook();
            CharacterBook people = currentCharacters();
            double at = FunctionMapModes.NumberLookedAt(shownNumber());
            if (!ReferenceEquals(book, versionBook) || !ReferenceEquals(people, versionCharacters) || !at.Equals(versionNumber))
            {
                versionBook = book;
                versionCharacters = people;
                versionNumber = at;
                version = new object();
            }

            return version;
        }
    }

    /// <inheritdoc/>
    public Color ColourOf(Province province)
    {
        return ValueColourOf(province) ?? AttributeColouring.NoValueColour;
    }

    /// <inheritdoc/>
    public Color? ValueColourOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        List<(string Key, MapColour Colour, string Label)> meaning = MeaningOf(province.Id);
        return meaning.Count == 0 ? null : ScreenColour(meaning[0].Colour);
    }

    /// <inheritdoc/>
    public IReadOnlyList<Color>? StripesOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        List<(string Key, MapColour Colour, string Label)> meaning = MeaningOf(province.Id);
        if (meaning.Count < 2)
        {
            return null;
        }

        List<Color> stripes = new List<Color>();
        foreach ((string _, MapColour colour, string _) in meaning)
        {
            stripes.Add(ScreenColour(colour));
        }

        return stripes;
    }

    /// <inheritdoc/>
    public Color? CityColourOf(string cityId)
    {
        ArgumentNullException.ThrowIfNull(cityId);
        List<(string Key, MapColour Colour, string Label)> meaning = MeaningOf(cityId);
        return meaning.Count == 0 ? null : ScreenColour(meaning[0].Colour);
    }

    /// <inheritdoc/>
    public string? RegionKeyOf(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        List<(string Key, MapColour Colour, string Label)> meaning = MeaningOf(provinceId);
        if (meaning.Count == 0)
        {
            return null;
        }

        List<string> keys = new List<string>();
        foreach ((string key, MapColour _, string _) in meaning)
        {
            keys.Add(key);
        }

        return "r:" + string.Join("|", keys);
    }

    /// <inheritdoc/>
    public string NameOfRegion(string key, ProvinceMap map, StateNameStyle stateNames)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!key.StartsWith("r:", StringComparison.Ordinal))
        {
            return "";
        }

        CharacterBook people = currentCharacters();
        AttributeDefinition? states = currentBook().Find(AttributeId);
        List<string> names = new List<string>();
        foreach (string id in key.Substring(2).Split('|'))
        {
            // A value's item ("v:cf-sun", format 1.16) is named by the model;
            // on the relations mode (format 1.19), each region is named after
            // its state (a partner tied in two ways is named once).
            string? name;
            if (FunctionMapModes.IsRelationsKey(Key) && states != null)
            {
                name = FunctionMapModes.RelationItemStateName(id, states, stateNames.Own);
            }
            else if (id.StartsWith(FunctionMapModes.ValueItemPrefix, StringComparison.Ordinal))
            {
                name = FunctionMapModes.ItemLabel(id, Key, people);
            }
            else
            {
                Character? person = people.Find(id);
                name = person == null ? people.FindLineage(id)?.FullName : people.WholeNameOf(person);
            }

            if (name != null && !names.Contains(name))
            {
                names.Add(name);
            }
        }

        return names.Count <= 1 ? string.Join("", names) : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
    }

    /// <inheritdoc/>
    public bool IsItalicRegion(string key)
    {
        return false;  // these regions are not states with an overlord
    }

    /// <inheritdoc/>
    public string? StateIdOfRegion(string key)
    {
        return null;  // these regions are rulers, lineages, values or ties, not states: no flag
    }

    /// <summary>Holders have no larger groups: always 0 (no thicker borders).</summary>
    /// <param name="firstProvinceId">One province.</param>
    /// <param name="secondProvinceId">Another province.</param>
    /// <returns>0.</returns>
    public int LargerGroupsApart(string firstProvinceId, string secondProvinceId)
    {
        return 0;
    }

    // The colours shown for a province or city: one per holder (or lineage).
    private List<(string Key, MapColour Colour, string Label)> MeaningOf(string ownerId)
    {
        AttributeBook book = currentBook();
        AttributeDefinition? states = book.Find(AttributeId);
        if (states == null || states.Kind != AttributeKind.States)
        {
            return new List<(string, MapColour, string)>();
        }

        AttributeValue? value = book.ValueOf(AttributeId, ownerId);
        string? own = value == null || !value.Fits(states) ? null : value.ChoiceId;
        CharacterBook people = currentCharacters();
        double at = FunctionMapModes.NumberLookedAt(shownNumber());
        return FunctionMapModes.ItemsShown(states, own, people, Key, at);
    }

    private static Color ScreenColour(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }
}
