// ProvinceGroupMoverFitting.cs
//
// WHAT: the fifth part of ProvinceMover ("partial class"): the helpers of
// step 3 of placing several outlines (ProvinceGroupMover.cs): fitting
// the outlines (with their holes) to the borders near them, and joining
// the reports of the drawings into one.
//
// WHY A SEPARATE FILE: ProvinceGroupMover.cs stays under the 300-line
// limit, and reads as the six steps of a placing.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Step 3 helpers of ProvinceMover (see the file header).</summary>
internal static partial class ProvinceMover
{
    // The first half of step 3: each shape's rings as planned, and fitted
    // (when asked) to the borders now in the graph. Returns true when at
    // least one position was pulled. "tooSmall" is set when fitting pulled
    // an outline onto almost nothing (refused); a hole that fitting closed
    // is simply left out.
    private static bool FitAll(BorderGraph graph, IReadOnlyList<ShapeToPlace> shapes, double fitDistance, double snapDistance,
        List<List<List<Position>>> planned, List<List<List<Position>>> fittedRings, out bool tooSmall)
    {
        bool pulledAny = false;
        tooSmall = false;
        // The limit uses the larger of the fit and snap distances: the
        // outlines are drawn with a very small (fine) snap distance, and
        // its square alone would only refuse an area of exactly zero.
        double sizeUnit = Math.Max(fitDistance, snapDistance);
        double tinyArea = sizeUnit * sizeUnit * 1e-6;
        // One Densify step for every ring, so a border shared by two
        // shapes is fitted the same way in both (OutlineFitter.cs).
        double step = fitDistance > 0 ? CommonDensifyStep(shapes, fitDistance) : 0;
        foreach (ShapeToPlace shape in shapes)
        {
            List<List<Position>> plannedRings = shape.ClosedRings();
            List<List<Position>> finalRings = new List<List<Position>>();
            planned.Add(plannedRings);
            fittedRings.Add(finalRings);
            for (int r = 0; r < plannedRings.Count; r++)
            {
                bool pulled = false;
                List<Position> final = fitDistance > 0
                    ? OutlineFitter.FitToBorders(graph, plannedRings[r], fitDistance, step, out pulled)
                    : plannedRings[r];
                pulledAny = pulledAny || pulled;
                if (Math.Abs(PolygonMath.TwiceSignedArea(final)) > tinyArea)
                {
                    finalRings.Add(final);
                }
                else if (r == 0)
                {
                    tooSmall = true;
                    return pulledAny;
                }
            }
        }

        return pulledAny;
    }

    // Half the fit distance, or more for a very long ring: the step that
    // Densify would choose for the longest ring of all the shapes.
    private static double CommonDensifyStep(IReadOnlyList<ShapeToPlace> shapes, double fitDistance)
    {
        double longest = 0;
        foreach (ShapeToPlace shape in shapes)
        {
            foreach (List<Position> ring in shape.ClosedRings())
            {
                double length = 0;
                for (int i = 1; i < ring.Count; i++)
                {
                    length += SegmentMath.Distance(ring[i - 1], ring[i]);
                }

                longest = Math.Max(longest, length);
            }
        }

        return Math.Max(fitDistance / 2, longest / OutlineFitter.MaxDensePositions);
    }

    // Joins the report of one drawing into the reports of the drawings
    // before it (see FitAndDrawAll).
    private static void JoinReports(AddLineResult result, HashSet<string> added, HashSet<string> changed, HashSet<string> removed)
    {
        foreach (string id in result.RemovedBorderIds)
        {
            if (!added.Remove(id))
            {
                changed.Remove(id);
                removed.Add(id);
            }
        }

        foreach (string id in result.ChangedBorderIds)
        {
            if (!added.Contains(id))
            {
                changed.Add(id);
            }
        }

        added.UnionWith(result.AddedBorderIds);
    }
}
