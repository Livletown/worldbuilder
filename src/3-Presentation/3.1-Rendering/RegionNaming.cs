// RegionNaming.cs
//
// WHAT: what a map mode tells the painter about regions (0.19.0): which
// value each province has, as a short key that two provinces share exactly
// when they have the same value, and the name to write for a value.
// Example, in a religion map mode: key "c:ch-catholic", name "Catholic".
//
// WHY: two new ways of showing the map need it (the project owner's
// request, 6 December 2026): the names of regions written on the map
// (NameLabels.cs), and borders drawn only between different values
// (MapPainterBorders.cs). Colours cannot answer "same value?": two values
// may share a colour.
//
// Implemented by the two colourings (ProvinceColouring.cs and
// AttributeColouring.cs), so a map mode is still one object.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Values and names of a map mode's regions (see the file header).</summary>
public interface IRegionNaming
{
    /// <summary>
    /// The map mode's key in MapLook.HiddenModes (subset 1.8): "provinces",
    /// an attribute's ID, or "family ID/level ID".
    /// </summary>
    string ModeKey { get; }

    /// <summary>
    /// Changes whenever the values may have changed (for example the
    /// current attribute book, which is replaced at every change), so that
    /// names made from older values are made again. Compared by reference.
    /// </summary>
    object? ValuesVersion { get; }

    /// <summary>A province's value as a key, or null when it has none.</summary>
    /// <param name="provinceId">The province's ID.</param>
    /// <returns>The key, equal for two provinces exactly when their values are equal.</returns>
    string? RegionKeyOf(string provinceId);

    /// <summary>The name to write on the map for a key ("" when this kind of value has no name, such as a number).</summary>
    /// <param name="key">A key given by <see cref="RegionKeyOf"/>.</param>
    /// <param name="map">The map (the Provinces mode writes each province's own name).</param>
    /// <param name="stateNames">Whether states are written with their short or long names (MapLook.StateNames).</param>
    /// <returns>The name, or "".</returns>
    string NameOfRegion(string key, ProvinceMap map, StateNameStyle stateNames);

    /// <summary>
    /// True when the name of a region is written in italic whatever the look
    /// says: a vassal named with its overlord (format 1.33, LinkKind.cs).
    /// </summary>
    /// <param name="key">A key given by <see cref="RegionKeyOf"/>.</param>
    /// <returns>True for italic; false to follow the look.</returns>
    bool IsItalicRegion(string key);

    /// <summary>
    /// The state a region is, when the map mode shows states (format 1.20:
    /// its flag fills its provinces, MapPainterFlags.cs); null otherwise.
    /// </summary>
    /// <param name="key">A key given by <see cref="RegionKeyOf"/>.</param>
    /// <returns>The state's ID, or null.</returns>
    string? StateIdOfRegion(string key);

    /// <summary>
    /// For the map mode of a group level: how many levels above the shown
    /// one two provinces still belong to different groups (0: same group
    /// on the level just above, or not a group level). Example: with
    /// counties shown, two counties of different kingdoms give 2, of the
    /// same kingdom but different duchies 1. Used for MapLook.LargerGroupBorders.
    /// </summary>
    /// <param name="firstProvinceId">One province.</param>
    /// <param name="secondProvinceId">The province on the other side of a border.</param>
    /// <returns>0 or more.</returns>
    int LargerGroupsApart(string firstProvinceId, string secondProvinceId);
}
