// MapValidator.cs
//
// WHAT: checks that a map makes sense as a whole, and lists every problem:
//   - every ID is non-empty and used only once in the whole map;
//   - extra fields (from newer versions) are valid JSON and do not reuse the
//     name of a known field;
//   - every position is a real, finite number;
//   - every border starts and ends at points that exist; a loop border
//     (start = end) has at least 2 inner positions;
//   - every recipe has a guide of at least 2 positions, a style name, a style
//     version of 1 or more, and a roughness from 0 to 1;
//   - (step 7) attributes and their choices, (step 9) history dates: see MapValidatorAttributes.cs;
//   - (step 7b) rivers and cities: see MapValidatorFeatures.cs;
//   - every province has at least one ring; every ring has at least one step,
//     follows borders that exist, and closes (each step ends where the next
//     one starts, and the last step ends where the first one started).
//
// WHY HERE: MapJsonReader only checks that fields are present and have the
// right type. Whether they fit together is checked here, once, both when
// reading (so a broken file gives a clear message) and before writing (so the
// app never saves a file it could not open again).
//
// SHAPE CHECKS (step 2b): once everything above is fine, the shapes are
// checked by the geometry code (ProvinceMap.FindProblems in subset 1.1):
// no two points at the same place, no borders crossing away from a
// junction, every province exactly one closed area (so a hole must lie
// inside its province), no two provinces on the same area. They run only
// when the first checks pass, because they need borders and rings that
// make sense.

using System;
using System.Collections.Generic;
using System.Text.Json;

using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>Finds consistency problems in a map.</summary>
public static partial class MapValidator
{
    /// <summary>Checks a whole map.</summary>
    /// <param name="map">The map to check.</param>
    /// <returns>
    /// Every problem found, as sentences starting with the element's place in
    /// the file, such as "borders[3] ('bd-x'): its start point 'pt-y' does not
    /// exist." An empty list means the map is fine.
    /// </returns>
    public static List<string> FindProblems(MapDocument map)
    {
        ArgumentNullException.ThrowIfNull(map);
        List<string> problems = new List<string>();
        CheckExtras(map.Extras, FieldNames.KnownAtTop, "the top of the file", problems);

        // Remembers which place first used each ID, to name both places of a duplicate.
        Dictionary<string, string> placeOfId = new Dictionary<string, string>(StringComparer.Ordinal);

        CheckAttributes(map.Attributes, placeOfId, problems);
        CheckDates(map.Time.Timeline, placeOfId, problems);
        CheckFeatures(map.Features, placeOfId, problems);

        Dictionary<string, MapPoint> pointsById = new Dictionary<string, MapPoint>(StringComparer.Ordinal);
        for (int i = 0; i < map.Points.Count; i++)
        {
            MapPoint point = map.Points[i];
            string where = Place(FieldNames.Points, i, point.Id);
            CheckId(point.Id, where, placeOfId, problems);
            pointsById.TryAdd(point.Id, point);
            CheckFinite(point.Position, where, problems);
            CheckExtras(point.Extras, FieldNames.KnownInPoint, where, problems);
        }

        Dictionary<string, Border> bordersById = new Dictionary<string, Border>(StringComparer.Ordinal);
        for (int i = 0; i < map.Borders.Count; i++)
        {
            Border border = map.Borders[i];
            string where = Place(FieldNames.Borders, i, border.Id);
            CheckId(border.Id, where, placeOfId, problems);
            bordersById.TryAdd(border.Id, border);
            CheckBorder(border, where, pointsById, problems);
            CheckExtras(border.Extras, FieldNames.KnownInBorder, where, problems);

            BorderRecipe? recipe = map.FindRecipe(border.Id);
            if (recipe != null)
            {
                CheckRecipe(recipe, where + ", recipe", problems);
                CheckExtras(recipe.Extras, FieldNames.KnownInRecipe, where + ", recipe", problems);
            }
        }

        for (int i = 0; i < map.Provinces.Count; i++)
        {
            Province province = map.Provinces[i];
            string where = Place(FieldNames.Provinces, i, province.Id);
            CheckId(province.Id, where, placeOfId, problems);
            CheckProvince(province, where, bordersById, problems);
            CheckExtras(province.Extras, FieldNames.KnownInProvince, where, problems);
        }

        if (problems.Count == 0)
        {
            foreach (string problem in ProvinceMap.FindProblems(map.Points, map.Borders, map.Provinces))
            {
                problems.Add("Map shape: " + problem);
            }
        }

        return problems;
    }

    // "borders[3] ('bd-x')": the list, the position in it (counted from 0, as
    // in the reader's messages) and the ID, so it can be found by searching.
    private static string Place(string listName, int index, string id)
    {
        return listName + "[" + index + "] ('" + id + "')";
    }

    private static void CheckId(string id, string where, Dictionary<string, string> placeOfId, List<string> problems)
    {
        if (id.Length == 0)
        {
            problems.Add(where + ": the ID is empty.");
        }
        else if (placeOfId.TryGetValue(id, out string? firstPlace))
        {
            problems.Add(where + ": the ID is already used by " + firstPlace + ".");
        }
        else
        {
            placeOfId.Add(id, where);
        }
    }

    // Extra fields come from files, but code could also build them by hand.
    // A name that is also a known field, or a value that is not JSON, would
    // make the written file impossible to open again, so both are refused.
    private static void CheckExtras(ExtraFields extras, IReadOnlyList<string> knownNames, string where, List<string> problems)
    {
        foreach (KeyValuePair<string, string> field in extras.All)
        {
            foreach (string knownName in knownNames)
            {
                if (knownName == field.Key)
                {
                    problems.Add(where + ": the extra field '" + field.Key + "' has the name of a known field.");
                }
            }

            try
            {
                using JsonDocument parsed = JsonDocument.Parse(field.Value);
            }
            catch (JsonException)
            {
                problems.Add(where + ": the extra field '" + field.Key + "' is not valid JSON.");
            }
        }
    }

    private static void CheckBorder(Border border, string where, Dictionary<string, MapPoint> pointsById, List<string> problems)
    {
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

    private static void CheckRecipe(BorderRecipe recipe, string where, List<string> problems)
    {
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

    private static void CheckProvince(Province province, string where, Dictionary<string, Border> bordersById, List<string> problems)
    {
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
