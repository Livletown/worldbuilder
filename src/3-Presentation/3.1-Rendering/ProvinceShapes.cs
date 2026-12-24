// ProvinceShapes.cs
//
// WHAT: everything the renderer keeps about the provinces of one map, ready
// to draw: each province's outline (full detail, for clicks), its box, its
// drawable shape at each level of detail used so far, plus a spatial index
// (GridIndex, subset 1.1) to find provinces near a position.
//
// WHY: design document, "Display": shapes are prepared once, and "only
// edited provinces are rebuilt". Preparing 10,000 provinces takes a moment;
// redoing that after each pen stroke would make drawing feel slow. So:
//   - a new map is prepared once (constructor);
//   - after an edit, Update() reads the edit's report (ProvinceChanges,
//     step 2b) and rebuilds only the provinces and borders it names, plus
//     every province that uses a changed border (a safety net: a province
//     whose border was cut must never keep its old outline);
//   - the drawable shape for a level of detail is made the first time that
//     level is drawn, then kept.
//
// The drawable shape is an Avalonia StreamGeometry. On Windows and macOS
// Avalonia draws it through Skia, the graphics library named in the design
// document. Holes (islands, lakes) are cut out with the "even-odd" rule:
// a point inside two outlines (the province and its hole) is not filled.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The renderer's prepared provinces (see the file header).</summary>
public sealed partial class ProvinceShapes
{
    private readonly ProvinceMap map;
    private readonly BorderLines lines;
    private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

    // Which provinces use each border, to rebuild them when the border changes.
    private readonly Dictionary<string, HashSet<string>> provincesOfBorder = new Dictionary<string, HashSet<string>>();

    /// <summary>Prepares every province of a map.</summary>
    /// <param name="map">The map to draw. The renderer only reads it.</param>
    public ProvinceShapes(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        this.map = map;
        lines = new BorderLines(map);
        List<Entry> built = new List<Entry>();
        foreach (Province province in map.Provinces)
        {
            built.Add(BuildEntry(province));
        }

        Index = new GridIndex(ChooseCellSize(built));
        foreach (Entry entry in built)
        {
            Store(entry);
        }
    }

    /// <summary>The spatial index of province boxes (by province ID).</summary>
    public GridIndex Index { get; }

    /// <summary>
    /// Goes up by one after every Update that changed something, so that
    /// things made from the shapes (the names on the map, NameLabels.cs)
    /// know when to be made again.
    /// </summary>
    public long Version { get; private set; }

    /// <summary>How many provinces are prepared.</summary>
    public int Count
    {
        get { return entries.Count; }
    }

    /// <summary>True if a province with this ID is prepared.</summary>
    /// <param name="provinceId">The ID to look for.</param>
    /// <returns>True if found.</returns>
    public bool Has(string provinceId)
    {
        return entries.ContainsKey(provinceId);
    }

    /// <summary>The box around every province, or null when there are none.</summary>
    /// <returns>The box, for example to fit the whole map on screen.</returns>
    public BoundingBox? MapBox()
    {
        BoundingBox? total = null;
        foreach (Entry entry in entries.Values)
        {
            BoundingBox box = entry.Box;
            total = total == null
                ? box
                : new BoundingBox(
                    Math.Min(total.Value.MinX, box.MinX), Math.Min(total.Value.MinY, box.MinY),
                    Math.Max(total.Value.MaxX, box.MaxX), Math.Max(total.Value.MaxY, box.MaxY));
        }

        return total;
    }

    /// <summary>The province's full-detail outlines (outer ring first, then holes).</summary>
    /// <param name="provinceId">A prepared province's ID.</param>
    /// <returns>The outlines; the caller must not change them.</returns>
    public IReadOnlyList<IReadOnlyList<Position>> OutlinesOf(string provinceId)
    {
        return entries[provinceId].Outlines;
    }

    /// <summary>The province itself, as it was when last prepared.</summary>
    /// <param name="provinceId">A prepared province's ID.</param>
    /// <returns>The province.</returns>
    public Province ProvinceOf(string provinceId)
    {
        return entries[provinceId].Province;
    }

