// ProvinceMoverCleanUp.cs
//
// WHAT: the fourth part of ProvinceMover ("partial class"): step 6 of
// placing provinces, the clean-up. A piece of a drawn outline that no
// province uses on either side is a stray line (for example a short piece
// left between two empty slivers after fitting). It would show as a lone
// (orange) line the user never drew, so it is erased, with the junctions
// it leaves unused.
//
// WHY (bug found with a map of the project owner, after step 11): moving
// a province drawn with the "fjords" style left lone lines and tiny
// provinces. The main cause was the snap distance (see
// TransformProvincesCommand.cs); this clean-up removes the stray pieces
// that fitting against such detailed coasts can still leave.
//
// WHAT IS NEVER ERASED:
//   - borders that are not pieces of a drawn outline: AddLine also gives
//     new IDs to the pieces of existing borders it cuts (as in step 4);
//   - pieces lying on a lone line the user drew before the edit (fitting
//     pulls outlines onto lone lines too): that line must stay whole.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Step 6 of ProvinceMover (see the file header).</summary>
internal static partial class ProvinceMover
{
    // Before step 3: the lines of the borders that no province uses (lone
    // lines the user drew) near the outlines to place. The group's own
    // borders were already erased by step 2.
    private static List<List<Position>> LoneLinesNear(BorderGraph graph, ProvinceStore store, IReadOnlyList<ShapeToPlace> shapes,
        double margin)
    {
        List<BoundingBox> boxes = new List<BoundingBox>();
        foreach (ShapeToPlace shape in shapes)
        {
            boxes.Add(BoundingBox.Around(shape.Outline).Grow(margin));
        }

        List<List<Position>> lines = new List<List<Position>>();
        foreach (Border border in graph.Borders)
        {
            if (store.OwnerOf(new BorderStep(border.Id, false)) != null || store.OwnerOf(new BorderStep(border.Id, true)) != null)
            {
                continue;
            }

            List<Position> line = graph.FullLine(border);
            BoundingBox lineBox = BoundingBox.Around(line);
            foreach (BoundingBox box in boxes)
            {
                if (box.Touches(lineBox))
                {
                    lines.Add(line);
                    break;
                }
            }
        }

        return lines;
    }

    // Step 6 (see the file header). Returns the report with the erased
    // pieces taken out of the added borders and junctions.
    private static ProvinceChanges EraseUnusedNewBorders(BorderGraph graph, ProvinceStore store, ProvinceChanges changes,
        List<List<Position>> outlines, List<List<Position>> loneLines, double snapDistance)
    {
        List<BoundingBox> boxes = BoxesAround(outlines, snapDistance);
        List<string> keptBorders = new List<string>();
        List<string> erasedPoints = new List<string>();
        foreach (string borderId in changes.Borders.AddedBorderIds)
        {
            List<Position> line = graph.FullLine(graph.GetBorder(borderId));
            bool used = store.OwnerOf(new BorderStep(borderId, false)) != null
                || store.OwnerOf(new BorderStep(borderId, true)) != null;
            bool stray = !used
                && OnOneOutline(line, outlines, boxes, snapDistance)
                && !IsOnLines(loneLines, MiddleOfLongestSegment(line), snapDistance);
            if (stray)
            {
                RemoveBorderAndLonePoints(graph, borderId, erasedPoints);
            }
            else
            {
                keptBorders.Add(borderId);
            }
        }

        // Nothing erased: the report stays as it was.
        if (keptBorders.Count == changes.Borders.AddedBorderIds.Count)
        {
            return changes;
        }

        // A border or junction added and erased again in the same edit is
        // not reported at all (as in JoinReports): it never existed for
        // anyone outside this edit.
        List<string> keptPoints = new List<string>();
        foreach (string pointId in changes.Borders.AddedPointIds)
        {
            if (graph.HasPoint(pointId))
            {
                keptPoints.Add(pointId);
            }
        }

        HashSet<string> addedPoints = new HashSet<string>(changes.Borders.AddedPointIds, StringComparer.Ordinal);
        List<string> removedPoints = new List<string>(changes.RemovedPointIds);
        foreach (string pointId in erasedPoints)
        {
            if (!addedPoints.Contains(pointId))
            {
                removedPoints.Add(pointId);
            }
        }

        AddLineResult borders = new AddLineResult(keptBorders, changes.Borders.ChangedBorderIds,
            changes.Borders.RemovedBorderIds, keptPoints);
        return new ProvinceChanges(changes.AddedProvinceIds, changes.ChangedProvinceIds, changes.RemovedProvinceIds,
            borders, removedPoints);
    }

    // True when the position lies within the tolerance of one of the lines.
    private static bool IsOnLines(List<List<Position>> lines, Position where, double tolerance)
    {
        foreach (List<Position> line in lines)
        {
            if (OutlineFitter.DistanceToOutline(line, where) <= tolerance)
            {
                return true;
            }
        }

        return false;
    }
}
