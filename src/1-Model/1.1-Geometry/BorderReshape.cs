// BorderReshape.cs
//
// WHAT: the list of changes for one "reshape" of the map (step 10e, the
// Edit shape tool): which junction points move to which place, and which
// borders get a new line between their two ends. Nothing else changes:
// the same points, the same borders, the same provinces, only in new places.
//
// WHY A SEPARATE CLASS: the Edit shape tool can move many nodes at once
// (a box selection of nodes dragged together). Gathering every change
// first, then making them all in one go (ProvinceMap.ReshapeBorders),
// means the map is checked once, on the final result, and the change is
// one undo step.
//
// Example: a square's corner point "p-3" dragged 2 units to the right:
//   BorderReshape reshape = new BorderReshape();
//   reshape.MovePoint("p-3", new Position(12, 0));
//   map.ReshapeBorders(reshape, 0.01);

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// The points to move and the borders to give a new line, for
/// <see cref="ProvinceMap.ReshapeBorders"/> (see the file header).
/// </summary>
public sealed class BorderReshape
{
    private readonly Dictionary<string, Position> movedPoints = new Dictionary<string, Position>(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Position>> newInnerLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);

    /// <summary>Point ID -> its new position.</summary>
    public IReadOnlyDictionary<string, Position> MovedPoints
    {
        get { return movedPoints; }
    }

    /// <summary>Border ID -> its new inner line (the positions between its two ends, which are not repeated).</summary>
    public IReadOnlyDictionary<string, List<Position>> NewInnerLines
    {
        get { return newInnerLines; }
    }

    /// <summary>True when nothing is asked.</summary>
    public bool IsEmpty
    {
        get { return movedPoints.Count == 0 && newInnerLines.Count == 0; }
    }

    /// <summary>
    /// Moves a junction point. Every border ending there follows: its end
    /// moves, its inner line stays (unless also given a new one).
    /// </summary>
    /// <param name="pointId">The point's ID.</param>
    /// <param name="newPosition">Where it goes, in map units. Asked twice, the last one counts.</param>
    public void MovePoint(string pointId, Position newPosition)
    {
        ArgumentNullException.ThrowIfNull(pointId);
        movedPoints[pointId] = newPosition;
    }

    /// <summary>Gives a border a new line between its two (possibly moved) ends.</summary>
    /// <param name="borderId">The border's ID.</param>
    /// <param name="innerLine">The positions between its ends, in order, ends NOT included. Copied.
    /// Asked twice, the last one counts.</param>
    public void SetInnerLine(string borderId, IEnumerable<Position> innerLine)
    {
        ArgumentNullException.ThrowIfNull(borderId);
        ArgumentNullException.ThrowIfNull(innerLine);
        newInnerLines[borderId] = new List<Position>(innerLine);
    }
}
