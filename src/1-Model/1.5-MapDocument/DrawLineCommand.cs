// DrawLineCommand.cs
//
// WHAT: the command "draw a line": adds a drawn line to the map. Crossing
// a province splits it; a closed line makes a new province
// (ProvinceMap.AddLine in 1.1 has all the rules).
//
// WHY: the pen tool (subset 3.2) turns a mouse stroke into this command.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Geometry;

namespace FantasyMap.Model.MapDocument;

/// <summary>
/// Draws one line. Example: <c>new DrawLineCommand(positions, 2.0)</c> where
/// 2.0 is the snap distance in map units.
/// </summary>
public sealed class DrawLineCommand : IMapCommand
{
    private readonly List<Position> line;
    private readonly double snapDistance;

    /// <summary>Prepares the command (the positions are copied).</summary>
    /// <param name="line">The drawn positions, in map units, at least 2.</param>
    /// <param name="snapDistance">Positions closer than this join existing points and borders; greater than 0.</param>
    /// <exception cref="ArgumentException">Fewer than 2 positions, or a snap distance that is not above 0.</exception>
    public DrawLineCommand(IReadOnlyList<Position> line, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Count < 2)
        {
            throw new ArgumentException("A line needs at least 2 positions.", nameof(line));
        }

        if (!(snapDistance > 0) || double.IsInfinity(snapDistance))
        {
            throw new ArgumentException("The snap distance must be a number above 0.", nameof(snapDistance));
        }

        this.line = new List<Position>(line);
        this.snapDistance = snapDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Draw line"; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        ProvinceChanges changes = map.AddLine(line, snapDistance);
        return changes.RefusalReason;
    }
}
