// FaceCycle.cs
//
// WHAT: one closed walk along borders found by FaceFinder: the steps, the
// area it encloses, and its bounding box. Also "Face": one closed area of
// the map, made of an outer walk and the walks around its holes.
//
// WHY: provinces are exactly these closed areas. A walk with a POSITIVE area
// is the outer edge of an area; a walk with a NEGATIVE area goes round the
// outside of a separate group of borders (an island, or a whole continent)
// and is a hole in whatever area contains it, or part of the endless
// outside of the map.
//
// Direction rule used everywhere in step 2b: when walking a ring step by
// step, the area it belongs to is on the LEFT in the shoelace sense, i.e.
// every outer ring has a positive area (PolygonMath.TwiceSignedArea) and
// every hole ring a negative one. With Y growing downwards this means outer
// rings go clockwise on screen.

using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>One closed walk along borders (see the file header).</summary>
internal sealed class FaceCycle
{
    private List<Position>? outline;

    /// <summary>Creates a walk; its outline is computed only when first asked for.</summary>
    /// <param name="steps">The steps, in walking order.</param>
    /// <param name="twiceArea">Twice its signed area.</param>
    /// <param name="box">Bounding box of all its borders.</param>
    public FaceCycle(List<BorderStep> steps, double twiceArea, BoundingBox box)
    {
        Steps = steps;
        TwiceArea = twiceArea;
        Box = box;
    }

    /// <summary>The steps, in walking order.</summary>
    public List<BorderStep> Steps { get; }

    /// <summary>Twice the signed area: positive for an outer edge, negative otherwise.</summary>
    public double TwiceArea { get; }

    /// <summary>The bounding box of all its borders.</summary>
    public BoundingBox Box { get; }

    /// <summary>Which connected group of borders the walk belongs to (set by FaceFinder).</summary>
    public int Group { get; set; }

    /// <summary>True for the outer edge of an area.</summary>
    public bool IsOuterEdge
    {
        get { return TwiceArea > 0; }
    }

    /// <summary>The positions of the walk, each junction once (the last connects back to the first).</summary>
    /// <param name="graph">The graph the walk was found in.</param>
    /// <returns>The positions (computed once, then kept).</returns>
    public List<Position> Outline(BorderGraph graph)
    {
        if (outline == null)
        {
            outline = OutlineOf(graph, Steps);
        }

        return outline;
    }

    /// <summary>The positions of a closed walk, each junction once.</summary>
    /// <param name="graph">The graph holding the borders.</param>
    /// <param name="steps">The steps of the walk.</param>
    /// <returns>A new list of positions.</returns>
    public static List<Position> OutlineOf(BorderGraph graph, IReadOnlyList<BorderStep> steps)
    {
        List<Position> positions = new List<Position>();
        foreach (BorderStep step in steps)
        {
            List<Position> line = graph.FullLine(graph.GetBorder(step.BorderId));
            if (step.Reversed)
            {
                line.Reverse();
            }

            // The last position is the next step's first one: added by that step.
            line.RemoveAt(line.Count - 1);
            positions.AddRange(line);
        }

        return positions;
    }
}

/// <summary>One closed area of the map: an outer walk and the walks around its holes.</summary>
internal sealed class Face
{
    /// <summary>Creates an area.</summary>
    /// <param name="outer">The outer walk (positive area).</param>
    /// <param name="holes">The walks around its holes (negative areas).</param>
    public Face(FaceCycle outer, List<FaceCycle> holes)
    {
        Outer = outer;
        Holes = holes;
    }

    /// <summary>The outer walk.</summary>
    public FaceCycle Outer { get; }

    /// <summary>The walks around the holes.</summary>
    public List<FaceCycle> Holes { get; }

    /// <summary>Twice the area that is really covered (outer area minus holes).</summary>
    public double TwiceArea
    {
        get
        {
            double sum = Outer.TwiceArea;
            foreach (FaceCycle hole in Holes)
            {
                sum += hole.TwiceArea;  // negative
            }

            return sum;
        }
    }

    /// <summary>All walks: the outer one first, then the holes.</summary>
    public List<FaceCycle> AllCycles
    {
        get
        {
            List<FaceCycle> all = new List<FaceCycle> { Outer };
            all.AddRange(Holes);
            return all;
        }
    }

    /// <summary>The outlines of all walks, outer one first.</summary>
    /// <param name="graph">The graph the walks were found in.</param>
    /// <returns>A new list of outlines.</returns>
    public List<IReadOnlyList<Position>> Outlines(BorderGraph graph)
    {
        List<IReadOnlyList<Position>> outlines = new List<IReadOnlyList<Position>>();
        foreach (FaceCycle cycle in AllCycles)
        {
            outlines.Add(cycle.Outline(graph));
        }

        return outlines;
    }

    /// <summary>The province rings of this area: outer ring first, then holes.</summary>
    /// <returns>New rings.</returns>
    public List<ProvinceRing> ToRings()
    {
        List<ProvinceRing> rings = new List<ProvinceRing>();
        foreach (FaceCycle cycle in AllCycles)
        {
            rings.Add(new ProvinceRing(cycle.Steps));
        }

        return rings;
    }
}
