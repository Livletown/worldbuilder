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
// WHY A FUNCTION FOR THE BOOK: the attribute book is replaced by a new one
// at every change (it is never changed in place). Asking "what is the book
// now?" each time means this colouring never shows old values.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Colours provinces by one attribute (see the file header).</summary>
public sealed class AttributeColouring : IProvinceColouring, ICityColouring, IStripedColouring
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
    public Color ColourOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        return ColourOfValue(province.Id) ?? NoValueColour;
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
