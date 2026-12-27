// RiverShaperSplit.cs
//
// WHAT: the second part of RiverShaper ("partial class": one class written
// in several files): a river that splits provinces, switched on and off.
// The rules are in RiverShaper.cs's header (SPLIT).
//
// WHY A SEPARATE FILE: RiverShaper.cs stays under the 300-line limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Split rivers (see RiverShaper.cs).</summary>
internal static partial class RiverShaper
{
    /// <summary>
    /// The distance within which a border counts as lying exactly along a
    /// river: a millionth of the river's length (at least 1e-9), so it
    /// depends only on the river, never on the zoom.
    /// </summary>
    /// <param name="line">The river's line.</param>
    /// <returns>The distance, in map units.</returns>
    public static double SplitTolerance(IReadOnlyList<Position> line)
    {
        return Math.Max(ChannelOutline.LengthOf(line) * 1e-6, 1e-9);
    }

    private static string? Split(ProvinceMap map, River river, double snapDistance, out River shaped)
    {
        List<Position> line = new List<Position>(river.Line);
        bool closed = line[0] == line[line.Count - 1];
        line[0] = map.FindSnapTarget(line[0], snapDistance).Where;
        line[line.Count - 1] = closed ? line[0] : map.FindSnapTarget(line[line.Count - 1], snapDistance).Where;
        double tolerance = SplitTolerance(line);

        // Borders already along the river are the user's own: remembered,
        // so switching Split off leaves them.
        List<IReadOnlyList<Position>> kept = new List<IReadOnlyList<Position>>();
        foreach (string borderId in BordersAlong(map, line, tolerance))
        {
            kept.Add(map.FullLine(map.GetBorder(borderId)));
        }

        // The recipe made the line before its ends were snapped: it only
        // still describes the line when the ends did not move.
        bool sameLine = line[0] == river.Line[0] && line[line.Count - 1] == river.Line[river.Line.Count - 1];
        shaped = new River(river.Id, river.Name, line, sameLine ? river.Recipe : null, river.Effects, river.Extras,
            ShapeRecord.ForSplit(kept));
        HashSet<string> loneBefore = new HashSet<string>(map.FindLoneBorderIds(), StringComparer.Ordinal);
        ProvinceChanges changes = map.AddLine(line, tolerance);
        if (changes.WasRefused)
        {
            return changes.RefusalReason;
        }

        // The parts of the river out at sea cut nothing: they are new lone
        // lines (no province on either side) and are erased again.
        HashSet<string> loneNow = new HashSet<string>(map.FindLoneBorderIds(), StringComparer.Ordinal);
        List<string> atSea = new List<string>();
        foreach (string borderId in BordersAlong(map, line, tolerance))
        {
            if (loneNow.Contains(borderId) && !loneBefore.Contains(borderId))
            {
                atSea.Add(borderId);
            }
        }

        return atSea.Count > 0 ? map.EraseBorders(atSea).RefusalReason : null;
    }

    private static string? Unsplit(ProvinceMap map, River river)
    {
        return Unsplit(map, river, false);
    }

