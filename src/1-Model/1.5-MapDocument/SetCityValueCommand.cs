// SetCityValueCommand.cs
//
// WHAT: the command "set a city's value" (step 10c): gives one or several
// cities the same value for one attribute (for example: this city's
// culture is Breton), or removes their value.
//
// WHY CITIES SHARE THE PROVINCES' ATTRIBUTES: the project owner asked for
// "attributes on cities". The simplest reading that needs no second set of
// attributes is that a city can hold a value for any attribute the user
// created. The values sit in the same book as the provinces' values, under
// the city's ID (IDs are unique in the whole map), so dates, undo and
// saving work exactly as for provinces.
//
// WHY NOT GROUP FAMILIES: a group family (empire > kingdom > duchy) places
// PROVINCES in groups; its rules (PlaceInGroupRules.cs) talk about
// provinces only. A city in a group is left for later.
//
// WHY A SNAPSHOT OF THE CITIES: an attribute command only sees the
// attribute book and the shapes (IAttributeCommand.cs); cities are in the
// map's features. The caller hands over the features as they are now, so
// the command can refuse a city that does not exist.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Sets (or removes) one attribute's value for some cities.
/// Example: <c>new SetCityValueCommand(culture.Id, new[] { city.Id }, AttributeValue.FromChoice(breton.Id), editor.Features)</c>.
/// </summary>
public sealed class SetCityValueCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly List<string> cityIds;
    private readonly AttributeValue? value;
    private readonly MapFeatures features;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="cityIds">The cities, at least one.</param>
    /// <param name="value">The new value, or null to remove their value.</param>
    /// <param name="features">The map's rivers and cities as they are now (to check that the cities exist).</param>
    /// <exception cref="ArgumentException">When no city is given.</exception>
    public SetCityValueCommand(string attributeId, IEnumerable<string> cityIds, AttributeValue? value, MapFeatures features)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(cityIds);
        ArgumentNullException.ThrowIfNull(features);
        this.attributeId = attributeId;
        this.cityIds = new List<string>(cityIds);
        this.value = value;
        this.features = features;
        if (this.cityIds.Count == 0)
        {
            throw new ArgumentException("Give at least one city.", nameof(cityIds));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return value == null ? "Clear city value" : "Set city value"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? attribute = book.Find(attributeId);
        if (attribute == null)
        {
            return AttributeEdit.Refused("This attribute no longer exists.");
        }

        if (attribute.Kind == AttributeKind.FromNewerApp)
        {
            return AttributeEdit.Refused("This attribute was made by a newer version of the app and cannot be changed here.");
        }

        if (attribute.Kind == AttributeKind.Groups)
        {
            return AttributeEdit.Refused("Only provinces can be placed in groups.");
        }

        if (value != null && !value.Fits(attribute))
        {
            return AttributeEdit.Refused("This value does not fit the attribute '" + attribute.Name + "'.");
        }

        AttributeBook result = book;
        foreach (string cityId in cityIds)
        {
            if (features.FindCity(cityId) == null)
            {
                return AttributeEdit.Refused("This city no longer exists.");
            }

            result = result.WithValue(attributeId, cityId, value);
        }

        return AttributeEdit.Done(result);
    }
}
