// SetAttributeValueCommand.cs
//
// WHAT: the command "set value": gives one or several provinces the same
// value for one attribute (for example: these twelve provinces are Breton),
// or removes their value.
//
// WHY SEVERAL PROVINCES AT ONCE: the user selects provinces (Select tool,
// Shift-click for more) and picks a value once; one Undo must take the
// whole change back, so it is one command.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Sets (or removes) one attribute's value for some provinces.
/// Example: <c>new SetAttributeValueCommand(culture.Id, new[] { "pv-1", "pv-2" }, AttributeValue.FromChoice(breton.Id))</c>.
/// </summary>
public sealed class SetAttributeValueCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly List<string> provinceIds;
    private readonly AttributeValue? value;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <param name="value">The new value, or null to remove their value.</param>
    /// <exception cref="ArgumentException">When no province is given.</exception>
    public SetAttributeValueCommand(string attributeId, IEnumerable<string> provinceIds, AttributeValue? value)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        this.attributeId = attributeId;
        this.provinceIds = new List<string>(provinceIds);
        this.value = value;
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province.", nameof(provinceIds));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return value == null ? "Clear value" : "Set value"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(map);
        AttributeDefinition? attribute = book.Find(attributeId);
        if (attribute == null)
        {
            return AttributeEdit.Refused("This attribute no longer exists.");
        }

        if (attribute.Kind == AttributeKind.FromNewerApp)
        {
            return AttributeEdit.Refused("This attribute was made by a newer version of the app and cannot be changed here.");
        }

        if (value != null && !value.Fits(attribute))
        {
            return AttributeEdit.Refused("This value does not fit the attribute '" + attribute.Name + "'.");
        }

        AttributeBook result = book;
        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId))
            {
                return AttributeEdit.Refused("A selected province no longer exists.");
            }

            result = result.WithValue(attributeId, provinceId, value);
        }

        return AttributeEdit.Done(result);
    }
}
