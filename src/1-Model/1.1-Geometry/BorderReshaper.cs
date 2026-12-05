// BorderReshaper.cs
//
// WHAT: the algorithm behind ProvinceMap.ReshapeBorders (step 10e, the Edit
// shape tool): moves junction points and gives borders new lines, keeping
// every ID and every province exactly as it was, only in a new place.
//
// HOW, step by step:
//   1. check the request (IDs exist, numbers are finite);
//   2. take out every border that changes (a new line, or an end that
//      moves), move the points, and put the borders back with their new
//      lines. Two positions in a row closer than the touch distance are
//      made one (a node dropped onto its neighbour);
//   3. check the result: no point on top of another, and no changed border
//      crossing or touching another border (or itself) away from a shared
//      junction (CrossingChecker.cs);
//   4. check that every province along a changed border still goes round
//      exactly one closed area, with the same borders (ProvinceMatcher.cs).
//      This catches what step 3 cannot: for example a lake pulled away from
//      the island inside it, which crosses nothing but would leave the
//      island in the wrong province;
//   5. store the provinces' new outlines.
// If step 1, 3 or 4 fails, the change is refused; ProvinceMap.ReshapeBorders
// (or the running command, MapEditor) then puts everything back.
//
// WHY THIS WAY: shared borders (design decision 6) are stored once, so a
// border moved for one province is moved for its neighbour too: nothing
// extra is needed to keep them shared. The whole-map area search of step 4
// costs about 0.1 s on a 5,000-province map (a review measured 50 to 200
// ms for one junction move on 4,900 provinces); it runs once per edit (on
// mouse release), never while dragging. Step 3 compares each moved
// junction with every point and each changed border with every border's
// box: fine for the Edit shape tool, which edits at most 50 provinces, but
// a move of hundreds of junctions on a big map can take a second or more.
//
// RECIPES (subset 1.2) are not known here. A border whose end moves but
// whose inner line stays keeps its recipe (MapEditor sees the same inner
// line): its guide then starts at the junction's old place. That is safe,
// because everyone who uses a guide (BorderRestyler, the Edit shape tool)
// puts its ends on the junctions' present places first.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Moves points and borders in place (see the file header).</summary>
internal static class BorderReshaper
{
    /// <summary>Makes the changes, or says why they are refused (the map may then be half changed: the caller puts it back).</summary>
    /// <param name="graph">The map's borders.</param>
    /// <param name="store">The map's provinces.</param>
    /// <param name="reshape">What to change.</param>
    /// <param name="touchDistance">Closer than this (map units) counts as touching. Above 0.</param>
    /// <returns>What changed, or the refusal.</returns>
    public static ProvinceChanges Reshape(BorderGraph graph, ProvinceStore store, BorderReshape reshape, double touchDistance)
    {
        string? problem = CheckRequest(graph, reshape);
        if (problem != null)
        {
            return ProvinceChanges.Refused(problem);
        }

        List<string> changedBorders = BordersToChange(graph, reshape);
        HashSet<string> provinceIds = ProvincesAlong(store, changedBorders);
        problem = PutNewLines(graph, reshape, changedBorders, touchDistance);
        if (problem == null)
        {
            problem = FindContacts(graph, reshape, changedBorders, touchDistance);
        }

        if (problem != null)
        {
            return ProvinceChanges.Refused(problem);
        }

        Dictionary<string, Face>? areas = MatchAreas(graph, store, provinceIds);
        if (areas == null)
        {
            return ProvinceChanges.Refused("That would change which land belongs to which province "
                + "(for example a border pulled past an island or a whole province). Move the nodes less far.");
        }

        // The provinces themselves (IDs, names, rings) do not change; only
        // their stored outlines and areas are worked out again.
        foreach (KeyValuePair<string, Face> entry in areas)
        {
            Province province = store.Get(entry.Key);
            store.Remove(entry.Key);
            store.Add(graph, province, entry.Value);
        }

        AddLineResult borders = new AddLineResult(new string[0], changedBorders, new string[0], new string[0]);
        return new ProvinceChanges(new string[0], provinceIds, new string[0], borders, new string[0]);
    }

    private static string? CheckRequest(BorderGraph graph, BorderReshape reshape)
    {
        foreach (KeyValuePair<string, Position> entry in reshape.MovedPoints)
        {
            if (!graph.HasPoint(entry.Key))
            {
                return "A node no longer exists (the map changed meanwhile).";
            }

            if (!IsFinite(entry.Value))
            {
                return "A node was moved to a place that is not a number.";
            }
        }

        foreach (KeyValuePair<string, List<Position>> entry in reshape.NewInnerLines)
        {
            if (!graph.HasBorder(entry.Key))
            {
                return "A border no longer exists (the map changed meanwhile).";
            }

            foreach (Position p in entry.Value)
            {
                if (!IsFinite(p))
                {
                    return "A node was moved to a place that is not a number.";
                }
            }
        }

        return null;
    }

    private static bool IsFinite(Position p)
    {
        return double.IsFinite(p.X) && double.IsFinite(p.Y);
    }

    // The borders given a new line, and those ending at a moved point; sorted, each once.
    private static List<string> BordersToChange(BorderGraph graph, BorderReshape reshape)
    {
        HashSet<string> ids = new HashSet<string>(reshape.NewInnerLines.Keys, StringComparer.Ordinal);
        foreach (string pointId in reshape.MovedPoints.Keys)
        {
            foreach (string borderId in graph.BordersAtPointInAnyOrder(pointId))
            {
                ids.Add(borderId);
            }
        }

        List<string> sorted = new List<string>(ids);
        sorted.Sort(string.CompareOrdinal);
        return sorted;
    }

