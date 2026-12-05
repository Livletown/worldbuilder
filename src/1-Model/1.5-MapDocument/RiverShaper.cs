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
//     Borders that already lay along the river (drawn by the user, for
//     example with the magnet) are remembered (ShapeRecord.cs).
//   - off: every border lying exactly along the river is erased, except
//     those remembered; the provinces on both sides join again
//     (BorderEraser.cs in 1.1). This also works after the map was opened
//     again (then nothing is remembered, and every border along it goes).
//   "Exactly along" uses a tiny distance worked out from the river's own
//   length (SplitTolerance), never from the zoom, so switching Split off
//   finds the same borders at any zoom.
// CHANNEL (the river carves water):
//   - on: the outline of the channel (ChannelOutline.cs in 1.1: since
//     step 10b an angular fjord, a few straight pieces along the river,
//     full width at an end in water, tapering to a sharp tip at an end on
//     land) is added
//     like a closed drawn line; the pieces of land inside it are removed
//     (their area becomes water); the borders left with water on both sides
//     (the old coast across the fjord's mouth, the outline's parts at sea,
//     borders between removed pieces) are erased. The whole carving is
//     recorded (an "inner recording") and kept by the river.
//   - off: the record is put back, which gives back exactly the land that
//     was there (same provinces, names and values). This is refused when
//     the shapes around the channel were edited since, when something was
//     drawn in its water since, or when there is no record (the map was
//     opened again since): Undo, or the pen and the eraser, still work then.
// In both cases only lone lines made by the river itself are erased; lone
// lines the user drew earlier stay.
//
// The split is in a second part of this class, RiverShaperSplit.cs.
//
// WHY THESE RULES: the project owner's choice (5 December 2026): a water channel for
// fjords, and the user decides per river. Recording the carving is the
// only way to give back exactly the land it removed.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Changes province shapes for a river, and takes the change back (see the file header).</summary>
internal static partial class RiverShaper
{
    /// <summary>Changes the shapes as the river's effects say (nothing when it shapes nothing).</summary>
    /// <param name="map">The map (changed).</param>
    /// <param name="river">The river, with its new effects.</param>
    /// <param name="snapDistance">The pen's snap distance, in map units, above 0.</param>
    /// <param name="shaped">The river as it is now, with what it remembers (and, for a split, its snapped ends).</param>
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
    /// <returns>Null when done (or nothing to take back); otherwise why not, in plain words.</returns>
    public static string? Unshape(ProvinceMap map, River river)
    {
        if (river.Effects.Shaping == RiverShaping.Split)
        {
            return Unsplit(map, river);
        }

        if (river.Effects.Shaping == RiverShaping.Channel)
        {
            return Fill(map, river);
        }

        return null;
    }

    private static string? Carve(ProvinceMap map, River river, double snapDistance, out River shaped)
    {
        shaped = river.WithEffects(river.Effects, null);
        double width = river.Effects.ChannelWidth;
        if (river.Line[0] == river.Line[river.Line.Count - 1])
        {
            // A river that ends where it starts has no mouth and no tip:
            // its two banks would always cross (step 10b review).
            return "a closed river cannot carve a water channel.";
        }

        // An end on land narrows to a point (the inner end of a fjord); an
        // end in water stays full width (its mouth, open to the sea). The
        // test is made a little way along the river, not on the end itself,
        // which may lie exactly on a coast.
        bool startOnLand = map.FindProvinceAt(NearEnd(river.Line, true, width)) != null;
        bool endOnLand = map.FindProvinceAt(NearEnd(river.Line, false, width)) != null;
        List<Position> outline = ChannelOutline.Make(river.Line, width, startOnLand, endOnLand);
        if (outline.Count == 0)
        {
            return "the river is too short for a water channel.";
        }

        // Like DrawLineCommand: the channel's outline is added with a much
        // smaller snap distance than the pen's (FineSnap), so its details are not glued together.
        double fineSnap = FineSnap.From(snapDistance);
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
            ElementStates after = map.CurrentStatesOf(before);
            List<string> untouched = BordersInside(map, outline, after);
            shaped = river.WithEffects(river.Effects, ShapeRecord.ForChannel(before, after, outline, untouched));
        }

        return refusal;
    }

    private static string? Fill(ProvinceMap map, River river)
    {
        ShapeRecord? record = river.ShapingRecord;
        if (record == null || record.Before == null || record.After == null || record.ChannelArea == null)
        {
            return "this channel was carved before the map was last opened, so its land cannot be given back automatically. "
                + "Use the pen to draw the land again.";
        }

        foreach (string borderId in BordersInside(map, record.ChannelArea, record.After))
        {
            if (!record.UntouchedInside.Contains(borderId))
            {
                return "Something was drawn in the channel's water since. "
                    + "The channel's land cannot be given back automatically: use Undo, or the pen and the eraser.";
            }
        }

        string? refusal = map.PutBackIfUnchanged(record.Before, record.After);
        if (refusal != null)
        {
            return refusal + " The channel's land cannot be given back automatically: use Undo, or the pen and the eraser.";
        }

        return null;
    }

    private static string? CarveRecorded(ProvinceMap map, List<Position> outline, double fineSnap)
    {
        HashSet<string> loneBefore = new HashSet<string>(map.FindLoneBorderIds(), StringComparer.Ordinal);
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

        // 2. NEW lone borders (water on both sides) inside the channel or on
        //    its outline are erased. Lone lines the user drew before stay.
        List<string> wet = new List<string>();
        foreach (string borderId in map.FindLoneBorderIds())
        {
            if (loneBefore.Contains(borderId))
            {
                continue;
            }

            // The middle of the border's middle piece (a line has at least 2 positions).
            List<Position> line = map.FullLine(map.GetBorder(borderId));
            int half = line.Count / 2;
            Position middle = SegmentMath.PointAt(line[half - 1], line[half], 0.5);
            if (PolygonMath.Contains(channel, middle) || SegmentMath.DistanceToLine(middle, outline) <= fineSnap)
            {
                wet.Add(borderId);
            }
        }

        return wet.Count > 0 ? map.EraseBorders(wet).RefusalReason : null;
    }

    // A position a little way along the river from one of its ends.
    private static Position NearEnd(IReadOnlyList<Position> line, bool atStart, double width)
    {
        Position end = atStart ? line[0] : line[line.Count - 1];
        Position next = atStart ? line[1] : line[line.Count - 2];
        double pieceLength = SegmentMath.Distance(end, next);
        if (pieceLength <= 0)
        {
            return end;
        }

        double t = Math.Min(0.5, width * 0.01 / pieceLength);
        return SegmentMath.PointAt(end, next, t);
    }

    // The borders not named in "recorded" with a position inside the area.
    private static List<string> BordersInside(ProvinceMap map, IReadOnlyList<Position> area, ElementStates recorded)
    {
        List<IReadOnlyList<Position>> outlines = new List<IReadOnlyList<Position>> { area };
        BoundingBox box = BoundingBox.Around(area);
        List<string> found = new List<string>();
        foreach (Border border in map.Borders)
        {
            if (recorded.Borders.ContainsKey(border.Id))
            {
                continue;
            }

            foreach (Position position in map.FullLine(border))
            {
                if (box.Contains(position) && PolygonMath.Contains(outlines, position))
                {
                    found.Add(border.Id);
                    break;
                }
            }
        }

        return found;
    }
}
