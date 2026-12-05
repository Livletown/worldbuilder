// RiverShaper.cs
//
// WHAT: changes province shapes for a river, and takes the change back
// (step 7b). Used by the river commands (RiverCommands.cs).
//
// SPLIT (the river is a border):
//   - on: the river's line is added like a drawn line: it cuts the
//     provinces it crosses. Its ends first snap to the map (a coast, a
//     border), as the pen's lines do, and the river keeps those snapped ends.
//     Its parts out at sea cut nothing and are erased again (no lone lines).
//   - off: every border lying exactly along the river is erased; the
//     provinces on both sides join again (BorderEraser.cs in 1.1). This
//     works at any time, even after the map was saved and opened again.
// CHANNEL (the river carves water):
//   - on: the outline of the channel (ChannelOutline.cs in 1.1: pointed
//     at an end on land, full width at an end in water) is added
//     like a closed drawn line; the pieces of land inside it are removed
//     (their area becomes water); the borders left with water on both sides
//     (the old coast across the fjord's mouth, the outline's parts at sea,
//     borders between removed pieces) are erased. The whole carving is
//     recorded (an "inner recording") and kept by the river.
//   - off: the record is put back, which gives back exactly the land that
//     was there (same provinces, names and values). This is refused when
//     the shapes around the channel were edited since, or when there is
//     no record (the map was opened again since): Undo, or the pen and the
//     eraser, still work then.
//
// WHY THESE RULES: Alban's choice (5 December 2026): a water channel for
// fjords, and the user decides per river. Recording the carving is the
// only way to give back exactly the land it removed.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Model.MapDocument;

/// <summary>Changes province shapes for a river, and takes the change back (see the file header).</summary>
internal static class RiverShaper
{
    // Like DrawLineCommand: the line's own fine details are added with a
    // much smaller snap distance than the pen's, so they are not glued together.
    private const double FineSnapDivisor = 100;

    /// <summary>Changes the shapes as the river's effects say (nothing when it shapes nothing).</summary>
    /// <param name="map">The map (changed).</param>
    /// <param name="river">The river, with its new effects.</param>
    /// <param name="snapDistance">The pen's snap distance, in map units, above 0.</param>
    /// <param name="shaped">The river as it is now: with snapped ends (split) or with the channel's record (channel).</param>
    /// <returns>Null when done; otherwise why not, in plain words.</returns>
    public static string? Shape(ProvinceMap map, River river, double snapDistance, out River shaped)
    {
        shaped = river.WithEffects(river.Effects, null);
        if (river.Effects.Shaping == RiverShaping.Split)
        {
            return Split(map, river, snapDistance, out shaped);
        }

        if (river.Effects.Shaping == RiverShaping.Channel)
        {
            return Carve(map, river, snapDistance, out shaped);
        }

        return null;
    }

    /// <summary>Takes back the shape change of the river's CURRENT effects.</summary>
    /// <param name="map">The map (changed).</param>
    /// <param name="river">The river, with the effects it has now.</param>
    /// <param name="snapDistance">The pen's snap distance, in map units, above 0.</param>
    /// <returns>Null when done (or nothing to take back); otherwise why not, in plain words.</returns>
    public static string? Unshape(ProvinceMap map, River river, double snapDistance)
    {
        if (river.Effects.Shaping == RiverShaping.Split)
        {
            List<string> along = BordersAlong(map, river.Line, snapDistance / FineSnapDivisor);
            if (along.Count > 0)
            {
                return map.EraseBorders(along).RefusalReason;
            }

            return null;
        }

        if (river.Effects.Shaping == RiverShaping.Channel)
        {
            if (river.ChannelRecord == null)
            {
                return "this channel was carved before the map was last opened, so its land cannot be given back automatically. "
                    + "Use the pen to draw the land again.";
            }

            string? refusal = map.PutBackIfUnchanged(river.ChannelRecord.Before, river.ChannelRecord.After);
            if (refusal != null)
            {
                return refusal + " The channel's land cannot be given back automatically: use Undo, or the pen and the eraser.";
            }
        }

        return null;
    }

    private static string? Split(ProvinceMap map, River river, double snapDistance, out River shaped)
    {
        List<Position> line = new List<Position>(river.Line);
        bool closed = line[0] == line[line.Count - 1];
        line[0] = map.FindSnapTarget(line[0], snapDistance).Where;
        line[line.Count - 1] = closed ? line[0] : map.FindSnapTarget(line[line.Count - 1], snapDistance).Where;
        shaped = new River(river.Id, river.Name, line, river.Recipe, river.Effects, river.Extras, null);
        ProvinceChanges changes = map.AddLine(line, snapDistance / FineSnapDivisor);
        if (changes.WasRefused)
        {
            return changes.RefusalReason;
        }

        // The parts of the river out at sea cut nothing: they are lone lines
        // (no province on either side) and are erased again.
        HashSet<string> lone = new HashSet<string>(map.FindLoneBorderIds(), StringComparer.Ordinal);
        List<string> atSea = new List<string>();
        foreach (string borderId in BordersAlong(map, line, snapDistance / FineSnapDivisor))
        {
            if (lone.Contains(borderId))
            {
                atSea.Add(borderId);
            }
        }

        if (atSea.Count > 0)
        {
            return map.EraseBorders(atSea).RefusalReason;
        }

        return null;
    }