    /// <summary>The drawable shape of a province at a level of detail (made on first use, then kept).</summary>
    /// <param name="provinceId">A prepared province's ID.</param>
    /// <param name="level">The level of detail (see <see cref="DetailLevels"/>).</param>
    /// <returns>The shape, in map units.</returns>
    public Geometry GeometryAt(string provinceId, int level)
    {
        Entry entry = entries[provinceId];
        if (!entry.Geometries.TryGetValue(level, out StreamGeometry? geometry))
        {
            if (entry.Geometries.Count >= DetailLevels.KeptPerShape)
            {
                entry.Geometries.Remove(DetailLevels.FarthestFrom(entry.Geometries.Keys, level));
            }

            geometry = BuildGeometry(entry.Province, level);
            entry.Geometries.Add(level, geometry);
        }

        return geometry;
    }

    /// <summary>
    /// Brings the prepared shapes up to date after an edit, rebuilding only
    /// what the edit's report names (see the file header).
    /// </summary>
    /// <param name="changes">The report returned by the edit (ProvinceMap.AddLine or MergeProvinces).</param>
    /// <returns>How many provinces were rebuilt or removed (for tests and speed reports).</returns>
    public int Update(ProvinceChanges changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (changes.WasRefused)
        {
            return 0;
        }

        HashSet<string> touched = new HashSet<string>(StringComparer.Ordinal);
        touched.UnionWith(changes.AddedProvinceIds);
        touched.UnionWith(changes.ChangedProvinceIds);
        touched.UnionWith(changes.RemovedProvinceIds);
        List<string> changedBorders = new List<string>(changes.Borders.ChangedBorderIds);
        changedBorders.AddRange(changes.Borders.RemovedBorderIds);
        foreach (string borderId in changedBorders)
        {
            lines.Forget(borderId);
            if (provincesOfBorder.TryGetValue(borderId, out HashSet<string>? users))
            {
                touched.UnionWith(users);
            }
        }

        if (touched.Count > 0 || changedBorders.Count > 0)
        {
            Version++;
        }

        foreach (string provinceId in touched)
        {
            Forget(provinceId);
            if (map.HasProvince(provinceId))
            {
                Store(BuildEntry(map.GetProvince(provinceId)));
            }
        }

        return touched.Count;
    }

    private Entry BuildEntry(Province province)
    {
        List<IReadOnlyList<Position>> outlines = new List<IReadOnlyList<Position>>();
        foreach (ProvinceRing ring in province.Rings)
        {
            outlines.Add(BorderLines.RingOutline(ring, lines.FullLine));
        }

        // The box of all rings (the outer ring alone would do on a clean
        // map; using all of them costs little and never misses a hole).
        List<Position> all = new List<Position>();
        foreach (IReadOnlyList<Position> outline in outlines)
        {
            all.AddRange(outline);
        }

        BoundingBox box = BoundingBox.Around(all);
        return new Entry(province, outlines, box, new Dictionary<int, StreamGeometry>());
    }

    private void Store(Entry entry)
    {
        string id = entry.Province.Id;
        entries.Add(id, entry);
        Index.Set(id, entry.Box);
        foreach (ProvinceRing ring in entry.Province.Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                if (!provincesOfBorder.TryGetValue(step.BorderId, out HashSet<string>? users))
                {
                    users = new HashSet<string>(StringComparer.Ordinal);
                    provincesOfBorder.Add(step.BorderId, users);
                }

                users.Add(id);
            }
        }
    }

    private void Forget(string provinceId)
    {
        if (!entries.TryGetValue(provinceId, out Entry? entry))
        {
            return;
        }

        entries.Remove(provinceId);
        Index.Remove(provinceId);
        foreach (ProvinceRing ring in entry.Province.Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                if (provincesOfBorder.TryGetValue(step.BorderId, out HashSet<string>? users))
                {
                    users.Remove(provinceId);
                    if (users.Count == 0)
                    {
                        provincesOfBorder.Remove(step.BorderId);
                    }
                }
            }
        }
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

    // A cell about twice the size of an average province box: most
    // provinces then sit in 1 to 4 cells, and a cell holds a handful.
    private static double ChooseCellSize(List<Entry> built)
    {
        if (built.Count == 0)
        {
            return 100;
        }

        double total = 0;
        foreach (Entry entry in built)
        {
            total += Math.Max(entry.Box.MaxX - entry.Box.MinX, entry.Box.MaxY - entry.Box.MinY);
        }

        double average = total / built.Count;
        return average > 0 ? 2 * average : 100;
    }

    // What is kept for one province.
    private sealed record Entry(
        Province Province,
        List<IReadOnlyList<Position>> Outlines,
        BoundingBox Box,
        Dictionary<int, StreamGeometry> Geometries);
}
