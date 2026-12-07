// RiverSticking.cs
//
// WHAT: "Stick to borders" for new rivers (December 2026): before a river
// is made, the parts of its stroke that run along province borders (or
// along other rivers) are put exactly on them, through every node, and an
// end drawn near a coast or a junction lands on it. Then only the FREE
// parts get the river's style (meanders); the stuck parts stay exactly on
// the borders, so the river and the border never drift apart.
//
// WHY: the project owner found that rivers "don't really stick to
// provinces nodes". Until then a river was only the stroke (or a styled
// copy of it): drawn along a border, it ran a few pixels beside it, and
// with the "river" style it wandered across it. The same magnet rules as
// for pen lines along rivers are used (LineMagnet.cs, subset 1.1).
//
// WHY NO RECIPE FOR A STUCK RIVER: a recipe (style, roughness, seed) makes
// the WHOLE line again from a guide. A river that is partly a copy of
// borders cannot be made again that way, so it keeps its exact line only,
// like a pen line pulled by the river magnet.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Sticks new rivers to the borders and rivers near them (see the file header).</summary>
public static class RiverSticking
{
    /// <summary>Pulls a river's stroke onto the borders and rivers near it.</summary>
    /// <param name="stroke">The stroke, in map units.</param>
    /// <param name="map">The map, whose borders (and lone lines) are targets.</param>
    /// <param name="features">The rivers already drawn, also targets.</param>
    /// <param name="distance">The magnet distance, in map units, above 0.</param>
    /// <returns>The stroke's positions, each marked stuck or free.</returns>
    public static List<MagnetPosition> Stick(IReadOnlyList<Position> stroke, ProvinceMap map, MapFeatures features, double distance)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(features);
        if (stroke.Count == 0)
        {
            return new List<MagnetPosition>();
        }

        // Only lines near the stroke can be pulled onto: the others are left
        // out at once (a large map has tens of thousands of borders).
        BoundingBox near = BoundingBox.Around(stroke).Grow(distance);
        List<IReadOnlyList<Position>> targets = new List<IReadOnlyList<Position>>();
        foreach (Border border in map.Borders)
        {
            List<Position> line = map.FullLine(border);
            if (BoundingBox.Around(line).Touches(near))
            {
                targets.Add(line);
            }
        }

        foreach (River river in features.Rivers)
        {
            if (river.Line.Count >= 2 && BoundingBox.Around(river.Line).Touches(near))
            {
                targets.Add(river.Line);
            }
        }

        return LineMagnet.Pull(stroke, targets, distance);
    }

    /// <summary>True when at least one position is stuck.</summary>
    /// <param name="line">A pulled line.</param>
    /// <returns>True when any position lies on a border or river.</returns>
    public static bool AnyStuck(IReadOnlyList<MagnetPosition> line)
    {
        ArgumentNullException.ThrowIfNull(line);
        foreach (MagnetPosition position in line)
        {
            if (position.Stuck)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Makes a river from a pulled stroke: the free parts get the style
    /// (each one on its own, ends kept), the stuck parts stay exactly.
    /// With no position stuck, this is <see cref="RiverMaker.Make"/>.
    /// </summary>
    /// <param name="id">The new river's ID.</param>
    /// <param name="name">Its name.</param>
    /// <param name="pulled">The pulled stroke, at least 2 positions.</param>
    /// <param name="style">A terrain style for the free parts, or null to keep them as drawn.</param>
    /// <param name="effects">The river's effects.</param>
    /// <returns>The river (not on the map yet).</returns>
    public static River Make(string id, string name, IReadOnlyList<MagnetPosition> pulled, BorderStyleChoice? style, RiverEffects effects)
    {
        ArgumentNullException.ThrowIfNull(pulled);
        List<Position> positions = LineMagnet.PositionsOf(pulled);
        if (!AnyStuck(pulled))
        {
            return RiverMaker.Make(id, name, positions, style, effects);
        }

        if (style == null)
        {
            return new River(id, name, positions, null, effects);
        }

        // A piece between two positions is "stuck" when both ends are stuck;
        // the runs of other pieces are the free parts, styled one by one.
        List<Position> line = new List<Position> { positions[0] };
        int k = 0;
        while (k + 1 < positions.Count)
        {
            int end = k + 1;
            bool stuckPiece = pulled[k].Stuck && pulled[k + 1].Stuck;
            while (end + 1 < positions.Count && (pulled[end].Stuck && pulled[end + 1].Stuck) == stuckPiece)
            {
                end++;
            }

            List<Position> part = positions.GetRange(k, end - k + 1);
            List<Position> made = stuckPiece ? part : new List<Position>(RiverMaker.Make(id, name, part, style, effects).Line);
            for (int i = 1; i < made.Count; i++)
            {
                line.Add(made[i]);
            }

            k = end;
        }

        // The styled parts were each checked on their own; together they
        // might still touch. Then the river keeps its exact stroke.
        bool crosses = CrossingFinder.FindSelfCrossings(line).Count > 0;
        return new River(id, name, crosses ? positions : line, null, effects);
    }
}
