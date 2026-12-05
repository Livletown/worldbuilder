// AreaSelection.cs
//
// WHAT: which provinces lie inside a rectangle or a lasso dragged by the
// Select tool (step 10c). A province counts as inside when one position
// well inside it (PolygonMath.InnerPosition, the same position the map
// uses to label it) lies inside the area.
//
// WHY THAT RULE: "entirely inside" makes it hard to catch a big province
// with a quick drag; "touching" catches every neighbour the drag brushes.
// One inner position is what people expect from "the provinces I drew
// round", and it costs one test per province.
//
// Speed: the map's grid index (GridIndex, 1.1) first gives only the
// provinces whose box touches the area's box.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Finds the provinces inside a dragged area (see the file header).</summary>
public static class AreaSelection
{
    /// <summary>The provinces inside a closed area, sorted by ID.</summary>
    /// <param name="shapes">The provinces prepared for drawing (with their index).</param>
    /// <param name="area">The area's outline in map units (a rectangle's 4 corners, or a lasso), at least 3 positions.</param>
    /// <returns>A new list of province IDs (empty for an area with fewer than 3 positions).</returns>
    public static List<string> ProvincesInside(ProvinceShapes shapes, IReadOnlyList<Position> area)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(area);
        List<string> inside = new List<string>();
        if (area.Count < 3)
        {
            return inside;
        }

        IReadOnlyList<Position>[] areaOutlines = new[] { area };
        foreach (string provinceId in shapes.Index.FindTouching(BoundingBox.Around(area)))
        {
            if (!shapes.Has(provinceId))
            {
                continue;
            }

            Position? label = PolygonMath.InnerPosition(shapes.OutlinesOf(provinceId));
            if (label != null && PolygonMath.Contains(areaOutlines, label.Value))
            {
                inside.Add(provinceId);
            }
        }

        inside.Sort(string.CompareOrdinal);
        return inside;
    }

    /// <summary>The four corners of the rectangle between two opposite corners.</summary>
    /// <param name="a">One corner.</param>
    /// <param name="b">The opposite corner.</param>
    /// <returns>Four positions, going round.</returns>
    public static List<Position> Rectangle(Position a, Position b)
    {
        return new List<Position> { a, new Position(b.X, a.Y), b, new Position(a.X, b.Y) };
    }
}
