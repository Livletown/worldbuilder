// MapValidator.cs
//
// WHAT: checks that a map makes sense as a whole, and lists every problem:
//   - every ID is non-empty and used only once in the whole map;
//   - every position is a real, finite number;
//   - every border starts and ends at points that exist; a loop border
//     (start = end) has at least 2 inner positions;
//   - every recipe has a guide of at least 2 positions, a style name, a style
//     version of 1 or more, and a roughness from 0 to 1;
//   - every province has at least one ring; every ring has at least one step,
//     follows borders that exist, and closes (each step ends where the next
//     one starts, and the last step ends where the first one started).
//
// WHY HERE: MapJsonReader only checks that fields are present and have the
// right type. Whether they fit together is checked here, once, both when
// reading (so a broken file gives a clear message) and before writing (so the
// app never saves a file it could not open again).
//
// NOT CHECKED YET (step 2b, border graph): that borders do not cross, and that
// holes really lie inside their province.

using System;
using System.Collections.Generic;

using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>Finds consistency problems in a map.</summary>
public static class MapValidator
{
    /// <summary>Checks a whole map.</summary>
    /// <param name="map">The map to check.</param>
    /// <returns>Every problem found, as sentences; an empty list means the map is fine.</returns>
    public static List<string> FindProblems(MapDocument map)
    {
        ArgumentNullException.ThrowIfNull(map);
        List<string> problems = new List<string>();
        CheckIds(map, problems);

        Dictionary<string, MapPoint> pointsById = new Dictionary<string, MapPoint>(StringComparer.Ordinal);
        foreach (MapPoint point in map.Points)
        {
            pointsById.TryAdd(point.Id, point);
            CheckFinite(point.Position, "point '" + point.Id + "'", problems);
        }

        Dictionary<string, Border> bordersById = new Dictionary<string, Border>(StringComparer.Ordinal);
        foreach (Border border in map.Borders)
        {
            bordersById.TryAdd(border.Id, border);
            CheckBorder(border, pointsById, problems);
        }

        foreach (BorderRecipe recipe in map.Recipes)
        {
            CheckRecipe(recipe, problems);
        }

        foreach (Province province in map.Provinces)
        {
            CheckProvince(province, bordersById, problems);
        }

        return problems;
    }

    private static void CheckIds(MapDocument map, List<string> problems)
    {
        List<string> allIds = new List<string>();
        foreach (MapPoint point in map.Points)
        {
            allIds.Add(point.Id);
        }

        foreach (Border border in map.Borders)
        {
            allIds.Add(border.Id);
        }

        foreach (Province province in map.Provinces)
        {
            allIds.Add(province.Id);
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in allIds)
        {
            if (id.Length == 0)
            {
                problems.Add("An element has an empty ID.");
            }
            else if (!seen.Add(id) && reported.Add(id))
            {
                problems.Add("The ID '" + id + "' is used more than once.");
            }
        }
    }

    private static void CheckBorder(Border border, Dictionary<string, MapPoint> pointsById, List<string> problems)
    {
        string where = "border '" + border.Id + "'";
        if (!pointsById.ContainsKey(border.StartPointId))
        {
            problems.Add(where + ": its start point '" + border.StartPointId + "' does not exist.");
        }

        if (!pointsById.ContainsKey(border.EndPointId))
        {
            problems.Add(where + ": its end point '" + border.EndPointId + "' does not exist.");
        }

        if (border.IsLoop && border.InnerLine.Count < 2)
        {
            problems.Add(where + ": it starts and ends at the same point, so it needs at least 2 positions in its line.");
        }

        foreach (Position position in border.InnerLine)
        {
            CheckFinite(position, where, problems);
        }
    }

    private static void CheckRecipe(BorderRecipe recipe, List<string> problems)
    {
        string where = "recipe of border '" + recipe.BorderId + "'";
        if (recipe.Guide.Count < 2)
        {
            problems.Add(where + ": the guide needs at least 2 positions.");
        }

        foreach (Position position in recipe.Guide)
        {
            CheckFinite(position, where, problems);
        }

        if (recipe.StyleName.Length == 0)
        {
            problems.Add(where + ": the style name is empty.");
        }

        if (recipe.StyleVersion < 1)
        {
            problems.Add(where + ": the style version must be 1 or more.");
        }

        // Written as "not (inside the range)" so that NaN, which fails every
        // comparison, is also reported.
        if (!(recipe.Roughness >= BorderRecipe.MinimumRoughness && recipe.Roughness <= BorderRecipe.MaximumRoughness))
        {
            problems.Add(where + ": the roughness must be from 0 to 1.");
        }
    }

    private static void CheckProvince(Province province, Dictionary<string, Border> bordersById, List<string> problems)
    {
        string where = "province '" + province.Id + "'";
        if (province.Rings.Count == 0)
        {
            problems.Add(where + ": it has no ring of borders around it.");
        }

        for (int r = 0; r < province.Rings.Count; r++)
        {
            CheckRing(province.Rings[r], where + ", ring " + r, bordersById, problems);
        }
    }

    // A ring closes when each step ends where the next one starts (and the
    // last step ends where the first one started). Following a border
    // "reversed" swaps its start and end.
    private static void CheckRing(ProvinceRing ring, string where, Dictionary<string, Border> bordersById, List<string> problems)
    {
        if (ring.Steps.Count == 0)
        {
            problems.Add(where + ": it has no steps.");
            return;
        }

        List<string> fromPoints = new List<string>();
        List<string> toPoints = new List<string>();
        foreach (BorderStep step in ring.Steps)
        {
            if (!bordersById.TryGetValue(step.BorderId, out Border? border))
            {
                problems.Add(where + ": border '" + step.BorderId + "' does not exist.");
                return; // the closing check below would only add confusing messages
            }

            fromPoints.Add(step.Reversed ? border.EndPointId : border.StartPointId);
            toPoints.Add(step.Reversed ? border.StartPointId : border.EndPointId);
        }

        for (int i = 0; i < toPoints.Count; i++)
        {
            int next = (i + 1) % toPoints.Count; // after the last step comes the first one again
            if (toPoints[i] != fromPoints[next])
            {
                problems.Add(where + ": step " + i + " ends at point '" + toPoints[i]
                    + "' but step " + next + " starts at point '" + fromPoints[next] + "', so the ring does not close.");
            }
        }
    }

    private static void CheckFinite(Position position, string where, List<string> problems)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
        {
            problems.Add(where + ": a position is not a finite number.");
        }
    }
}
