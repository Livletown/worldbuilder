// RiverMagnet.cs
//
// WHAT: the river "magnet" (step 7b): before a pen line is drawn, the parts
// of it that pass near a river whose magnet is on are pulled onto the
// river, and follow its exact course between two pulled positions.
// Example: a border drawn roughly along a river becomes the river itself.
//
// HOW: since December 2026 the rules are those of the general line magnet
// (LineMagnet.cs, subset 1.1): the line follows every node of the river,
// also along long straight pieces of the stroke, and a line that only
// crosses a river is not bent along it. Two magnet rivers that meet (a
// tributary) are followed through the node where they meet.
//
// WHY BEFORE THE COMMAND: the magnet changes no map and no river: it only
// changes the line given to DrawLineCommand, so the pen's command stays one
// undo step, as before.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Pulls pen lines onto magnet rivers (see the file header).</summary>
public static class RiverMagnet
{
    /// <summary>Pulls a pen line onto the magnet rivers near it.</summary>
    /// <param name="line">The pen line, in map units.</param>
    /// <param name="features">The map's rivers (only those with the magnet on count).</param>
    /// <param name="distance">How near a position must be to be pulled, in map units.</param>
    /// <param name="pulled">True when at least one position was pulled.</param>
    /// <returns>The new line (a new list; the given one is not changed).</returns>
    public static List<Position> Pull(IReadOnlyList<Position> line, MapFeatures features, double distance, out bool pulled)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(features);
        List<IReadOnlyList<Position>> targets = new List<IReadOnlyList<Position>>();
        foreach (River river in features.Rivers)
        {
            if (river.Effects.Magnet)
            {
                targets.Add(river.Line);
            }
        }

        pulled = false;
        if (targets.Count == 0 || line.Count == 0)
        {
            return new List<Position>(line);
        }

        List<MagnetPosition> result = LineMagnet.Pull(line, targets, distance);
        foreach (MagnetPosition position in result)
        {
            pulled = pulled || position.Stuck;
        }

        return LineMagnet.PositionsOf(result);
    }
}
