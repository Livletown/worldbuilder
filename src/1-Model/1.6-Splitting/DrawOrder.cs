// DrawOrder.cs
//
// WHAT: puts the traced borders in the order they will be drawn on the
// map: first the borders whose both ends already touch something (the
// coast, or a border drawn before), then those with one end attached,
// then the rest (closed loops round a province inside another).
//
// WHY: a line drawn on the map from coast to coast splits the province at
// once, and each later line joins lines already there. Drawing a line
// whose ends touch nothing would leave a loose line inside a province for
// a while; it would be joined later, but every step in between would be an
// unusual map. Keeping each step a normal map is safer for the geometry
// (subset 1.1), whose rules were all tested with normal maps.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Splitting;

/// <summary>Orders the traced borders for drawing (see the file header).</summary>
public static class DrawOrder
{
    /// <summary>Orders the borders.</summary>
    /// <param name="borders">The traced borders.</param>
    /// <returns>A new list with the same borders, in drawing order.</returns>
    public static List<TracedBorder> Sort(List<TracedBorder> borders)
    {
        ArgumentNullException.ThrowIfNull(borders);
        List<TracedBorder> waiting = new List<TracedBorder>(borders);
        List<TracedBorder> result = new List<TracedBorder>();
        HashSet<int> drawnCorners = new HashSet<int>();
        while (waiting.Count > 0)
        {
            int pick = FindFirst(waiting, drawnCorners, 2);
            if (pick < 0)
            {
                pick = FindFirst(waiting, drawnCorners, 1);
            }

            if (pick < 0)
            {
                pick = 0;
            }

            TracedBorder border = waiting[pick];
            waiting.RemoveAt(pick);
            result.Add(border);
            drawnCorners.Add(border.Corners[0]);
            drawnCorners.Add(border.Corners[border.Corners.Count - 1]);
        }

        return result;
    }

    // The first border with at least this many attached ends, or -1.
    private static int FindFirst(List<TracedBorder> waiting, HashSet<int> drawnCorners, int attachedEnds)
    {
        for (int i = 0; i < waiting.Count; i++)
        {
            TracedBorder border = waiting[i];
            int attached = 0;
            if (border.StartsAtCoast || drawnCorners.Contains(border.Corners[0]))
            {
                attached++;
            }

            if (border.EndsAtCoast || drawnCorners.Contains(border.Corners[border.Corners.Count - 1]))
            {
                attached++;
            }

            if (attached >= attachedEnds)
            {
                return i;
            }
        }

        return -1;
    }
}
