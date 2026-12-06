// FavouriteGroupCommand.cs
//
// WHAT: the command "star this group" (or take its star away), 0.18.0.
// A starred group (a favourite) is shown first in every list of groups:
// the side panel, the Paint row and the group windows. Example: the
// project owner paints three counties for now; he stars them and finds
// them at the top among thousands.
//
// WHY A COMMAND: the star is saved in the map file (format 1.9, the
// project owner's choice), and the map changes only through commands
// (rule 6 of CLAUDE.md). So Ctrl+Z takes a star back like any other change.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Stars a group, or takes its star away. Example: <c>new FavouriteGroupCommand(family.Id, "gr-leon", true)</c>.</summary>
public sealed class FavouriteGroupCommand : IAttributeCommand
{
    private readonly string familyId;
    private readonly string groupId;
    private readonly bool favourite;

    /// <summary>Prepares the command.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group's ID.</param>
    /// <param name="favourite">True to star it, false to take the star away.</param>
    public FavouriteGroupCommand(string familyId, string groupId, bool favourite)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        ArgumentNullException.ThrowIfNull(groupId);
        this.familyId = familyId;
        this.groupId = groupId;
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
        AttributeDefinition? family = book.Find(familyId);
        ProvinceGroup? group = family?.FindGroup(groupId);
        if (family == null || family.Kind != AttributeKind.Groups || group == null)
        {
            return AttributeEdit.Refused("This group no longer exists.");
        }

        if (group.Favourite == favourite)
        {
            return AttributeEdit.Refused(favourite ? "This group is already a favourite." : "This group is not a favourite.");
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>(family.Groups);
        groups[groups.IndexOf(group)] = group.WithFavourite(favourite);
        return AttributeEdit.Done(book.WithChangedAttribute(family.WithFamily(family.Levels, groups)));
    }
}
