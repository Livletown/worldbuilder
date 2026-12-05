// AttributeColouring.cs
//
// WHAT: the map mode of one user-created attribute (step 7): each province
// gets the colour of its value (the rules are in the model, subset 1.3,
// AttributeColours.cs); a province without a value gets a neutral grey.
// For a group family (step 7 part B), one level is shown: each province
// gets the colour of its group on that level.
//
// WHY A FUNCTION FOR THE BOOK: the attribute book is replaced by a new one
// at every change (it is never changed in place). Asking "what is the book
// now?" each time means this colouring never shows old values.

using System;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Colours provinces by one attribute (see the file header).</summary>
public sealed class AttributeColouring : IProvinceColouring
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
        AttributeBook book = currentBook();
        AttributeDefinition? attribute = book.Find(AttributeId);
        if (attribute == null)
        {
            return NoValueColour;
        }

        MapColour? colour = AttributeColours.ColourOf(attribute, book.ValueOf(AttributeId, province.Id), LevelId);
        if (colour == null)
        {
            return NoValueColour;
        }

        return Color.FromRgb(colour.Value.Red, colour.Value.Green, colour.Value.Blue);
    }
}
