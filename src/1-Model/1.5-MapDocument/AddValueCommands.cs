// AddValueCommands.cs
//
// WHAT: two small commands that add ONE value to an attribute, without
// touching any province:
//   - AddChoiceCommand: a new choice of a category attribute, for example
//     the culture "Breton" (blue);
//   - AddGroupCommand: a new group on one level of a group family, perhaps
//     inside a group of the level just above, for example the area "Léon"
//     inside the region "Brittany".
// (A new state is added by AddStateCommand, StateCommands.cs.)
//
// WHY: the project owner asked to create values right from the Paint row,
// without going through the attribute window (after 0.23.0). Before, a new
// choice or group meant rebuilding the whole attribute
// (ChangeAttributeCommand); these commands only add, so they can never
// remove a value by mistake, and their checks are simple to read.
// Each is one undo step (rule 6 of CLAUDE.md).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds a choice at the end of a category attribute's choices.
/// Example: <c>new AddChoiceCommand("at-culture", new CategoryChoice(StableIds.NewChoiceId(), "Breton", blue))</c>.
/// </summary>
public sealed class AddChoiceCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly CategoryChoice choice;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The category attribute's ID.</param>
    /// <param name="choice">The new choice (with a new ID, from StableIds.NewChoiceId).</param>
    public AddChoiceCommand(string attributeId, CategoryChoice choice)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(choice);
        this.attributeId = attributeId;
        this.choice = choice;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "New value"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? attribute = book.Find(attributeId);
        if (attribute == null || attribute.Kind != AttributeKind.Category)
        {
            return AttributeEdit.Refused("This category attribute no longer exists.");
        }

        if (attribute.FindChoice(choice.Id) != null)
        {
            return AttributeEdit.Refused("A value with this ID already exists.");
        }

        List<CategoryChoice> choices = new List<CategoryChoice>(attribute.Choices);
        choices.Add(choice);
        return AttributeEdit.Done(book.WithChangedAttribute(attribute.WithChoices(choices)));
    }
}

/// <summary>
/// Adds a group to a group family, on one level, perhaps inside a group of
/// the level just above. Example:
/// <c>new AddGroupCommand("at-geo", new ProvinceGroup(StableIds.NewGroupId(), "Léon", colour, "lv-area", "gr-brittany"))</c>.
/// </summary>
public sealed class AddGroupCommand : IAttributeCommand
{
    private readonly string familyId;
    private readonly ProvinceGroup group;

    /// <summary>Prepares the command.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="group">The new group (with a new ID, from StableIds.NewGroupId). It may have one parent, no other parents and no dated moves.</param>
    public AddGroupCommand(string familyId, ProvinceGroup group)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        ArgumentNullException.ThrowIfNull(group);
        if (group.OtherParentIds.Count > 0 || group.ParentChanges.Count > 0)
        {
            throw new ArgumentException("A new group starts with at most one larger group and no dated moves.", nameof(group));
        }

        this.familyId = familyId;
        this.group = group;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "New group"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? family = book.Find(familyId);
        if (family == null || family.Kind != AttributeKind.Groups)
        {
            return AttributeEdit.Refused("These nested groups no longer exist.");
        }

        int level = family.LevelIndex(group.LevelId);
        if (level < 0)
        {
            return AttributeEdit.Refused("This level no longer exists.");
        }

        if (family.FindGroup(group.Id) != null)
        {
            return AttributeEdit.Refused("A group with this ID already exists.");
        }

        // The family's rule (AttributeDefinitionGroups.cs): a larger group
        // is on the level just above. Checked here so the user reads why,
        // instead of the family refusing to be built.
        if (group.ParentId != null)
        {
            ProvinceGroup? parent = family.FindGroup(group.ParentId);
            if (parent == null)
            {
                return AttributeEdit.Refused("The larger group no longer exists.");
            }

            if (level + 1 >= family.Levels.Count || parent.LevelId != family.Levels[level + 1].Id)
            {
                return AttributeEdit.Refused("The larger group must be on the level just above.");
            }
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>(family.Groups);
        groups.Add(group);
        return AttributeEdit.Done(book.WithChangedAttribute(family.WithFamily(family.Levels, groups)));
    }
}
