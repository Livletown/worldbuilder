// SplitGridRivers.cs
//
// WHAT: another part of the SplitGrid class ("partial class"): the river
// cells and the question "does this growth step cross a river?" (see
// SplitGrid.cs, RIVERS, for the rules).
//
// WHY A SEPARATE FILE: SplitGrid.cs keeps the land cells; this file keeps
// the rivers, so each stays under about 300 lines.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Splitting;

/// <summary>The river part of the grid (see SplitGrid.cs).</summary>
public sealed partial class SplitGrid
{
    /// <summary>True when the straight step between the middles of two neighbouring cells crosses a river line.</summary>
    /// <param name="from">A cell.</param>
    /// <param name="to">A neighbouring cell (side or corner).</param>
    /// <returns>True when a river lies across the step.</returns>
    public bool StepCrossesRiver(int from, int to)
    {
        if (!River[from] && !River[to])
        {
            return false;
        }

        Position a = CentreOf(from);
        Position b = CentreOf(to);
        foreach (int cell in new[] { from, to })
        {
            if (!riverSegments.TryGetValue(cell, out List<(Position A, Position B)>? list))
            {
                continue;
            }

            foreach ((Position start, Position end) in list)
            {
                if (SegmentMath.TryCrossing(a, b, start, end, out SegmentCrossing _))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Marks the river cells along one river: points every half cell, each
    // marking a 2 x 2 block of land cells. Segments that miss the grid are skipped.
    private void MarkRiver(IReadOnlyList<Position> river)
    {
        for (int i = 0; i + 1 < river.Count; i++)
        {
            Position a = river[i];
            Position b = river[i + 1];
            if (!BoundingBox.OfSegment(a, b).Touches(GridBox()))
            {
                continue;
            }

            int steps = (int)Math.Ceiling(SegmentMath.Distance(a, b) / (CellSize / 2)) + 1;

            for (int k = 0; k <= steps; k++)
            {
                MarkRiverBlock(SegmentMath.PointAt(a, b, (double)k / steps), a, b);
            }
        }
    }

    private BoundingBox GridBox()
    {
        return new BoundingBox(Origin.X, Origin.Y, Origin.X + (Width * CellSize), Origin.Y + (Height * CellSize));
    }

    private void MarkRiverBlock(Position where, Position segmentStart, Position segmentEnd)
    {
        int start = CellAt(where);
        if (start < 0)
        {
            return;
        }

        int column = start % Width;
        int row = start / Width;
        for (int dy = 0; dy <= 1; dy++)
        {
            for (int dx = 0; dx <= 1; dx++)
            {
                int c = column + dx;
                int r = row + dy;
                int cell = (r * Width) + c;
                if (c < Width && r < Height && Land[cell])
                {
                    River[cell] = true;
                    if (!riverSegments.TryGetValue(cell, out List<(Position A, Position B)>? list))
                    {
                        list = new List<(Position A, Position B)>();
                        riverSegments[cell] = list;
                    }

                    if (list.Count == 0 || list[list.Count - 1] != (segmentStart, segmentEnd))
                    {
                        list.Add((segmentStart, segmentEnd));
                    }
                }
            }
        }
    }
}
