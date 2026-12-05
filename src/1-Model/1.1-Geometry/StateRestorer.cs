// StateRestorer.cs
//
// WHAT: puts some elements of a ProvinceMap back to recorded states (undo
// and redo, step 4): every ID in the record gets exactly the recorded
// element, or is removed when the record says it did not exist.
//
// WHY A SEPARATE STEP-BY-STEP ORDER: the lookup tables must never point at
// something missing. So everything named is first taken out (provinces,
// then borders, then points: the order in which they depend on each
// other), and then the recorded elements are put in, in the opposite order
// (points, borders, provinces).
//
// WHY NO SEARCH FOR AREAS: a recorded province already lists its rings of
// borders, so its area is rebuilt directly from them. Finding areas again
// would walk the whole map (130 to 185 ms at 10,000 provinces, step 2b);
// this only reads the elements named, so undo is about as fast as the edit
// was small.
//
// Safe only for records made by ProvinceMap.StartRecording/StopRecording
// on the same map: those always name every element an edit touched.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Puts elements of a map back to recorded states (see the file header).</summary>
internal static class StateRestorer
{
    /// <summary>Sets every element named in the record to its recorded state.</summary>
    /// <param name="graph">The map's border graph.</param>
    /// <param name="store">The map's provinces.</param>
    /// <param name="target">The states to put back.</param>
    public static void Restore(BorderGraph graph, ProvinceStore store, ElementStates target)
    {
        // 1. Take out everything named that exists now.
        foreach (string provinceId in target.Provinces.Keys)
        {
            if (store.Has(provinceId))
            {
                store.Remove(provinceId);
            }
        }

        foreach (string borderId in target.Borders.Keys)
        {
            if (graph.HasBorder(borderId))
            {
                graph.RemoveBorder(borderId);
            }
        }

        foreach (string pointId in target.Points.Keys)
        {
            if (graph.HasPoint(pointId))
            {
                // Fails loudly if a border still uses the point: that would
                // mean the record was not made on this map.
                graph.RemovePoint(pointId);
            }
        }

        // 2. Put in the recorded elements (null means "did not exist": leave out).
        foreach (MapPoint? point in target.Points.Values)
        {
            if (point != null)
            {
                graph.AddPoint(point);
            }
        }

        foreach (Border? border in target.Borders.Values)
        {
            if (border != null)
            {
                graph.PutBorder(border);
            }
        }

        foreach (Province? province in target.Provinces.Values)
        {
            if (province != null)
            {
                store.Add(graph, province, AreaOf(graph, province));
            }
        }
    }

    // The area a province covers, rebuilt from its rings (outer ring first,
    // then holes, as every stored province has them).
    private static Face AreaOf(BorderGraph graph, Province province)
    {
        List<FaceCycle> cycles = new List<FaceCycle>();
        foreach (ProvinceRing ring in province.Rings)
        {
            List<BorderStep> steps = new List<BorderStep>(ring.Steps);
            cycles.Add(new FaceCycle(steps, FaceFinder.TwiceArea(graph, steps), FaceFinder.BoxOf(graph, steps)));
        }

        List<FaceCycle> holes = cycles.GetRange(1, cycles.Count - 1);
        return new Face(cycles[0], holes);
    }
}
