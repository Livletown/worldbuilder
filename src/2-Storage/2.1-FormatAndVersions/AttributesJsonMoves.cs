// AttributesJsonMoves.cs
//
// WHAT: the part of AttributesJson ("partial class") for the dated moves
// of groups (format 1.11, ParentChange in subset 1.3). Example, in a group:
//   "parentChanges": [ { "date": "dt-1204", "parent": "gr-normandy" },
//                      { "date": "dt-1450" } ]
// From 1204 on, the group lies in Normandy; from 1450 on, in no larger
// group ("parent" left out). In an overlapping family a change may also
// have "otherParents", as a group has.
//
// WHY FORGIVING: an app of format 1.10 keeps "parentChanges" untouched (an
// unknown field), even when it removes a group or a date that a change
// names. Such a change no longer means anything whole, so on reading it
// is fitted instead of refusing the map: a larger group that is gone is
// left out (the first other one takes its place), and a change at a date
// that is gone is dropped (the same rule as deleting a date in the app).

using System;
using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Dated moves of groups, part of <see cref="AttributesJson"/> (see the file header).</summary>
internal static partial class AttributesJson
{
    /// <summary>
    /// The attributes with the dated moves of groups, and the dated link
    /// changes of states (format 1.12), at dates that do not exist left
    /// out (see the file header). Called once the dates are read.
    /// </summary>
    /// <param name="attributes">The attributes as read.</param>
    /// <param name="timeline">The map's dates.</param>
    /// <returns>The attributes, fitted (the same book when nothing was dropped).</returns>
    public static AttributeBook DropMovesAtUnknownDates(AttributeBook attributes, Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(timeline);
        AttributeBook result = attributes;
        foreach (AttributeDefinition family in attributes.Attributes)
        {
            if (family.HasStateLinkChanges)
            {
                result = result.WithChangedAttribute(DropStateLinksAtUnknownDates(family, timeline));  // AttributesJsonStates.cs
            }

            if (!family.HasParentChanges)
            {
                continue;
            }

            List<ProvinceGroup> groups = new List<ProvinceGroup>();
            foreach (ProvinceGroup group in family.Groups)
            {
                List<ParentChange> kept = new List<ParentChange>(group.ParentChanges);
                kept.RemoveAll(change => timeline.Find(change.DateId) == null);
                groups.Add(kept.Count == group.ParentChanges.Count ? group : group.WithParentChanges(kept));
            }

            result = result.WithChangedAttribute(family.WithFamily(family.Levels, groups));
        }

        return result;
    }

    // Writes a group's "parentChanges", only when it has some.
    private static void WriteParentChanges(Utf8JsonWriter writer, ProvinceGroup group)
    {
        if (group.ParentChanges.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.ParentChanges);
        foreach (ParentChange change in group.ParentChanges)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Date, change.DateId);
            if (change.ParentId != null)
            {
                writer.WriteString(FieldNames.Parent, change.ParentId);
            }

            if (change.OtherParentIds.Count > 0)
            {
                WriteTextList(writer, FieldNames.OtherParents, change.OtherParentIds);
            }

            MapJsonWriter.WriteExtras(writer, change.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    // Reads a group's "parentChanges" (empty when it has none).
    private static List<ParentChange> ReadParentChanges(JsonFieldReader group, List<string> problems)
    {
        List<ParentChange> changes = new List<ParentChange>();
        if (!group.Has(FieldNames.ParentChanges))
        {
            return changes;
        }

        foreach (JsonFieldReader change in ObjectsIn(group, FieldNames.ParentChanges, problems))
        {
            string dateId = change.Text(FieldNames.Date);
            string? parent = change.Has(FieldNames.Parent) ? change.Text(FieldNames.Parent) : null;
            List<string> others = change.Has(FieldNames.OtherParents)
                ? ReadTextList(change, FieldNames.OtherParents, problems) : new List<string>();
            changes.Add(new ParentChange(dateId, parent, others, change.Extras(FieldNames.KnownInParentChange)));
        }

        return changes;
    }

    // The dated moves fitted to the family as read (see the file header):
    // larger groups that are gone or on a wrong level are left out.
    private static List<ProvinceGroup> ForgiveParentChanges(List<ProvinceGroup> groups, List<GroupLevel> levels, bool overlapping)
    {
        Dictionary<string, int> levelIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < levels.Count; i++)
        {
            levelIndex.TryAdd(levels[i].Id, i);
        }

        Dictionary<string, ProvinceGroup> byId = new Dictionary<string, ProvinceGroup>(StringComparer.Ordinal);
        foreach (ProvinceGroup group in groups)
        {
            byId.TryAdd(group.Id, group);
        }

        List<ProvinceGroup> result = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in groups)
        {
            if (group.ParentChanges.Count == 0 || !levelIndex.TryGetValue(group.LevelId, out int ownLevel))
            {
                result.Add(group);
                continue;
            }

            List<ParentChange> fitted = new List<ParentChange>();
            foreach (ParentChange change in group.ParentChanges)
            {
                List<string> fitting = new List<string>();
                List<string> named = new List<string>();
                if (change.ParentId != null)
                {
                    named.Add(change.ParentId);
                }

                if (overlapping)
                {
                    named.AddRange(change.OtherParentIds);
                }

                foreach (string parentId in named)
                {
                    bool fits = !fitting.Contains(parentId) && byId.TryGetValue(parentId, out ProvinceGroup? parent)
                        && levelIndex.TryGetValue(parent.LevelId, out int parentLevel) && parentLevel == ownLevel + 1;
                    if (fits)
                    {
                        fitting.Add(parentId);
                    }
                }

                string? main = fitting.Count > 0 ? fitting[0] : null;
                fitting.Remove(main ?? "");
                fitted.Add(change.WithParents(main, fitting));
            }

            result.Add(group.WithParentChanges(fitted));
        }

        return result;
    }
}
