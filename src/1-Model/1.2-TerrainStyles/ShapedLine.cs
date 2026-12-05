// ShapedLine.cs
//
// WHAT: a line being shaped by a terrain style: its positions, and for
// each position the distance along the guide it "belongs to" (its anchor).
//
// WHY: when a generated line crosses itself, CrossingRepair pulls the
// positions near the crossing back toward their anchors on the guide until
// the crossing disappears. Knowing each position's anchor makes that
// possible for every style, including fjords, whose positions all belong
// to the fjord's mouth.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Positions plus, for each, its distance along the guide (see the file header).</summary>
public sealed class ShapedLine
{
    /// <summary>The positions, in order.</summary>
    public List<Position> Points { get; } = new List<Position>();

    /// <summary>For each position, the distance along the guide it belongs to.</summary>
    public List<double> Anchors { get; } = new List<double>();

    /// <summary>Number of positions.</summary>
    public int Count
    {
        get { return Points.Count; }
    }

    /// <summary>Adds a position at the end.</summary>
    /// <param name="point">The position.</param>
    /// <param name="anchor">Its distance along the guide.</param>
    public void Add(Position point, double anchor)
    {
        Points.Add(point);
        Anchors.Add(anchor);
    }
}
