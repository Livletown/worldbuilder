// ProvinceGroupMoverAreas.cs
//
// WHAT: the fourth part of ProvinceMover ("partial class"): step 5 of
// placing several outlines (ProvinceGroupMover.cs): which province of the
// group an empty area belongs to. Fix after 0.41.0: an outline may have
// holes (a lake, or the edge of an island inside it), and the "thin gap"
// rule only takes gaps that touch something outside the group.
//
// WHY A SEPARATE FILE: ProvinceGroupMover.cs stays under the 300-line
// limit, and reads as the six steps of a placing.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Step 5 helpers of ProvinceMover (see the file header).</summary>
internal static partial class ProvinceMover
{
    // The first ring (the outer outline) of each shape.
    private static List<List<Position>> OuterRings(List<List<List<Position>>> ringsOfShapes)
    {
        List<List<Position>> outers = new List<List<Position>>();
        foreach (List<List<Position>> rings in ringsOfShapes)
        {
            outers.Add(rings[0]);
        }

        return outers;
    }

    // Step 5: which province of the group an empty area belongs to: the one
    // whose drawn rings hold it (inside the outline, outside its holes:
    // PolygonMath.Contains counts ring crossings), else (with fitting) the
    // one it lies along as a thin gap, if gapAllowed says yes (asked only
    // then: it is slower); null for none. The group's order decides ties.
    // The boxes skip far outlines quickly.
    private static string? OutlineHolding(IReadOnlyList<ShapeToPlace> shapes, List<List<List<Position>>> drawnRings,
        List<BoundingBox> drawnBoxes, List<List<List<Position>>> planned, List<BoundingBox> plannedBoxes, double fitDistance,
        IReadOnlyList<IReadOnlyList<Position>> area, Position inside, Func<bool> gapAllowed)
    {
        for (int i = 0; i < shapes.Count; i++)
        {
            if (drawnBoxes[i].Contains(inside) && PolygonMath.Contains(drawnRings[i], inside))
            {
                return shapes[i].ProvinceId;
            }
        }

        if (fitDistance > 0)
        {
            for (int i = 0; i < shapes.Count; i++)
            {
                if (!plannedBoxes[i].Contains(inside))
                {
                    continue;
                }

                foreach (List<Position> ring in planned[i])
                {
                    if (OutlineFitter.LiesAlong(area, inside, ring, fitDistance))
                    {
                        return gapAllowed() ? shapes[i].ProvinceId : null;
                    }
                }
            }
        }

        return null;
    }

    // True when one of the borders around an empty area does NOT lie on a
    // drawn ring of the group: a neighbour's border, or a lone line. A gap
    // between the group and its neighbours is what fitting closes; a gap
    // whose every border is the group's own (a strait between two moved
    // islands) was already there before the move and must stay empty.
    private static bool TouchesOutside(BorderGraph graph, Face face, List<List<Position>> drawnRings,
        List<BoundingBox> ringBoxes, double tolerance)
    {
        foreach (FaceCycle cycle in face.AllCycles)
        {
            foreach (BorderStep step in cycle.Steps)
            {
                List<Position> line = graph.FullLine(graph.GetBorder(step.BorderId));
                if (!OnOneOutline(line, drawnRings, ringBoxes, tolerance))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
