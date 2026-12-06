// FavouriteChoiceCommand.cs
//
// WHAT: the command "star this choice" (or take its star away) for a
// category attribute, for example the religion "Old Faith" (format 1.10).
//
// WHY: the project owner asked that, when a map mode has more than 10
// values, the Paint tool lists only the favourites (as for groups,
// FavouriteGroupCommand.cs). The star is saved in the map file, so it is
// a command, and Ctrl+Z takes it back (rule 6 of CLAUDE.md).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Stars a category choice, or takes its star away. Example: <c>new FavouriteChoiceCommand("at-religion", "ch-old-faith", true)</c>.</summary>
public sealed class FavouriteChoiceCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly string choiceId;
    private readonly bool favourite;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The category attribute's ID.</param>
    /// <param name="choiceId">The choice's ID.</param>
    /// <param name="favourite">True to star it, false to take the star away.</param>
    public FavouriteChoiceCommand(string attributeId, string choiceId, bool favourite)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(choiceId);
        this.attributeId = attributeId;
        this.choiceId = choiceId;
        this.favourite = favourite;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return favourite ? "Add to favourites" : "Remove from favourites"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? attribute = book.Find(attributeId);
        CategoryChoice? choice = attribute?.Kind == AttributeKind.Category ? attribute.FindChoice(choiceId) : null;
        if (attribute == null || choice == null)
        {
            return AttributeEdit.Refused("This value no longer exists.");
        }

        if (choice.Favourite == favourite)
        {
            return AttributeEdit.Refused(favourite ? "This value is already a favourite." : "This value is not a favourite.");
        }

        List<CategoryChoice> choices = new List<CategoryChoice>(attribute.Choices);
        choices[choices.IndexOf(choice)] = choice.WithFavourite(favourite);
        return AttributeEdit.Done(book.WithChangedAttribute(attribute.WithChoices(choices)));
    }
}
