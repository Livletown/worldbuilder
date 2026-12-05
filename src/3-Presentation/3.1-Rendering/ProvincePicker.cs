// ProvincePicker.cs
//
// WHAT: "picking": which province is under a position on screen (the cursor,
// a click).
//
// WHY: design document, decision 6: clicks are answered from the shapes
// themselves (the vectors) through a spatial index, and picking lives in
// ONE place, so that a faster "pixel copy" (an invisible image where each
// province has its own colour) could be added here later without touching
// anything else. Callers only ever ask this class.
//
// How: the spatial index (GridIndex) gives the few provinces whose box holds
// the position; the exact inside test (PolygonMath.Contains, subset 1.1)
// decides among them. Holes count: a position on an island inside a
// province belongs to the island, not to the province around it.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Finds the province under a position (see the file header).</summary>
public sealed class ProvincePicker
{
    private readonly ProvinceShapes shapes;

    /// <summary>Creates a picker reading the renderer's prepared provinces.</summary>
    /// <param name="shapes">The prepared provinces (kept up to date by their owner).</param>
    public ProvincePicker(ProvinceShapes shapes)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        this.shapes = shapes;
    }

    /// <summary>The province at a map position, or null outside every province.</summary>
    /// <param name="mapPosition">A position in map units (use Viewport.ToMap for a screen position).</param>
    /// <returns>The province ID, or null. If, by a rounding accident at a
    /// shared border, two provinces claim the position, the first by ID wins,
    /// so the answer never changes between runs.</returns>
    public string? FindAt(Position mapPosition)
    {
        List<string> candidates = shapes.Index.FindAt(mapPosition);
        foreach (string provinceId in candidates)
        {
            if (PolygonMath.Contains(shapes.OutlinesOf(provinceId), mapPosition))
            {
                return provinceId;
            }
        }

        return null;
    }

    /// <summary>The province at a screen position, or null.</summary>
    /// <param name="screenPosition">A position in pixels on the map view.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <returns>The province ID, or null.</returns>
    public string? FindAtScreen(Position screenPosition, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        return FindAt(viewport.ToMap(screenPosition));
    }
}
