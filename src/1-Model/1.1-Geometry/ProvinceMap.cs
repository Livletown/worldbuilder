// ProvinceMap.cs
//
// WHAT: a border graph together with its provinces, kept in step: every
// closed area between borders is a province, and every edit (drawing a line,
// merging two provinces) updates the provinces around it.
//
// WHY: design document, "Draw provinces": "closed regions become provinces
// automatically. Split a province by drawing a line across it; merge two by
// selecting both." BorderGraph (step 2a) handles the lines; this class adds
// the provinces on top, so that no other code can change the borders
// without the provinces following.
//
// The rules, in short (details in the files named):
//   - A province is one closed area: an outer ring and the rings of its
//     holes (FaceFinder.cs). Loose lines inside an area belong to no ring.
//     Every area made or changed by an edit gets a province.
//   - Drawing a line keeps every untouched province exactly as it was. A
//     province cut in pieces keeps its ID and name on one piece, normally
//     the largest (PieceRanking.cs); the other pieces get new IDs and the
//     same name. A new closed area in empty space becomes a new province
//     with an empty name (ProvinceUpdater.cs).
//   - Merging removes the borders the two provinces share; the merged
//     province keeps the first one's ID and name (ProvinceMerger.cs).
//   - Opening a map checks it first (MapChecker.cs). Each province's rings
//     are then rewritten in the standard order and direction. An opened
//     map may have closed areas without a province (a lake, for example);
//     they stay empty until a line is drawn across them: the pieces of an
//     area touched by an edit always become provinces.
// Like BorderGraph, this is a working structure: the app changes it only
// through commands (subset 1.5), which record each edit for undo with
// StartRecording, StopRecording and RestoreStates (in ProvinceMapUndo.cs,
// the second half of this class).

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>
/// Borders and provinces kept in step (see the file header).
/// Example: drawing a closed square on an empty map gives one province.
/// </summary>
public sealed partial class ProvinceMap
{
    private readonly BorderGraph graph;
    private readonly ProvinceStore store = new ProvinceStore();

    /// <summary>Creates an empty map.</summary>
    public ProvinceMap()
    {
        graph = new BorderGraph();
    }

    /// <summary>Creates a map from existing elements, for example from an opened file.</summary>
    /// <param name="points">The junction points.</param>
    /// <param name="borders">The borders.</param>
    /// <param name="provinces">The provinces; each must cover exactly one closed area.</param>
    /// <exception cref="ArgumentException">When <see cref="FindProblems"/> finds any problem (the message lists them).</exception>
    public ProvinceMap(IEnumerable<MapPoint> points, IEnumerable<Border> borders, IEnumerable<Province> provinces)
    {
        ArgumentNullException.ThrowIfNull(provinces);
        graph = new BorderGraph(points, borders);
        List<Province> list = new List<Province>(provinces);
        List<string> problems = new List<string>();
        ProvinceMatcher.CheckRingBorders(graph, list, problems);
        Dictionary<string, Face>? faces = problems.Count == 0 ? MapChecker.Check(graph, list, problems) : null;
        if (faces == null || problems.Count > 0)
        {
            throw new ArgumentException("The map has shape problems: " + string.Join(" ", problems), nameof(provinces));
        }

        // Each province gets the rings of its area, in the direction rule of
        // FaceCycle.cs (outer ring first), whatever order and direction the
        // file used. ID, name and extra fields are kept.
        foreach (Province province in list)
        {
            Face face = faces[province.Id];
            store.Add(graph, new Province(province.Id, province.Name, face.ToRings(), province.Extras), face);
        }
    }

    /// <summary>
    /// Checks elements for shape problems: points at the same place, borders
    /// crossing away from a junction, provinces that do not cover exactly one
    /// closed area, two provinces on one area.
    /// </summary>
    /// <param name="points">The junction points.</param>
    /// <param name="borders">The borders.</param>
    /// <param name="provinces">The provinces.</param>
    /// <returns>One sentence per problem; empty when the map is fine.</returns>
    public static List<string> FindProblems(IEnumerable<MapPoint> points, IEnumerable<Border> borders, IEnumerable<Province> provinces)
    {
        ArgumentNullException.ThrowIfNull(provinces);
        List<string> problems = new List<string>();
        BorderGraph checkedGraph;
        try
        {
            checkedGraph = new BorderGraph(points, borders);
        }
        catch (ArgumentException error)
        {
            problems.Add(error.Message);
            return problems;
        }

        List<Province> list = new List<Province>(provinces);
        ProvinceMatcher.CheckRingBorders(checkedGraph, list, problems);
        if (problems.Count == 0)
        {
            MapChecker.Check(checkedGraph, list, problems);
        }

        return problems;
    }

    /// <summary>How many provinces there are.</summary>
    public int ProvinceCount
    {
        get { return store.Count; }
    }

    /// <summary>All provinces, sorted by ID (a new list each time).</summary>
    public IReadOnlyList<Province> Provinces
    {
        get
        {
            List<Province> list = new List<Province>(store.InAnyOrder);
            list.Sort((first, second) => string.CompareOrdinal(first.Id, second.Id));
            return list;
        }
    }

    /// <summary>All junction points, sorted by ID.</summary>
    public IReadOnlyList<MapPoint> Points
    {
        get { return graph.Points; }
    }

    /// <summary>All borders, sorted by ID.</summary>
    public IReadOnlyList<Border> Borders
    {
        get { return graph.Borders; }
    }

