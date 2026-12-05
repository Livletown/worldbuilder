// AttributeInheritance.cs
//
// WHAT: after a map command, gives each NEW province the attribute values
// of the province it was cut from. Example: a "Breton" province is cut in
// two by a line; the piece that gets a new ID is Breton too.
//
// WHY: users often draw a large area, set its culture, then cut it into
// smaller provinces. Without this, every new piece would lose its values.
// Which piece keeps the old ID is decided by the geometry (subset 1.1,
// PieceRanking.cs); this file only takes care of the other pieces.
//
// HOW (all with the "before" record the editor makes for undo):
//   1. A new province is one that did not exist before the command.
//   2. Take one position well inside it (PolygonMath.InnerPosition).
//   3. Rebuild the outlines of every province the command touched, as they
//      were BEFORE it (old borders from the record; borders the command did
//      not touch are the same as now).
//   4. The old province whose outlines hold that position is the one the
//      new piece came from: its values are copied, with its whole history
//      (step 9: its dated values too).
// A new piece drawn in empty space lies in no old province and gets no
// values. Merging (no new province) keeps the kept province's values only.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Copies values to provinces cut from others (see the file header).</summary>
internal static class AttributeInheritance
{
    /// <summary>Gives new provinces the values of the provinces they were cut from.</summary>
    /// <param name="book">The values (with their history) before the command.</param>
    /// <param name="before">The touched elements before the command.</param>
    /// <param name="after">The same elements after it.</param>
    /// <param name="map">The map after the command.</param>
    /// <returns>The new book, or the same book when no value was copied.</returns>
    public static TimedAttributes CopyToNewPieces(TimedAttributes book, ElementStates before, ElementStates after, ProvinceMap map)
    {
        if (book.Starting.Attributes.Count == 0)
        {
            return book;
        }

        List<Province> oldProvinces = new List<Province>();
        foreach (KeyValuePair<string, Province?> entry in before.Provinces)
        {
            if (entry.Value != null)
            {
                oldProvinces.Add(entry.Value);
            }
        }

        TimedAttributes result = book;
        foreach (KeyValuePair<string, Province?> entry in after.Provinces)
        {
            bool isNew = entry.Value != null && before.Provinces[entry.Key] == null;
            if (!isNew)
            {
                continue;
            }

            List<IReadOnlyList<Position>> outlines = Outlines(entry.Value!, borderId => map.FullLine(map.GetBorder(borderId)));
            Position? inside = PolygonMath.InnerPosition(outlines);
            if (inside == null)
            {
                continue;
            }

            Province? source = FindOldProvinceAt(oldProvinces, inside.Value, before, map);
            if (source != null)
            {
                result = result.WithProvinceCopied(source.Id, entry.Key);
            }
        }

        return result;
    }

    /// <summary>
    /// Gives new provinces the values a command asked for (ICopiesValues,
    /// step 10c: pasted copies, pieces of a moved province), with their
    /// whole history. Asked copies win over the copies made by position.
    /// </summary>
    /// <param name="book">The values (with their history) so far.</param>
    /// <param name="command">The command just applied, map or feature command (null or not ICopiesValues: nothing asked).</param>
    /// <param name="map">The map after the command.</param>
    /// <returns>The new book, or the same book when nothing was copied.</returns>
    public static TimedAttributes CopyAsked(TimedAttributes book, object? command, ProvinceMap map)
    {
        if (command is not ICopiesValues copier || book.Starting.Attributes.Count == 0)
        {
            return book;
        }

        // Sorted by the new ID, so the result never depends on a dictionary's order.
        List<string> newIds = new List<string>(copier.ValuesFrom.Keys);
        newIds.Sort(string.CompareOrdinal);
        TimedAttributes result = book;
        foreach (string newId in newIds)
        {
            if (map.HasProvince(newId))
            {
                result = result.WithProvinceCopied(copier.ValuesFrom[newId], newId);
            }
        }

        return result;
    }

    private static Province? FindOldProvinceAt(List<Province> oldProvinces, Position where, ElementStates before, ProvinceMap map)
    {
        foreach (Province old in oldProvinces)
        {
            List<IReadOnlyList<Position>> outlines = Outlines(old, borderId => OldFullLine(borderId, before, map));
            if (PolygonMath.Contains(outlines, where))
            {
                return old;
            }
        }

        return null;
    }

    // A border's whole line as it was before the command: from the record
    // if the command touched it, otherwise as it is now (unchanged).
    private static List<Position> OldFullLine(string borderId, ElementStates before, ProvinceMap map)
    {
        Border border = before.Borders.TryGetValue(borderId, out Border? recorded) && recorded != null
            ? recorded
            : map.GetBorder(borderId);
        List<Position> line = new List<Position>();
        line.Add(OldPosition(border.StartPointId, before, map));
        line.AddRange(border.InnerLine);
        line.Add(OldPosition(border.EndPointId, before, map));
        return line;
    }

    private static Position OldPosition(string pointId, ElementStates before, ProvinceMap map)
    {
        if (before.Points.TryGetValue(pointId, out MapPoint? recorded) && recorded != null)
        {
            return recorded.Position;
        }

        return map.GetPoint(pointId).Position;
    }

    // A province's rings as closed outlines, each junction once.
    private static List<IReadOnlyList<Position>> Outlines(Province province, Func<string, List<Position>> fullLineOf)
    {
        List<IReadOnlyList<Position>> outlines = new List<IReadOnlyList<Position>>();
        foreach (ProvinceRing ring in province.Rings)
        {
            List<Position> outline = new List<Position>();
            foreach (BorderStep step in ring.Steps)
            {
                List<Position> line = fullLineOf(step.BorderId);
                if (step.Reversed)
                {
                    line.Reverse();
                }

                // The last position is the next step's first one.
                line.RemoveAt(line.Count - 1);
                outline.AddRange(line);
            }

            outlines.Add(outline);
        }

        return outlines;
    }
}
