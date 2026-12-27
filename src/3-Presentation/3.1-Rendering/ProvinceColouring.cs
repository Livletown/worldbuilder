// ProvinceColouring.cs
//
// WHAT: the colouring module: decides the fill colour of each province.
// DistinctColouring (below) gives each province its own colour. Since step 7,
// each user-created attribute is a map mode too (AttributeColouring.cs).
// Step 8 measured switching on 10,000 provinces: the colours cost almost
// nothing next to drawing the picture, so no colour cache is needed.
//
// WHY: design document, decision 6: "picking and map-mode colouring live
// behind one separate module". The painter asks only
// IProvinceColouring.ColourOf, so adding a map mode never touches drawing.
//
// Since 0.19.0 a colouring also names regions (IRegionNaming,
// RegionNaming.cs); here every province is its own region, named by its
// own name.
//
// The colour comes from the province's ID, not from a random draw, so a
// province keeps its colour every time the map is opened, on every computer.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Decides the fill colour of each province (one implementation per map mode).</summary>
public interface IProvinceColouring
{
    /// <summary>The fill colour of a province.</summary>
    /// <param name="province">The province.</param>
    /// <returns>Its colour.</returns>
    Color ColourOf(Province province);

    /// <summary>
    /// The colour of the province's value in this map mode, or null when it
    /// has none: the screen then shows the "no value" colour of the theme.
    /// </summary>
    /// <param name="province">The province.</param>
    /// <returns>The colour, or null.</returns>
    Color? ValueColourOf(Province province);
}

/// <summary>
/// An extra promise a colouring can make (format 1.11, overlapping groups):
/// some provinces are drawn with diagonal stripes of several colours.
/// MapPainter asks it after the plain fill.
/// </summary>
public interface IStripedColouring
{
    /// <summary>The stripes' colours of a province, the fill colour first; null for a plain fill.</summary>
    /// <param name="province">The province.</param>
    /// <returns>Two colours or more, or null.</returns>
    IReadOnlyList<Color>? StripesOf(Province province);
}

/// <summary>Gives each province its own soft colour, computed from its ID (see the file header).</summary>
public sealed class DistinctColouring : IProvinceColouring, IRegionNaming
{
    /// <inheritdoc/>
    public string ModeKey
    {
        get { return MapLook.ProvincesModeKey; }
    }

    /// <inheritdoc/>
    public object? ValuesVersion
    {
        get { return null; }
    }

    /// <summary>Each province is its own region: its key is its ID.</summary>
    /// <param name="provinceId">The province's ID.</param>
    /// <returns>The same ID.</returns>
    public string? RegionKeyOf(string provinceId)
    {
        return provinceId;
    }

    /// <inheritdoc/>
    public bool IsItalicRegion(string key)
    {
        return false;  // provinces are not states
    }

    /// <inheritdoc/>
    public string? StateIdOfRegion(string key)
    {
        return null;  // provinces are not states
    }

    /// <summary>Plain provinces have no larger groups: always 0.</summary>
    /// <param name="firstProvinceId">One province.</param>
    /// <param name="secondProvinceId">Another province.</param>
    /// <returns>0.</returns>
    public int LargerGroupsApart(string firstProvinceId, string secondProvinceId)
    {
        return 0;
    }

    /// <summary>The province's own name ("" when it has none or no longer exists).</summary>
    /// <param name="key">The province's ID.</param>
    /// <param name="map">The map.</param>
    /// <param name="stateNames">Not used: provinces have one name.</param>
    /// <returns>The name.</returns>
    public string NameOfRegion(string key, ProvinceMap map, StateNameStyle stateNames)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.HasProvince(key) ? map.GetProvince(key).Name : "";
    }

    /// <summary>A soft colour from the province's ID: same ID, same colour.</summary>
    /// <param name="province">The province.</param>
    /// <returns>A light, not too saturated colour, so borders and names stay readable.</returns>
    public Color ColourOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        uint hash = Fnv1a(province.Id);

        // Three independent slices of the hash: hue (0 to 359 degrees),
        // saturation (35 % to 59 %) and lightness (68 % to 81 %).
        double hue = hash % 360;
        double saturation = 0.35 + (((hash / 360) % 25) / 100.0);
        double lightness = 0.68 + (((hash / 9000) % 14) / 100.0);
        return new HslColor(1, hue, saturation, lightness).ToRgb();
    }

    /// <inheritdoc/>
    public Color? ValueColourOf(Province province)
    {
        return ColourOf(province);  // every province has a colour of its own
    }

    /// <summary>
    /// The FNV-1a hash of a text: a well-known, simple way to turn text into
    /// a number that changes completely when one letter changes
    /// (Fowler, Noll and Vo; http://www.isthe.com/chongo/tech/comp/fnv/).
    /// Written out here because .NET's own string hash differs on every run.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The 32-bit hash.</returns>
    internal static uint Fnv1a(string text)
    {
        uint hash = 2166136261;
        foreach (char c in text)
        {
            hash ^= c;
            unchecked
            {
                hash *= 16777619;
            }
        }

        return hash;
    }
}