    /// <summary>True if a province with this ID exists.</summary>
    /// <param name="provinceId">The ID to look for.</param>
    /// <returns>True if found.</returns>
    public bool HasProvince(string provinceId)
    {
        return store.Has(provinceId);
    }

    /// <summary>Finds a province by ID.</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <returns>The province.</returns>
    /// <exception cref="KeyNotFoundException">When there is no such province.</exception>
    public Province GetProvince(string provinceId)
    {
        return store.Get(provinceId);
    }

    /// <summary>Finds a border by ID.</summary>
    /// <param name="borderId">An existing border's ID.</param>
    /// <returns>The border.</returns>
    public Border GetBorder(string borderId)
    {
        return graph.GetBorder(borderId);
    }

    /// <summary>True when a border with this ID exists.</summary>
    /// <param name="borderId">The ID to look for.</param>
    /// <returns>True if found.</returns>
    public bool HasBorder(string borderId)
    {
        return graph.HasBorder(borderId);
    }

    /// <summary>The whole line of a border, junctions included.</summary>
    /// <param name="border">A border of this map.</param>
    /// <returns>A new list of positions.</returns>
    public List<Position> FullLine(Border border)
    {
        return graph.FullLine(border);
    }

    /// <summary>
    /// The province on the left of a step: walking the border in the step's
    /// direction, with Y growing downwards, "left" means the province is
    /// walked round clockwise on screen. Each border has at most one
    /// province on each side.
    /// </summary>
    /// <param name="step">A border and a direction.</param>
    /// <returns>The province ID, or null when no province lies there.</returns>
    public string? ProvinceOnLeftOf(BorderStep step)
    {
        return store.OwnerOf(step);
    }

    /// <summary>The province under a position (for example a click), or null.</summary>
    /// <param name="where">The position.</param>
    /// <returns>The province ID, or null outside every province.</returns>
    public string? FindProvinceAt(Position where)
    {
        return store.FindAt(where);
    }

    /// <summary>What a position would snap to (see <see cref="BorderGraph.FindSnapTarget"/>).</summary>
    /// <param name="where">The position.</param>
    /// <param name="snapDistance">How far to look, greater than 0.</param>
    /// <returns>The snap target.</returns>
    public SnapTarget FindSnapTarget(Position where, double snapDistance)
    {
        return graph.FindSnapTarget(where, snapDistance);
    }

    /// <summary>
    /// Draws a line (see <see cref="BorderGraph.AddLine"/>) and updates the
    /// provinces: a line across a province splits it, a closed line makes a
    /// new province.
    /// </summary>
    /// <param name="line">The drawn positions, at least 2.</param>
    /// <param name="snapDistance">The snap distance, greater than 0.</param>
    /// <returns>What changed. When the border graph refuses the line, nothing changes.</returns>
    /// <exception cref="ArgumentException">See <see cref="BorderGraph.AddLine"/>.</exception>
    public ProvinceChanges AddLine(IReadOnlyList<Position> line, double snapDistance)
    {
        AddLineResult borders = graph.AddLine(line, snapDistance);
        if (borders.WasRefused)
        {
            return ProvinceChanges.Refused("The line could not be added cleanly; try drawing it again, zoomed in.");
        }

        HashSet<string> touched = new HashSet<string>(borders.AddedBorderIds, StringComparer.Ordinal);
        touched.UnionWith(borders.ChangedBorderIds);

        // Provinces that had a side on a changed or removed border.
        HashSet<string> affected = new HashSet<string>(StringComparer.Ordinal);
        List<string> oldBorderIds = new List<string>(borders.ChangedBorderIds);
        oldBorderIds.AddRange(borders.RemovedBorderIds);
        foreach (string borderId in oldBorderIds)
        {
            AddOwner(affected, new BorderStep(borderId, false));
            AddOwner(affected, new BorderStep(borderId, true));
        }

        if (touched.Count == 0 && affected.Count == 0)
        {
            return new ProvinceChanges(new string[0], new string[0], new string[0], borders, new string[0]);
        }

        // Touched areas: those along a new or changed border, and those along
        // any side of a province that lost a border. The second kind matters
        // when snapping drops a border altogether (a sliver province squashed
        // flat): the two areas it separated become one, with no new border.
        FaceLayout layout = FaceFinder.Find(graph);
        List<Face> faces = ProvinceUpdater.TouchedFaces(layout, step =>
        {
            string? owner = store.OwnerOf(step);
            return touched.Contains(step.BorderId) || (owner != null && affected.Contains(owner));
        });
        return ProvinceUpdater.Apply(graph, store, faces, affected, null, borders, new string[0]);
    }

    /// <summary>
    /// Merges two neighbouring provinces into one: the borders they share are
    /// removed; the result keeps the first province's ID and name.
    /// </summary>
    /// <param name="keptId">The province that stays.</param>
    /// <param name="absorbedId">The province that is absorbed and disappears.</param>
    /// <returns>What changed. Refused (nothing changed) when the two share no border.</returns>
    /// <exception cref="ArgumentException">When an ID does not exist, or both IDs are the same.</exception>
    public ProvinceChanges MergeProvinces(string keptId, string absorbedId)
    {
        return ProvinceMerger.Merge(graph, store, keptId, absorbedId);
    }

    private void AddOwner(HashSet<string> owners, BorderStep step)
    {
        string? owner = store.OwnerOf(step);
        if (owner != null)
        {
            owners.Add(owner);
        }
    }
}
