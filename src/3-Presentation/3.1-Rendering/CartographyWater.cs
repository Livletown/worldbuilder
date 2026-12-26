// CartographyWater.cs
//
// WHAT: finds which provinces are sea or lakes for the Cartography layer:
// those with the value the user chose ("Terrain" = "Sea", for example).
//
// WHY HERE: the screen (3.3) and the exported pictures (3.4) need the same
// answer, and both may use this subset.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Finds the provinces that are water (see the file header).</summary>
public static class CartographyWater
{
    /// <summary>The provinces that the look says are water.</summary>
    /// <param name="attributes">The values at the date shown.</param>
    /// <param name="look">The look of the layer.</param>
    /// <param name="map">The provinces.</param>
    /// <returns>Their IDs, or null when the look names no water.</returns>
    public static HashSet<string>? Of(AttributeBook attributes, CartographyLook look, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(map);
        if (look.WaterAttributeId == null || look.WaterValueId == null || attributes.Find(look.WaterAttributeId) == null)
        {
            return null;
        }

        HashSet<string> water = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, AttributeValue> value in attributes.ValuesOf(look.WaterAttributeId))
        {
            if (value.Value.ChoiceId == look.WaterValueId && map.HasProvince(value.Key))
            {
                water.Add(value.Key);
            }
        }

        return water;
    }
}
