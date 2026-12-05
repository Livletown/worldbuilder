// ProvinceStore.cs
//
// WHAT: the provinces of a ProvinceMap, with two lookup tables kept in step
// with them:
//   - which province lies on the left of each border step ("side");
//   - each province's outline as positions, with its box, to find which
//     province lies under a position.
//
// WHY: after an edit, ProvinceUpdater must know which province each new
// area comes from. It asks "which province was here?" for a position inside
// the new area, BEFORE the old provinces are removed. So the outlines kept
// here always describe the provinces as they were before the current edit,
// until the updater replaces them.
//
// Speed: FindAt looks at every province's box (a quick rectangle test) and
// only tests the outlines of the few whose box holds the position. A finer
// index for clicks can come with the renderer (step 3) if needed.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>The provinces of a map and their lookup tables (see the file header).</summary>
internal sealed class ProvinceStore
{
    private readonly Dictionary<string, Province> provinces = new Dictionary<string, Province>(StringComparer.Ordinal);
    private readonly Dictionary<string, List<BorderStep>> sidesOfProvince = new Dictionary<string, List<BorderStep>>(StringComparer.Ordinal);
    private readonly Dictionary<BorderStep, string> ownerOfSide = new Dictionary<BorderStep, string>();
    private readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>(StringComparer.Ordinal);

    /// <summary>While set, Add and Remove record the province's old state in it first (see EditJournal.cs).</summary>
    public EditJournal? Journal { get; set; }

    /// <summary>How many provinces there are.</summary>
    public int Count
    {
        get { return provinces.Count; }
    }

    /// <summary>All provinces, in no particular order.</summary>
    public IEnumerable<Province> InAnyOrder
    {
        get { return provinces.Values; }
    }

    /// <summary>True if a province with this ID exists.</summary>
    /// <param name="provinceId">The ID.</param>
    /// <returns>True if found.</returns>
    public bool Has(string provinceId)
    {
        return provinces.ContainsKey(provinceId);
    }

    /// <summary>Finds a province by ID (fails if missing).</summary>
    /// <param name="provinceId">The ID.</param>
    /// <returns>The province.</returns>
    public Province Get(string provinceId)
    {
        return provinces[provinceId];
    }

    /// <summary>The province on the left of a step, or null if none.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The province ID, or null.</returns>
    public string? OwnerOf(BorderStep step)
    {
        if (ownerOfSide.TryGetValue(step, out string? owner))
        {
            return owner;
        }

        return null;
    }

    /// <summary>The steps that have this province on their left.</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <returns>The steps (do not change the list).</returns>
    public IReadOnlyList<BorderStep> SidesOf(string provinceId)
    {
        return sidesOfProvince[provinceId];
    }

    /// <summary>Adds a province covering one closed area.</summary>
    /// <param name="graph">The graph the area was found in.</param>
    /// <param name="province">The province.</param>
    /// <param name="face">The area it covers; its steps have the province on their left.</param>
    /// <exception cref="InvalidOperationException">When the ID or one of the sides is already taken (nothing is changed then).</exception>
    public void Add(BorderGraph graph, Province province, Face face)
    {
        // Check everything first, so that a refused province leaves no
        // half-written entries behind.
        if (provinces.ContainsKey(province.Id))
        {
            throw new InvalidOperationException($"Province '{province.Id}' already exists.");
        }

        foreach (FaceCycle cycle in face.AllCycles)
        {
            foreach (BorderStep step in cycle.Steps)
            {
                if (ownerOfSide.ContainsKey(step))
                {
                    throw new InvalidOperationException($"A side of border '{step.BorderId}' already belongs to a province.");
                }
            }
        }

        Journal?.RememberProvince(province.Id, null);
        List<BorderStep> sides = new List<BorderStep>();
        foreach (FaceCycle cycle in face.AllCycles)
        {
            foreach (BorderStep step in cycle.Steps)
            {
                sides.Add(step);
                ownerOfSide.Add(step, province.Id);
            }
        }

        provinces.Add(province.Id, province);
        sidesOfProvince.Add(province.Id, sides);
        List<IReadOnlyList<Position>> outlines = face.Outlines(graph);
        shapes.Add(province.Id, new Shape(outlines, face.Outer.Box, face.TwiceArea));
    }

    /// <summary>Removes a province and its lookup entries.</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    public void Remove(string provinceId)
    {
        Journal?.RememberProvince(provinceId, provinces[provinceId]);
        foreach (BorderStep step in sidesOfProvince[provinceId])
        {
            ownerOfSide.Remove(step);
        }

        provinces.Remove(provinceId);
        sidesOfProvince.Remove(provinceId);
        shapes.Remove(provinceId);
    }

    /// <summary>Gives a province a new name; its area and sides stay as they are (step 7).</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <param name="name">The new name (may be empty).</param>
    public void Rename(string provinceId, string name)
    {
        Province old = provinces[provinceId];
        Journal?.RememberProvince(provinceId, old);

        // Provinces are never changed in place (undo keeps the old object):
        // a renamed province is a new object with the same ID, rings and extras.
        provinces[provinceId] = new Province(old.Id, name, old.Rings, old.Extras);
    }

    /// <summary>Twice the area a province covers (twice, because that is what the area formula gives; only comparisons use it).</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <returns>Twice the area, above 0.</returns>
    public double TwiceAreaOf(string provinceId)
    {
        return shapes[provinceId].TwiceArea;
    }

    /// <summary>A province's outlines as stored (so as they were before the current edit), outer one first.</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <returns>The outlines (do not change them).</returns>
    public IReadOnlyList<IReadOnlyList<Position>> OutlinesOf(string provinceId)
    {
        return shapes[provinceId].Outlines;
    }

    /// <summary>
    /// The province whose area holds a position (as stored, so before the
    /// current edit), or null. If, by a rounding accident, two do, the
    /// smaller one is chosen.
    /// </summary>
    /// <param name="where">The position.</param>
    /// <returns>The province ID, or null.</returns>
    public string? FindAt(Position where)
    {
        string? best = null;
        double bestArea = 0;
        foreach (KeyValuePair<string, Shape> entry in shapes)
        {
            Shape shape = entry.Value;
            if (!shape.Box.Contains(where) || !PolygonMath.Contains(shape.Outlines, where))
            {
                continue;
            }

            // Ties by ID: only reachable when two provinces overlap, which a
            // clean map never has; it just keeps the answer fixed.
            bool better = best == null || shape.TwiceArea < bestArea
                || (shape.TwiceArea == bestArea && string.CompareOrdinal(entry.Key, best) < 0);
            if (better)
            {
                best = entry.Key;
                bestArea = shape.TwiceArea;
            }
        }

        return best;
    }

    // A province's outlines, box and (twice) area, for FindAt.
    private sealed record Shape(List<IReadOnlyList<Position>> Outlines, BoundingBox Box, double TwiceArea);
}
