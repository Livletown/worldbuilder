// ElementStates.cs
//
// WHAT: a record of some map elements (points, borders, provinces) as they
// were at one moment: for each ID, the element, or "nothing" (null) when no
// element with that ID existed then.
//
// WHY: this is what undo and redo are made of (step 4). Elements are never
// changed in place (a changed border is a new Border object with the same
// ID), so keeping the old objects is enough to remember the old map. An
// edit only touches a few elements, so an undo step only keeps those few,
// not a copy of the whole map: undo costs about as much as the edit itself,
// whatever the size of the map.
//
// How it is used (see ProvinceMap.StartRecording):
//   before = the touched elements as they were before an edit;
//   after  = the same IDs as they are after it.
// Undo puts "before" back; redo puts "after" back.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// Some elements of a map at one moment (see the file header).
/// Example: after drawing a closed square on an empty map, the "before"
/// states list the new border, point and province IDs, each with null.
/// </summary>
public sealed class ElementStates
{
    private readonly Dictionary<string, MapPoint?> points;
    private readonly Dictionary<string, Border?> borders;
    private readonly Dictionary<string, Province?> provinces;

    /// <summary>Creates a record (the dictionaries are copied).</summary>
    /// <param name="points">Point ID to the point, or to null when it did not exist.</param>
    /// <param name="borders">Border ID to the border, or to null.</param>
    /// <param name="provinces">Province ID to the province, or to null.</param>
    public ElementStates(
        IReadOnlyDictionary<string, MapPoint?> points,
        IReadOnlyDictionary<string, Border?> borders,
        IReadOnlyDictionary<string, Province?> provinces)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(borders);
        ArgumentNullException.ThrowIfNull(provinces);
        this.points = new Dictionary<string, MapPoint?>(points, StringComparer.Ordinal);
        this.borders = new Dictionary<string, Border?>(borders, StringComparer.Ordinal);
        this.provinces = new Dictionary<string, Province?>(provinces, StringComparer.Ordinal);
    }

    /// <summary>Point ID to the point, or to null when no such point existed.</summary>
    public IReadOnlyDictionary<string, MapPoint?> Points
    {
        get { return points; }
    }

    /// <summary>Border ID to the border, or to null when no such border existed.</summary>
    public IReadOnlyDictionary<string, Border?> Borders
    {
        get { return borders; }
    }

    /// <summary>Province ID to the province, or to null when no such province existed.</summary>
    public IReadOnlyDictionary<string, Province?> Provinces
    {
        get { return provinces; }
    }

    /// <summary>True when the record names no element at all.</summary>
    public bool IsEmpty
    {
        get { return points.Count == 0 && borders.Count == 0 && provinces.Count == 0; }
    }

    /// <summary>
    /// Compares two records of the SAME IDs (taken at two moments) and says
    /// what changed between them, as the report the renderer reads.
    /// An element counts as changed when its content differs (an edit can
    /// take a border out and put back an equal copy: that is no change).
    /// </summary>
    /// <param name="earlier">The elements at the first moment.</param>
    /// <param name="later">The same IDs at the second moment.</param>
    /// <returns>The report of what changed from earlier to later.</returns>
    public static ProvinceChanges Compare(ElementStates earlier, ElementStates later)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        ArgumentNullException.ThrowIfNull(later);
        Lists pointLists = Sort(earlier.points, later.points, SamePoint);
        Lists borderLists = Sort(earlier.borders, later.borders, SameBorder);
        Lists provinceLists = Sort(earlier.provinces, later.provinces, SameProvince);

        // Since step 10e (Edit shape), points and borders can change in
        // place: a province then keeps its content (same ID, name, rings) but
        // not its shape, and a border at a moved point keeps its inner line.
        // Both are reported as changed too, for the renderer to redraw them.
        AddMovedShapes(pointLists.Changed, later, borderLists.Changed, provinceLists.Changed);

        // The report has no list of changed points: a moved point shows
        // through its borders.
        AddLineResult borderReport = new AddLineResult(
            borderLists.Added, borderLists.Changed, borderLists.Removed, pointLists.Added);
        return new ProvinceChanges(
            provinceLists.Added, provinceLists.Changed, provinceLists.Removed, borderReport, pointLists.Removed);
    }

    /// <summary>True when the two records hold elements with the same content for the same IDs.</summary>
    /// <param name="earlier">The first record.</param>
    /// <param name="later">The second record.</param>
    /// <returns>True when nothing changed between them.</returns>
    public static bool AreSame(ElementStates earlier, ElementStates later)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        ArgumentNullException.ThrowIfNull(later);
        Lists pointLists = Sort(earlier.points, later.points, SamePoint);
        Lists borderLists = Sort(earlier.borders, later.borders, SameBorder);
        Lists provinceLists = Sort(earlier.provinces, later.provinces, SameProvince);
        return pointLists.IsEmpty && borderLists.IsEmpty && provinceLists.IsEmpty;
    }

    // Sorts the IDs of two records into added, changed and removed.
    // "same" says whether two elements have the same content.
    private static Lists Sort<T>(Dictionary<string, T?> earlier, Dictionary<string, T?> later, Func<T, T, bool> same)
        where T : class
    {
        Lists lists = new Lists();
        foreach (KeyValuePair<string, T?> entry in earlier)
        {
            later.TryGetValue(entry.Key, out T? after);
            T? before = entry.Value;
            if (before == null && after != null)
            {
                lists.Added.Add(entry.Key);
            }
            else if (before != null && after == null)
            {
                lists.Removed.Add(entry.Key);
            }
            else if (before != null && after != null && !same(before, after))
            {
                lists.Changed.Add(entry.Key);
            }
        }

        return lists;
    }

    // Same content: same ID, position and extra fields.
    private static bool SamePoint(MapPoint first, MapPoint second)
    {
        return ReferenceEquals(first, second)
            || (first.Id == second.Id && first.Position == second.Position && ReferenceEquals(first.Extras, second.Extras));
    }

    // Same content: same ID, ends, line and extra fields.
    internal static bool SameBorder(Border first, Border second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        if (first.Id != second.Id || first.StartPointId != second.StartPointId || first.EndPointId != second.EndPointId
            || !ReferenceEquals(first.Extras, second.Extras) || first.InnerLine.Count != second.InnerLine.Count)
        {
            return false;
        }

        for (int i = 0; i < first.InnerLine.Count; i++)
        {
            if (first.InnerLine[i] != second.InnerLine[i])
            {
                return false;
            }
        }

        return true;
    }

    // Same content: same ID, name, rings (step by step) and extra fields.
    private static bool SameProvince(Province first, Province second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        if (first.Id != second.Id || first.Name != second.Name || !ReferenceEquals(first.Extras, second.Extras)
            || first.Rings.Count != second.Rings.Count)
        {
            return false;
        }

        for (int r = 0; r < first.Rings.Count; r++)
        {
            IReadOnlyList<BorderStep> firstSteps = first.Rings[r].Steps;
            IReadOnlyList<BorderStep> secondSteps = second.Rings[r].Steps;
            if (firstSteps.Count != secondSteps.Count)
            {
                return false;
            }

            for (int i = 0; i < firstSteps.Count; i++)
            {
                if (firstSteps[i] != secondSteps[i])
                {
                    return false;
                }
            }
        }

        return true;
    }

    // Adds to the changed lists: the borders ending at a moved point, and
    // the provinces (touched by the edit) along a changed border. Both are
    // found in the "later" record, which holds every element the edit touched.
    private static void AddMovedShapes(List<string> movedPoints, ElementStates later, List<string> changedBorders,
        List<string> changedProvinces)
    {
        HashSet<string> moved = new HashSet<string>(movedPoints, StringComparer.Ordinal);
        HashSet<string> borders = new HashSet<string>(changedBorders, StringComparer.Ordinal);
        foreach (Border? border in later.borders.Values)
        {
            if (border != null && (moved.Contains(border.StartPointId) || moved.Contains(border.EndPointId)) && borders.Add(border.Id))
            {
                changedBorders.Add(border.Id);
            }
        }

        HashSet<string> provinces = new HashSet<string>(changedProvinces, StringComparer.Ordinal);
        foreach (Province? province in later.provinces.Values)
        {
            if (province == null || provinces.Contains(province.Id))
            {
                continue;
            }

            if (UsesAnyOf(province, borders))
            {
                provinces.Add(province.Id);
                changedProvinces.Add(province.Id);
            }
        }
    }

    // True when one of the province's rings goes along one of the borders.
    private static bool UsesAnyOf(Province province, HashSet<string> borderIds)
    {
        foreach (ProvinceRing ring in province.Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                if (borderIds.Contains(step.BorderId))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Three lists of IDs.
    private sealed class Lists
    {
        public List<string> Added { get; } = new List<string>();

        public List<string> Changed { get; } = new List<string>();

        public List<string> Removed { get; } = new List<string>();

        public bool IsEmpty
        {
            get { return Added.Count == 0 && Changed.Count == 0 && Removed.Count == 0; }
        }
    }
}
