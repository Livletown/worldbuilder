// FaceLayout.cs
//
// WHAT: the result of FaceFinder: every closed walk of a graph, which walk
// each border step belongs to, and which walks are holes of which areas.
//
// WHY A SEPARATE CLASS: finding which area contains a hole costs time on a
// big map, and an edit usually needs it for a handful of walks only. This
// class works it out when asked, and remembers the answer.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>The walks of a graph and how they nest (see the file header).</summary>
internal sealed class FaceLayout
{
    private readonly BorderGraph graph;
    private readonly Dictionary<BorderStep, FaceCycle> cycleOfStep = new Dictionary<BorderStep, FaceCycle>();
    private readonly List<FaceCycle> outerEdges = new List<FaceCycle>();
    private readonly List<FaceCycle> outsideWalks = new List<FaceCycle>();
    private readonly Dictionary<FaceCycle, FaceCycle?> containers = new Dictionary<FaceCycle, FaceCycle?>();

    /// <summary>Creates the layout.</summary>
    /// <param name="graph">The graph the walks were found in.</param>
    /// <param name="cycles">Every walk.</param>
    /// <param name="bridges">Borders left out because they have the same area on both sides.</param>
    public FaceLayout(BorderGraph graph, List<FaceCycle> cycles, HashSet<string> bridges)
    {
        this.graph = graph;
        Cycles = cycles;
        Bridges = bridges;
        foreach (FaceCycle cycle in cycles)
        {
            foreach (BorderStep step in cycle.Steps)
            {
                cycleOfStep.Add(step, cycle);
            }

            if (cycle.IsOuterEdge)
            {
                outerEdges.Add(cycle);
            }
            else
            {
                outsideWalks.Add(cycle);
            }
        }
    }

    /// <summary>Every walk, in a fixed order.</summary>
    public List<FaceCycle> Cycles { get; }

    /// <summary>Borders with the same area on both sides (left out of every walk).</summary>
    public HashSet<string> Bridges { get; }

    /// <summary>The walk a step belongs to, or null for a step along a bridge.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The walk, or null.</returns>
    public FaceCycle? CycleOf(BorderStep step)
    {
        if (cycleOfStep.TryGetValue(step, out FaceCycle? cycle))
        {
            return cycle;
        }

        return null;
    }

    /// <summary>Every closed area: each outer walk with its holes.</summary>
    /// <returns>A new list, in a fixed order.</returns>
    public List<Face> AllFaces()
    {
        Dictionary<FaceCycle, List<FaceCycle>> holes = new Dictionary<FaceCycle, List<FaceCycle>>();
        foreach (FaceCycle outer in outerEdges)
        {
            holes.Add(outer, new List<FaceCycle>());
        }

        foreach (FaceCycle walk in outsideWalks)
        {
            FaceCycle? container = ContainerOf(walk);
            if (container != null)
            {
                holes[container].Add(walk);
            }
        }

        List<Face> faces = new List<Face>();
        foreach (FaceCycle outer in outerEdges)
        {
            faces.Add(new Face(outer, holes[outer]));
        }

        return faces;
    }

    /// <summary>The area of an outer walk, with its holes.</summary>
    /// <param name="outer">An outer walk (positive area).</param>
    /// <returns>The area.</returns>
    public Face FaceOf(FaceCycle outer)
    {
        List<FaceCycle> holes = new List<FaceCycle>();
        foreach (FaceCycle walk in outsideWalks)
        {
            // Only walks lying within the outer walk's box can be its holes.
            if (outer.Box.Contains(new Position(walk.Box.MinX, walk.Box.MinY))
                && outer.Box.Contains(new Position(walk.Box.MaxX, walk.Box.MaxY))
                && ContainerOf(walk) == outer)
            {
                holes.Add(walk);
            }
        }

        return new Face(outer, holes);
    }

    /// <summary>
    /// The outer walk whose area holds a negative walk as a hole: the
    /// smallest outer walk of another group of borders that contains it.
    /// Null when the walk lies in the endless outside of the map.
    /// </summary>
    /// <param name="walk">A walk with a negative area.</param>
    /// <returns>The containing outer walk, or null.</returns>
    public FaceCycle? ContainerOf(FaceCycle walk)
    {
        if (containers.TryGetValue(walk, out FaceCycle? known))
        {
            return known;
        }

        // Any junction of the walk will do: another group's walks never
        // touch it, so it is clearly inside or outside each of them.
        Position probe = walk.Outline(graph)[0];
        FaceCycle? best = null;
        foreach (FaceCycle candidate in outerEdges)
        {
            if (candidate.Group == walk.Group || !candidate.Box.Contains(probe))
            {
                continue;
            }

            if (best != null && candidate.TwiceArea >= best.TwiceArea)
            {
                continue;  // a smaller container is already known
            }

            List<IReadOnlyList<Position>> outlines = new List<IReadOnlyList<Position>> { candidate.Outline(graph) };
            if (PolygonMath.Contains(outlines, probe))
            {
                best = candidate;
            }
        }

        containers.Add(walk, best);
        return best;
    }
}