    /// <summary>
    /// Takes back a split river's cut only where it still runs between TWO
    /// provinces (DeleteSelectionCommand, after the selected provinces were
    /// deleted): a border along the river with empty space on one side is
    /// now a coast, and erasing a coast would make the province beside it
    /// vanish, so it stays.
    /// </summary>
    /// <param name="map">The map (changed).</param>
    /// <param name="river">A river whose shaping is Split.</param>
    /// <returns>Null when done (or nothing to take back); otherwise why not, in plain words.</returns>
    public static string? UnsplitBetweenProvinces(ProvinceMap map, River river)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(river);
        return Unsplit(map, river, true);
    }

    private static string? Unsplit(ProvinceMap map, River river, bool onlyBetweenProvinces)
    {
        List<string> erase = BordersToErase(map, river, onlyBetweenProvinces);
        return erase.Count > 0 ? map.EraseBorders(erase).RefusalReason : null;
    }

    /// <summary>
    /// The pairs of provinces that taking back a split river's cut would
    /// join into one (MoveSelectionCommand checks them before moving a
    /// river with only one of the two provinces selected).
    /// </summary>
    /// <param name="map">The map (not changed).</param>
    /// <param name="river">Any river; only a Split one gives pairs.</param>
    /// <returns>Each pair once per border between them; empty when nothing would be joined.</returns>
    public static List<(string Left, string Right)> ProvincesJoinedByUnshaping(ProvinceMap map, River river)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(river);
        List<(string Left, string Right)> pairs = new List<(string Left, string Right)>();
        if (river.Effects.Shaping != RiverShaping.Split)
        {
            return pairs;
        }

        foreach (string borderId in BordersToErase(map, river, false))
        {
            string? left = map.ProvinceOnLeftOf(new BorderStep(borderId, false));
            string? right = map.ProvinceOnLeftOf(new BorderStep(borderId, true));
            if (left != null && right != null)
            {
                pairs.Add((left, right));
            }
        }

        return pairs;
    }

    // The borders along the river that its cut made (those the map already
    // had before, its "kept lines", stay; with onlyBetweenProvinces, coasts
    // stay too).
    private static List<string> BordersToErase(ProvinceMap map, River river, bool onlyBetweenProvinces)
    {
        double tolerance = SplitTolerance(river.Line);
        IReadOnlyList<IReadOnlyList<Position>> kept = river.ShapingRecord?.KeptLines ?? new List<IReadOnlyList<Position>>();
        List<string> erase = new List<string>();
        foreach (string borderId in BordersAlong(map, river.Line, tolerance))
        {
            List<Position> line = map.FullLine(map.GetBorder(borderId));
            bool keep = false;
            foreach (IReadOnlyList<Position> keptLine in kept)
            {
                keep = keep || LiesAlong(line, keptLine, tolerance);
            }

            if (onlyBetweenProvinces && !HasProvincesOnBothSides(map, borderId))
            {
                keep = true;
            }

            if (!keep)
            {
                erase.Add(borderId);
            }
        }

        return erase;
    }

    // True when a province lies on each side of the border.
    private static bool HasProvincesOnBothSides(ProvinceMap map, string borderId)
    {
        return map.ProvinceOnLeftOf(new BorderStep(borderId, false)) != null
            && map.ProvinceOnLeftOf(new BorderStep(borderId, true)) != null;
    }

    // The borders lying exactly along a line.
    private static List<string> BordersAlong(ProvinceMap map, IReadOnlyList<Position> line, double tolerance)
    {
        List<string> found = new List<string>();
        foreach (Border border in map.Borders)
        {
            if (LiesAlong(map.FullLine(border), line, tolerance))
            {
                found.Add(border.Id);
            }
        }

        return found;
    }

    /// <summary>
    /// True when all positions of a border's line, and the middles of its
    /// pieces, lie on another line (also used by TinyProvinceMerge.cs, to
    /// know which borders a river runs along).
    /// </summary>
    /// <param name="positions">The border's line.</param>
    /// <param name="line">The other line, for example a river's.</param>
    /// <param name="tolerance">How far still counts as "on the line" (see <see cref="SplitTolerance"/>).</param>
    /// <returns>True when the border follows the line all the way.</returns>
    public static bool LiesAlong(IReadOnlyList<Position> positions, IReadOnlyList<Position> line, double tolerance)
    {
        // Most borders are far away: their first position already says so.
        if (SegmentMath.DistanceToLine(positions[0], line) > tolerance)
        {
            return false;
        }

        for (int i = 1; i < positions.Count; i++)
        {
            Position middle = SegmentMath.PointAt(positions[i - 1], positions[i], 0.5);
            if (SegmentMath.DistanceToLine(positions[i], line) > tolerance || SegmentMath.DistanceToLine(middle, line) > tolerance)
            {
                return false;
            }
        }

        return true;
    }
}
