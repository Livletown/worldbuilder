// SubstateNaming.cs
//
// WHAT: tells the painter which SUBSTATE each province shows and what to
// write for it (0.50.0): one region per touching area of the same vassal or
// lower state, named after it, with the attributes chosen under its name
// ("Burgundy", then "Monarchy"). The rules are in the model (subset 1.9,
// SubstateNames.cs).
//
// WHY A NAMING AND NOT A COLOURING: the provinces keep the colours of the
// map mode shown; only the names come from here. MapPainterSubstates.cs
// draws them over that map mode.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Names the substates of a States map mode (see the file header).</summary>
public sealed class SubstateNaming : IRegionNaming
{
    private readonly Func<AttributeBook> currentBook;
    private readonly Func<CharacterBook> currentCharacters;
    private readonly Func<double?> shownNumber;

    // What ValuesVersion was made from (as in FunctionColouring).
    private object? versionBook;
    private object? versionCharacters;
    private double versionNumber = double.NaN;
    private object version = new object();

    /// <summary>Creates the naming for one States map mode.</summary>
    /// <param name="currentBook">Gives the attribute book at the date shown.</param>
    /// <param name="currentCharacters">Gives the book of characters (state values and rulers).</param>
    /// <param name="shownNumber">Gives the date shown's order number, or null for the starting values.</param>
    /// <param name="attributeId">The States attribute's ID.</param>
    /// <param name="modeKey">The level key of the map mode shown ("depth-0", "state-value:at-1", ...).</param>
    /// <param name="choices">Which substates, and which attributes under their names.</param>
    public SubstateNaming(Func<AttributeBook> currentBook, Func<CharacterBook> currentCharacters, Func<double?> shownNumber,
        string attributeId, string modeKey, SubstateLook choices)
    {
        ArgumentNullException.ThrowIfNull(currentBook);
        ArgumentNullException.ThrowIfNull(currentCharacters);
        ArgumentNullException.ThrowIfNull(shownNumber);
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(modeKey);
        ArgumentNullException.ThrowIfNull(choices);
        this.currentBook = currentBook;
        this.currentCharacters = currentCharacters;
        this.shownNumber = shownNumber;
        AttributeId = attributeId;
        Key = modeKey;
        Choices = choices;
    }

    /// <summary>The States attribute's ID.</summary>
    public string AttributeId { get; }

    /// <summary>The level key of the map mode shown.</summary>
    public string Key { get; }

    /// <summary>Which substates, and which attributes under their names.</summary>
    public SubstateLook Choices { get; }

    /// <inheritdoc/>
    public string ModeKey
    {
        get { return MapLook.ModeKey(AttributeId, Key); }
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
    public string? RegionKeyOf(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        AttributeBook book = currentBook();
        AttributeDefinition? states = book.Find(AttributeId);
        AttributeValue? value = book.ValueOf(AttributeId, provinceId);
        if (states == null || states.Kind != AttributeKind.States || value == null || !value.Fits(states))
        {
            return null;
        }

        return SubstateNames.SubstateOf(states, value.ChoiceId, currentCharacters(), Key, Choices.Depth == SubstateDepth.Lowest,
            FunctionMapModes.NumberLookedAt(shownNumber()))?.Id;
    }

    /// <inheritdoc/>
    public string NameOfRegion(string key, ProvinceMap map, StateNameStyle stateNames)
    {
        ArgumentNullException.ThrowIfNull(key);
        AttributeDefinition? states = currentBook().Find(AttributeId);
        PoliticalState? state = states?.FindState(key);
        return state == null
            ? ""
            : SubstateNames.TextOf(states!, state, currentCharacters(), Key, Choices.Attributes, FunctionMapModes.NumberLookedAt(shownNumber()), stateNames);
    }

    /// <inheritdoc/>
    public bool IsItalicRegion(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        AttributeDefinition? states = currentBook().Find(AttributeId);
        PoliticalState? state = states?.FindState(key);
        return state != null && StateColours.IsNamedWithUpper(states!, state);
    }

    /// <summary>Always null: these names never carry a flag, and the state whose colour is shown is another one.</summary>
    /// <param name="key">A region's key.</param>
    /// <returns>null.</returns>
    public string? StateIdOfRegion(string key)
    {
        return null;
    }

    /// <summary>Always 0: only names are drawn from this object, no borders.</summary>
    /// <param name="firstProvinceId">One province.</param>
    /// <param name="secondProvinceId">Another province.</param>
    /// <returns>0.</returns>
    public int LargerGroupsApart(string firstProvinceId, string secondProvinceId)
    {
        return 0;
    }
}