    private static string? Carve(ProvinceMap map, River river, double snapDistance, out River shaped)
    {
        shaped = river.WithEffects(river.Effects, null);
        // An end on land narrows to a point (the inner end of a fjord); an
        // end in water stays full width (its mouth, open to the sea).
        bool startOnLand = map.FindProvinceAt(river.Line[0]) != null;
        bool endOnLand = map.FindProvinceAt(river.Line[river.Line.Count - 1]) != null;
        List<Position> outline = ChannelOutline.Make(river.Line, river.Effects.ChannelWidth, startOnLand, endOnLand);
        if (outline.Count == 0)
        {
            return "the river is too short for a water channel.";
        }

        double fineSnap = snapDistance / FineSnapDivisor;
        if (CrossingFinder.FindSelfCrossings(outline, 2 * fineSnap).Count > 0)
        {
            return "the channel is too wide for this river's bends. Choose a smaller width.";
        }

        map.StartInnerRecording();
        string? refusal;
        try
        {
            refusal = CarveRecorded(map, outline, fineSnap);
        }
        finally
        {
            // Always ended, also on an error, so the command's own recording
            // goes on (MapEditor then puts everything back).
            ElementStates before = map.StopInnerRecording();
            shaped = river.WithEffects(river.Effects, new ShapeRecord(before, map.CurrentStatesOf(before)));
        }

        return refusal;
    }

    private static string? CarveRecorded(ProvinceMap map, List<Position> outline, double fineSnap)
    {
        ProvinceChanges added = map.AddLine(outline, fineSnap);
        if (added.WasRefused)
        {
            return added.RefusalReason;
        }

        List<IReadOnlyList<Position>> channel = new List<IReadOnlyList<Position>> { outline };

        // 1. Land pieces inside the channel become water. Only provinces the
        //    outline cut or made can be inside it (an island lying wholly in
        //    the channel, untouched, stays: fjords have islands too).
        List<string> candidates = new List<string>(added.AddedProvinceIds);
        candidates.AddRange(added.ChangedProvinceIds);
        foreach (string provinceId in candidates)
        {
            if (!map.HasProvince(provinceId))
            {
                continue;
            }

            Position? inside = PolygonMath.InnerPosition(map.OutlinesOf(provinceId));
            if (inside != null && PolygonMath.Contains(channel, inside.Value))
            {
                map.RemoveProvince(provinceId);
            }
        }

        // 2. Borders with water on both sides, inside the channel or on its
        //    outline, are erased.
        List<string> wet = new List<string>();
        foreach (string borderId in map.FindLoneBorderIds())
        {
            List<Position> line = map.FullLine(map.GetBorder(borderId));
            // The middle of the border's middle piece (a line has at least 2 positions).
            int half = line.Count / 2;
            Position middle = SegmentMath.PointAt(line[half - 1], line[half], 0.5);
            if (PolygonMath.Contains(channel, middle) || SegmentMath.DistanceToLine(middle, outline) <= fineSnap)
            {
                wet.Add(borderId);
            }
        }

        if (wet.Count > 0)
        {
            return map.EraseBorders(wet).RefusalReason;
        }

        return null;
    }

    // The borders lying exactly along a line: all their positions, and the
    // middles of their pieces, within "tolerance" of it.
    private static List<string> BordersAlong(ProvinceMap map, IReadOnlyList<Position> line, double tolerance)
    {
        List<string> found = new List<string>();
        foreach (Border border in map.Borders)
        {
            List<Position> positions = map.FullLine(border);
            // Most borders are far away: their first position already says so.
            if (SegmentMath.DistanceToLine(positions[0], line) > tolerance)
            {
                continue;
            }

            bool along = true;
            for (int i = 1; i < positions.Count && along; i++)
            {
                Position middle = SegmentMath.PointAt(positions[i - 1], positions[i], 0.5);
                along = SegmentMath.DistanceToLine(positions[i], line) <= tolerance
                    && SegmentMath.DistanceToLine(middle, line) <= tolerance;
            }

            if (along)
            {
                found.Add(border.Id);
            }
        }

        return found;
    }
}
