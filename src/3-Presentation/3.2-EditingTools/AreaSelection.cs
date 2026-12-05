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
//
// LINES (lone lines and rivers, added for "erase many at once"): a line
// counts as inside only when ALL its points are. Unlike a province, a line
// has no "middle" that people point at, and a line that merely crosses the
// area is usually one the user wants to keep (Inkscape's rubber band works
// the same way). A city counts when its position is inside.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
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

    /// <summary>The lone lines (borders with no province on either side) entirely inside a closed area, sorted by ID.</summary>
    /// <param name="map">The map.</param>
    /// <param name="area">The area's outline in map units, at least 3 positions.</param>
    /// <returns>A new list of border IDs (empty for an area with fewer than 3 positions).</returns>
    public static List<string> LoneLinesInside(ProvinceMap map, IReadOnlyList<Position> area)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(area);
        List<string> inside = new List<string>();
        if (area.Count < 3)
        {
            return inside;
        }

        // FindLoneBorderIds is already sorted by ID.
        foreach (string borderId in map.FindLoneBorderIds())
        {
            if (AllInside(map.FullLine(map.GetBorder(borderId)), area))
            {
                inside.Add(borderId);
            }
        }

        return inside;
    }

    /// <summary>The rivers entirely inside a closed area, in the map's order.</summary>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="area">The area's outline in map units, at least 3 positions.</param>
    /// <returns>A new list of river IDs.</returns>
    public static List<string> RiversInside(MapFeatures features, IReadOnlyList<Position> area)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(area);
        List<string> inside = new List<string>();
        if (area.Count < 3)
        {
            return inside;
        }

        foreach (River river in features.Rivers)
        {
            if (AllInside(river.Line, area))
            {
                inside.Add(river.Id);
            }
        }

        return inside;
    }

    /// <summary>The cities whose position lies inside a closed area, in the map's order.</summary>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="area">The area's outline in map units, at least 3 positions.</param>
    /// <returns>A new list of city IDs.</returns>
    public static List<string> CitiesInside(MapFeatures features, IReadOnlyList<Position> area)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(area);
        List<string> inside = new List<string>();
        if (area.Count < 3)
        {
            return inside;
        }

        IReadOnlyList<Position>[] areaOutlines = new[] { area };
        foreach (City city in features.Cities)
        {
            if (PolygonMath.Contains(areaOutlines, city.Position))
            {
                inside.Add(city.Id);
            }
        }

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

    // True when every point of the line lies inside the area.
    private static bool AllInside(IReadOnlyList<Position> line, IReadOnlyList<Position> area)
    {
        IReadOnlyList<Position>[] areaOutlines = new[] { area };
        foreach (Position point in line)
        {
            if (!PolygonMath.Contains(areaOutlines, point))
            {
                return false;
            }
        }

        return line.Count > 0;
    }
}