    // The provinces on either side of the changed borders.
    private static HashSet<string> ProvincesAlong(ProvinceStore store, List<string> borderIds)
    {
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (string borderId in borderIds)
        {
            foreach (bool reversed in new[] { false, true })
            {
                string? owner = store.OwnerOf(new BorderStep(borderId, reversed));
                if (owner != null)
                {
                    ids.Add(owner);
                }
            }
        }

        return ids;
    }

    // Step 2: borders out, points moved, borders back with their new lines.
    private static string? PutNewLines(BorderGraph graph, BorderReshape reshape, List<string> changedBorders, double touchDistance)
    {
        Dictionary<string, Border> old = new Dictionary<string, Border>(StringComparer.Ordinal);
        foreach (string borderId in changedBorders)
        {
            old.Add(borderId, graph.GetBorder(borderId));
            graph.RemoveBorder(borderId);
        }

        foreach (KeyValuePair<string, Position> entry in reshape.MovedPoints)
        {
            MapPoint point = graph.GetPoint(entry.Key);
            graph.RemovePoint(entry.Key);
            graph.AddPoint(new MapPoint(point.Id, entry.Value, point.Extras));
        }

        foreach (string borderId in changedBorders)
        {
            Border before = old[borderId];
            IReadOnlyList<Position> inner = reshape.NewInnerLines.TryGetValue(borderId, out List<Position>? asked)
                ? asked
                : before.InnerLine;
            List<Position> cleaned = WithoutRepeats(graph.GetPoint(before.StartPointId).Position, inner,
                graph.GetPoint(before.EndPointId).Position, touchDistance);
            if (before.IsLoop && cleaned.Count < 2)
            {
                return "A closed border (an island's whole coast) needs at least 2 nodes besides its junction.";
            }

            graph.PutBorder(new Border(before.Id, before.StartPointId, before.EndPointId, cleaned, before.Extras));
        }

        return null;
    }

    /// <summary>
    /// The inner line without positions that lie on the one before them
    /// (closer than the touch distance), nor a last one lying on the end.
    /// Example: start (0,0), inner (5,0) (5,0) (8,0), end (8,0) gives (5,0).
    /// </summary>
    /// <param name="start">The border's start.</param>
    /// <param name="inner">The inner positions.</param>
    /// <param name="end">The border's end.</param>
    /// <param name="touchDistance">Closer than this counts as the same place.</param>
    /// <returns>A new list.</returns>
    internal static List<Position> WithoutRepeats(Position start, IReadOnlyList<Position> inner, Position end, double touchDistance)
    {
        List<Position> kept = new List<Position>();
        Position previous = start;
        foreach (Position p in inner)
        {
            if (SegmentMath.Distance(previous, p) >= touchDistance)
            {
                kept.Add(p);
                previous = p;
            }
        }

        while (kept.Count > 0 && SegmentMath.Distance(kept[kept.Count - 1], end) < touchDistance)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return kept;
    }

    // Step 3: points on top of each other, borders crossing or touching.
    private static string? FindContacts(BorderGraph graph, BorderReshape reshape, List<string> changedBorders, double touchDistance)
    {
        foreach (string pointId in reshape.MovedPoints.Keys)
        {
            Position here = graph.GetPoint(pointId).Position;
            foreach (MapPoint other in graph.PointsInAnyOrder)
            {
                if (other.Id != pointId && SegmentMath.Distance(other.Position, here) < touchDistance)
                {
                    return "A junction would land on another junction. Junctions cannot be joined here: "
                        + "draw a line or merge provinces instead.";
                }
            }
        }

        foreach (string borderId in changedBorders)
        {
            if (CrossingChecker.HasBadContact(graph, borderId, touchDistance))
            {
                return "A border would cross or touch another border (or itself).";
            }
        }

        return null;
    }

    // Step 4: the area of each province along the changed borders, or null
    // when one no longer goes round exactly one area with its own borders.
    private static Dictionary<string, Face>? MatchAreas(BorderGraph graph, ProvinceStore store, HashSet<string> provinceIds)
    {
        if (provinceIds.Count == 0)
        {
            return new Dictionary<string, Face>(StringComparer.Ordinal);
        }

        List<Province> provinces = new List<Province>();
        foreach (string id in provinceIds)
        {
            provinces.Add(store.Get(id));
        }

        List<string> problems = new List<string>();
        Dictionary<string, Face> areas = ProvinceMatcher.Match(graph, provinces, problems);
        if (problems.Count > 0 || areas.Count != provinces.Count)
        {
            return null;
        }

        // Same borders is not quite enough: the area must also lie on the
        // same side of each border (a province turned inside out by a node
        // dragged across the whole province would keep its borders).
        foreach (KeyValuePair<string, Face> entry in areas)
        {
            if (!SameSides(store.SidesOf(entry.Key), entry.Value))
            {
                return null;
            }
        }

        return areas;
    }

    private static bool SameSides(IReadOnlyList<BorderStep> sides, Face face)
    {
        HashSet<BorderStep> faceSides = new HashSet<BorderStep>();
        foreach (FaceCycle cycle in face.AllCycles)
        {
            faceSides.UnionWith(cycle.Steps);
        }

        return faceSides.SetEquals(sides);
    }
}
