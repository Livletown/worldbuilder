// AttributeCommands.cs
//
// WHAT: the three commands that change the LIST of attributes (step 7):
//   - CreateAttributeCommand: adds a new attribute (for example "Culture");
//   - ChangeAttributeCommand: renames it, or changes its choices, colour
//     scale or colours (values whose choice was removed lose their value);
//   - DeleteAttributeCommand: removes it with all its values.
// Setting a province's value is in SetAttributeValueCommand.cs.
//
// WHY THREE SMALL CLASSES IN ONE FILE: each is a few lines that hand the
// work to AttributeBook; one file keeps them side by side.
// Each is one undo step (MapEditor.Execute).

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds a new attribute at the end of the list. Example: <c>new CreateAttributeCommand(culture)</c>.</summary>
public sealed class CreateAttributeCommand : IAttributeCommand
{
    private readonly AttributeDefinition attribute;

    /// <summary>Prepares the command.</summary>
    /// <param name="attribute">The new attribute (with a new ID, from StableIds.NewAttributeId).</param>
    public CreateAttributeCommand(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        this.attribute = attribute;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Create attribute"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (attribute.Kind == AttributeKind.FromNewerApp)
        {
            return AttributeEdit.Refused("This kind of attribute cannot be created by this version of the app.");
        }

        if (book.Find(attribute.Id) != null)
        {
            return AttributeEdit.Refused("An attribute with this ID already exists.");
        }

        return AttributeEdit.Done(book.WithNewAttribute(attribute));
    }
}

/// <summary>
/// Replaces an attribute by a changed version with the same ID and kind.
/// Example: <c>new ChangeAttributeCommand(culture.WithName("Language"))</c>.
/// </summary>
public sealed class ChangeAttributeCommand : IAttributeCommand
{
    private readonly AttributeDefinition attribute;

    /// <summary>Prepares the command.</summary>
    /// <param name="attribute">The changed attribute (same ID and kind as the one it replaces).</param>
    public ChangeAttributeCommand(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        this.attribute = attribute;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Change attribute"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? old = book.Find(attribute.Id);
        if (old == null)
        {
            return AttributeEdit.Refused("This attribute no longer exists.");
        }

        if (old.Kind != attribute.Kind || old.Kind == AttributeKind.FromNewerApp)
        {
            return AttributeEdit.Refused("An attribute cannot change its kind; create a new attribute instead.");
        }

        return AttributeEdit.Done(book.WithChangedAttribute(attribute));
    }
}

/// <summary>Removes an attribute and all its values. Example: <c>new DeleteAttributeCommand("at-...")</c>.</summary>
public sealed class DeleteAttributeCommand : IAttributeCommand
{
    private readonly string attributeId;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    public DeleteAttributeCommand(string attributeId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        this.attributeId = attributeId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Delete attribute"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.Find(attributeId) == null)
        {
            return AttributeEdit.Refused("This attribute no longer exists.");
        }

        return AttributeEdit.Done(book.WithoutAttribute(attributeId));
    }
}
