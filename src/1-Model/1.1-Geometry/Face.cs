// Face.cs
//
// WHAT: one closed area of the map, made of an outer walk and the walks
// around its holes (each a FaceCycle).
//
// WHY: a province covers exactly one such area. Keeping the outer walk and
// the holes together lets the area, the outlines and the province rings be
// computed in one place.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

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
