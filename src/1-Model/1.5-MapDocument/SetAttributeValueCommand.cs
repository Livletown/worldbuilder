// SetAttributeValueCommand.cs
//
// WHAT: the command "set value": gives one or several provinces the same
// value for one attribute (for example: these twelve provinces are Breton),
// or removes their value.
//
// WHY SEVERAL PROVINCES AT ONCE: the user selects provinces (Select tool,
// Shift-click for more) and picks a value once; one Undo must take the
// whole change back, so it is one command.
//
// CITIES (step 10c): the project owner asked for cities to behave like
// provinces, so a city can hold a value of any attribute too. Its values
// sit in the same book, under the city's ID (IDs are unique in the whole
// map), so dates, undo and saving work exactly as for provinces. The
// command then needs the map's cities (an attribute command only sees the
// book and the shapes, IAttributeCommand.cs), handed over by the caller.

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
    private readonly MapFeatures? features;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceIds">The provinces (and, when <paramref name="features"/> is given, cities), at least one.</param>
    /// <param name="value">The new value, or null to remove their value.</param>
    /// <param name="features">The map's rivers and cities as they are now, so city IDs are accepted; null: provinces only.</param>
    /// <exception cref="ArgumentException">When no province is given.</exception>
    public SetAttributeValueCommand(string attributeId, IEnumerable<string> provinceIds, AttributeValue? value, MapFeatures? features = null)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        this.attributeId = attributeId;
        this.provinceIds = new List<string>(provinceIds);
        this.value = value;
        this.features = features;
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province or city.", nameof(provinceIds));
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
            if (!map.HasProvince(provinceId) && features?.FindCity(provinceId) == null)
            {
                return AttributeEdit.Refused("A selected province or city no longer exists.");
            }

            result = result.WithValue(attributeId, provinceId, value);
        }

        return AttributeEdit.Done(result);
    }
}
