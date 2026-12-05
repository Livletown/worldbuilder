// CopiedProvince.cs
//
// WHAT: one province as it was when the user copied it (Ctrl+C or Ctrl+X,
// step 10c): its ID (to copy its values from), its name and its outline.
//
// WHY A SNAPSHOT OF THE OUTLINE: after copying, the user may change or
// delete the province (that is what "cut" does) before pasting; the paste
// must still give the shape that was copied. The values are copied from
// the ID at paste time: the editor keeps the values of deleted provinces
// (for undo), so they are still there.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A copied province (see the file header).</summary>
public sealed class CopiedProvince
{
    /// <summary>Takes a copy of a province of a map.</summary>
    /// <param name="map">The map.</param>
    /// <param name="provinceId">An existing province.</param>
    /// <returns>The copy, or null when the province has a hole (not supported yet) or does not exist.</returns>
    public static CopiedProvince? From(ProvinceMap map, string provinceId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!map.HasProvince(provinceId))
        {
            return null;
        }

        List<Position>? outline = map.TransformedOutline(provinceId, p => p, null);
        if (outline == null)
        {
            return null;
        }

        Province province = map.GetProvince(provinceId);
        return new CopiedProvince(provinceId, province.Name, outline, province.Extras);
    }

    private CopiedProvince(string sourceId, string name, List<Position> outline, ExtraFields extras)
    {
        SourceId = sourceId;
        Name = name;
        Outline = outline;
        Extras = extras;
    }

    /// <summary>The ID of the province copied (its values are copied from it).</summary>
    public string SourceId { get; }

    /// <summary>Its name when copied.</summary>
    public string Name { get; }

    /// <summary>Its outer outline when copied, each junction once.</summary>
    public IReadOnlyList<Position> Outline { get; }

    /// <summary>Its extra fields (from newer app versions) when copied.</summary>
    public ExtraFields Extras { get; }
}
