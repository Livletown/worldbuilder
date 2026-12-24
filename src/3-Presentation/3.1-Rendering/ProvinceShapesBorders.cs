// ProvinceShapesBorders.cs
//
// WHAT: another part of the ProvinceShapes class ("partial class"): access
// to single borders, for the drawing of borders between different values
// (MapPainterBorders.cs) and for the names on the map (NameLabels.cs);
// and several provinces joined in one shape, for flags (StateAreas.cs).
//
// WHY: both need a border's line and the provinces on its two sides. The
// shapes already keep both (BorderLines and the list of users of each
// border), so they are shared rather than computed a second time.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Single borders of the prepared provinces (see the file header).</summary>
public sealed partial class ProvinceShapes
{
    /// <summary>The map these shapes were prepared from (read only).</summary>
    public ProvinceMap Map
    {
        get { return map; }
    }

    /// <summary>The whole line of a border, junctions included (kept after the first call).</summary>
    /// <param name="borderId">An existing border's ID.</param>
    /// <returns>The positions; the caller must not change the list.</returns>
    public IReadOnlyList<Position> FullBorderLine(string borderId)
    {
        return lines.FullLine(borderId);
    }

    /// <summary>A border's line simplified for a level of detail (the same one the provinces use, so they match).</summary>
    /// <param name="borderId">An existing border's ID.</param>
    /// <param name="level">The level of detail (see <see cref="DetailLevels"/>).</param>
    /// <returns>The positions; the caller must not change the list.</returns>
    public IReadOnlyList<Position> BorderLineAt(string borderId, int level)
    {
        return lines.LineAt(borderId, level);
    }

    /// <summary>The box around one province, in map units.</summary>
    /// <param name="provinceId">A prepared province's ID.</param>
    /// <returns>The box.</returns>
    public BoundingBox BoxOf(string provinceId)
    {
        return entries[provinceId].Box;
    }

    /// <summary>
    /// Several provinces as one drawable shape (not kept here). The even-odd
    /// rule still gives the right area: a province lying in the hole of
    /// another one is inside three outlines, an odd number, so it is filled.
    /// </summary>
    /// <param name="provinceIds">Prepared provinces' IDs, each one once.</param>
    /// <param name="level">The level of detail (see <see cref="DetailLevels"/>).</param>
    /// <returns>The shape, in map units.</returns>
    public Geometry JoinedGeometry(IEnumerable<string> provinceIds, int level)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        StreamGeometry geometry = new StreamGeometry();
        using (StreamGeometryContext context = geometry.Open())
        {
            context.SetFillRule(FillRule.EvenOdd);
            foreach (string provinceId in provinceIds)
            {
                AddRings(context, entries[provinceId].Province, level);
            }
        }

        return geometry;
    }

    /// <summary>The prepared provinces that use a border: two for a border between provinces, one for a coast.</summary>
    /// <param name="borderId">The border's ID.</param>
    /// <returns>The provinces' IDs (empty for a border no province uses); the caller must not change it.</returns>
    public IReadOnlyCollection<string> ProvincesUsing(string borderId)
    {
        if (provincesOfBorder.TryGetValue(borderId, out HashSet<string>? users))
        {
            return users;
        }

        return Array.Empty<string>();
    }
}
