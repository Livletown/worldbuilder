// ProvinceShapesGeometry.cs
//
// WHAT: another part of the ProvinceShapes class ("partial class"): turning
// provinces into Avalonia's drawable shapes: one province alone, or several
// joined into one shape (a state's territory, for its flag: StateAreas.cs).
//
// WHY: both are made of the same rings in the same way, so they always
// match on screen; kept apart so ProvinceShapes.cs stays short.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The drawable shapes of provinces (see the file header).</summary>
public sealed partial class ProvinceShapes
{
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

    private StreamGeometry BuildGeometry(Province province, int level)
    {
        StreamGeometry geometry = new StreamGeometry();
        using (StreamGeometryContext context = geometry.Open())
        {
            context.SetFillRule(FillRule.EvenOdd);
            AddRings(context, province, level);
        }

        return geometry;
    }

    // Adds every ring of a province to a shape being made.
    private void AddRings(StreamGeometryContext context, Province province, int level)
    {
        foreach (ProvinceRing ring in province.Rings)
        {
            List<Position> outline = BorderLines.RingOutline(ring, borderId => lines.LineAt(borderId, level));

            // Fewer than 3 positions encloses nothing. This happens when a
            // ring of two borders is simplified, far out, into the same
            // straight segment twice. Both neighbours then skip it alike.
            if (outline.Count < 3)
            {
                continue;
            }

            context.BeginFigure(new Point(outline[0].X, outline[0].Y), true);
            for (int i = 1; i < outline.Count; i++)
            {
                context.LineTo(new Point(outline[i].X, outline[i].Y));
            }

            context.EndFigure(true);
        }
    }
}
