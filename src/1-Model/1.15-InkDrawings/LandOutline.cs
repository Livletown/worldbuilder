// LandOutline.cs
//
// WHAT: the coastlines of a map: closed lines round all the land, found from
// the provinces. A lake or a hole inside the land is a closed line too.
//
// HOW: a border with land on both sides is inside the land; a border used by
// exactly one land province is a piece of coast. The pieces are then joined
// end to end at their junction points. Filled with the "even-odd" rule, the
// lines give exactly the land.
//
// WHY FROM THE PROVINCES: the coast is never drawn twice. Changing a
// province on the ordinary map changes the coast of the Cartography layer.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Finds the coastlines (see the file header).</summary>
public static class LandOutline
{
    /// <summary>The closed coastlines of a map.</summary>
    /// <param name="map">The provinces. Only read.</param>
    /// <param name="isLand">Says whether a province (its ID) is land, or null when all are.</param>
    /// <returns>One list of points per closed line; the last point is not the first one again.</returns>
    public static List<List<Position>> Of(ProvinceMap map, Func<string, bool>? isLand = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        List<string> order = new List<string>();
        Dictionary<string, int> uses = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Province province in map.Provinces)
        {
            if (isLand != null && !isLand(province.Id))
            {
                continue;
            }

            foreach (ProvinceRing ring in province.Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    uses.TryGetValue(step.BorderId, out int count);
                    if (count == 0)
                    {
                        order.Add(step.BorderId);
                    }

                    uses[step.BorderId] = count + 1;
                }
            }
        }

        // Used an odd number of times: land on one side only.
        List<Border> coast = new List<Border>();
        foreach (string borderId in order)
        {
            if (uses[borderId] % 2 == 1)
            {
                coast.Add(map.GetBorder(borderId));
            }
        }

        return Join(map, coast);
    }

    // Joins pieces of coast end to end into closed lines.
    private static List<List<Position>> Join(ProvinceMap map, List<Border> coast)
    {
        Dictionary<string, List<Border>> piecesAt = new Dictionary<string, List<Border>>(StringComparer.Ordinal);
        foreach (Border border in coast)
        {
            AddAt(piecesAt, border.StartPointId, border);
            AddAt(piecesAt, border.EndPointId, border);
        }

        HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
        List<List<Position>> rings = new List<List<Position>>();
        foreach (Border first in coast)
        {
            if (!used.Add(first.Id))
            {
                continue;
            }

            List<Position> ring = map.FullLine(first);
            string start = first.StartPointId;
            string end = first.EndPointId;
            while (end != start)
            {
                Border? next = piecesAt[end].Find(piece => !used.Contains(piece.Id));
                if (next == null)
                {
                    break;  // cannot happen on a sound map; an open line is still drawn rather than lost
                }

                used.Add(next.Id);
                List<Position> line = map.FullLine(next);
                bool forward = next.StartPointId == end;
                if (!forward)
                {
                    line.Reverse();
                }

                // The first point is where the ring already is.
                line.RemoveAt(0);
                ring.AddRange(line);
                end = forward ? next.EndPointId : next.StartPointId;
            }

            ring.RemoveAt(ring.Count - 1);
            if (ring.Count >= 3)
            {
                rings.Add(ring);
            }
        }

        return rings;
    }

    private static void AddAt(Dictionary<string, List<Border>> piecesAt, string pointId, Border border)
    {
        if (!piecesAt.TryGetValue(pointId, out List<Border>? pieces))
        {
            pieces = new List<Border>();
            piecesAt.Add(pointId, pieces);
        }

        pieces.Add(border);
    }
}
