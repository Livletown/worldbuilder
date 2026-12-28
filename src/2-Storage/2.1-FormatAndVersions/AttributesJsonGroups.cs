// AttributesJsonGroups.cs
//
// WHAT: the part of AttributesJson ("partial class": one class written in
// several files) for group families (format 1.3, step 7 part B), plus the
// check that an attribute holds only the fields of its own kind. Example:
//   { "id": "at-5", "name": "Geography", "kind": "groups",
//     "levels": [ { "id": "lv-1", "name": "Area" }, { "id": "lv-2", "name": "Region" } ],
//     "groups": [ { "id": "gr-1", "name": "Léon", "colour": "#c62828", "level": "lv-1", "parent": "gr-2" },
//                 { "id": "gr-2", "name": "Brittany", "colour": "#1565c0", "level": "lv-2" } ] }
// Levels go from the smallest to the largest. "parent" is left out when a
// group lies in no larger group. A province's value is the ID of its own
// (smallest) group: "values": { "at-5": "gr-1" }.
//
// WHY OLDER APPS STAY SAFE: an app that reads format 1.2 does not know the
// kind "groups", so it keeps the whole attribute and its values raw and
// writes them back unchanged (AttributesJson.cs, "NEWER APPS").

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Group family part of <see cref="AttributesJson"/> (see the file header).</summary>
internal static partial class AttributesJson
{
    private static void WriteFamily(Utf8JsonWriter writer, AttributeDefinition family)
    {
        if (family.GroupsMayOverlap)
        {
            writer.WriteBoolean(FieldNames.Overlapping, true);  // 1.11, written only when on
        }

        writer.WriteStartArray(FieldNames.Levels);
        foreach (GroupLevel level in family.Levels)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, level.Id);
            writer.WriteString(FieldNames.Name, level.Name);
            MapJsonWriter.WriteExtras(writer, level.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteStartArray(FieldNames.Groups);
        foreach (ProvinceGroup group in family.Groups)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, group.Id);
            writer.WriteString(FieldNames.Name, group.Name);
            writer.WriteString(FieldNames.Colour, group.Colour.ToHex());
            writer.WriteString(FieldNames.Level, group.LevelId);
            if (group.ParentId != null)
            {
                writer.WriteString(FieldNames.Parent, group.ParentId);
            }

            // Written only when set (1.9), so files without stars stay as before.
            if (group.Favourite)
            {
                writer.WriteBoolean(FieldNames.Favourite, true);
            }

            if (group.LastUsed > 0)
            {
                writer.WriteNumber(FieldNames.LastUsed, group.LastUsed);
            }

            // 1.11, each written only when set.
            if (group.OtherParentIds.Count > 0)
            {
                WriteTextList(writer, FieldNames.OtherParents, group.OtherParentIds);
            }

            WriteLabels(writer, group.Tags, group.Hidden);
            WriteParentChanges(writer, group);  // AttributesJsonMoves.cs
            MapJsonWriter.WriteExtras(writer, group.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    // A group family: its levels and groups; null (with problems) when they break a rule.
    private static AttributeDefinition? ReadFamily(JsonFieldReader item, string id, string name, ExtraFields extras, List<string> problems)
    {
        int problemsBefore = problems.Count;
        List<GroupLevel> levels = new List<GroupLevel>();
        foreach (JsonFieldReader level in ObjectsIn(item, FieldNames.Levels, problems))
        {
            levels.Add(new GroupLevel(level.Text(FieldNames.Id), level.Text(FieldNames.Name), level.Extras(FieldNames.KnownInLevel)));
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        foreach (JsonFieldReader group in ObjectsIn(item, FieldNames.Groups, problems))
        {
            string groupId = group.Text(FieldNames.Id);
            string groupName = group.Text(FieldNames.Name);
            MapColour colour = ReadColour(group, FieldNames.Colour, problems);
            string level = group.Text(FieldNames.Level);
            string? parent = group.Has(FieldNames.Parent) ? group.Text(FieldNames.Parent) : null;
            bool favourite = group.Has(FieldNames.Favourite) && group.TrueOrFalse(FieldNames.Favourite);
            int lastUsed = group.Has(FieldNames.LastUsed) ? group.WholeNumber(FieldNames.LastUsed) : 0;
            List<string> others = group.Has(FieldNames.OtherParents) ? ReadTextList(group, FieldNames.OtherParents, problems) : new List<string>();
            List<string> tags = group.Has(FieldNames.Tags) ? ReadTextList(group, FieldNames.Tags, problems) : new List<string>();
            bool hidden = group.Has(FieldNames.Hidden) && group.TrueOrFalse(FieldNames.Hidden);
            List<ParentChange> moves = ReadParentChanges(group, problems);  // AttributesJsonMoves.cs
            if (lastUsed < 0)
            {
                problems.Add(JsonFieldReader.Join(group.Path, FieldNames.LastUsed) + ": must be 0 or more.");
            }

            groups.Add(new ProvinceGroup(groupId, groupName, colour, level, parent, group.Extras(FieldNames.KnownInGroup), favourite, lastUsed,
                others, tags, hidden, moves));
        }

        bool overlapping = item.Has(FieldNames.Overlapping) && item.TrueOrFalse(FieldNames.Overlapping);
        if (problems.Count > problemsBefore)
        {
            return null;
        }

        try
        {
            return AttributeDefinition.MakeGroups(id, name, levels, ForgiveParentChanges(ForgiveOtherParents(groups, levels, overlapping), levels, overlapping), extras, overlapping);
        }
        catch (ArgumentException broken)
        {
            // The nesting rules (AttributeDefinitionGroups.cs): a missing
            // level, a parent not on the level just above, a repeated ID...
            problems.Add(item.Path + ": " + broken.Message);
            return null;
        }
    }

    // An app of format 1.10 keeps "otherParents" untouched (an unknown
    // field), even when it removes one of those groups or moves a group to
    // another level. Such links no longer mean anything: they are dropped
    // on reading instead of refusing the whole map (as for city values in
    // 1.7). A family without the switch keeps its links, and is refused
    // by the family rules, as a hand-made mistake.
    private static List<ProvinceGroup> ForgiveOtherParents(List<ProvinceGroup> groups, List<GroupLevel> levels, bool overlapping)
    {
        if (!overlapping)
        {
            return groups;
        }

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
            List<string> kept = new List<string>();
            foreach (string otherId in group.OtherParentIds)
            {
                bool fits = group.ParentId != null && otherId != group.ParentId && !kept.Contains(otherId)
                    && byId.TryGetValue(otherId, out ProvinceGroup? other)
                    && levelIndex.TryGetValue(other.LevelId, out int otherLevel) && levelIndex.TryGetValue(group.LevelId, out int ownLevel)
                    && otherLevel == ownLevel + 1;
                if (fits)
                {
                    kept.Add(otherId);
                }
            }

            result.Add(kept.Count == group.OtherParentIds.Count ? group : group.WithOtherParents(kept));
        }

        return result;
    }

    // Writes "tags" and "hidden" (format 1.11), each only when set.
    private static void WriteLabels(Utf8JsonWriter writer, IReadOnlyList<string> tags, bool hidden)
    {
        if (tags.Count > 0)
        {
            WriteTextList(writer, FieldNames.Tags, tags);
        }

        if (hidden)
        {
            writer.WriteBoolean(FieldNames.Hidden, true);
        }
    }

    internal static void WriteTextList(Utf8JsonWriter writer, string name, IReadOnlyList<string> texts)
    {
        writer.WriteStartArray(name);
        foreach (string text in texts)
        {
            writer.WriteStringValue(text);
        }

        writer.WriteEndArray();
    }

    // A list of texts, such as ["draft", "coast"]; anything else in it is a problem.
    internal static List<string> ReadTextList(JsonFieldReader item, string name, List<string> problems)
    {
        List<string> texts = new List<string>();
        JsonArray list = item.List(name);
        for (int i = 0; i < list.Count; i++)
        {
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.String)
            {
                problems.Add(JsonFieldReader.Join(item.Path, name) + "[" + i + "]: must be a text in quotes");
                continue;
            }

            texts.Add(node.GetValue<string>());
        }

        return texts;
    }

    // The objects of a list field, each with its own reader; anything else in the list is a problem.
    private static List<JsonFieldReader> ObjectsIn(JsonFieldReader item, string listName, List<string> problems)
    {
        List<JsonFieldReader> objects = new List<JsonFieldReader>();
        JsonArray list = item.List(listName);
        for (int i = 0; i < list.Count; i++)
        {
            string path = JsonFieldReader.Join(item.Path, listName) + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            objects.Add(new JsonFieldReader(node.AsObject(), path, problems));
        }

        return objects;
    }

    // Known fields that belong to another kind are refused (they would
    // otherwise be lost silently: they are "known", so not kept as extras).
    private static void RefuseFieldsOfOtherKinds(JsonFieldReader item, string kind, List<string> problems)
    {
        List<string> allowed = new List<string> { FieldNames.Id, FieldNames.Name, FieldNames.Kind };
        if (kind == FieldNames.KindCategory)
        {
            allowed.Add(FieldNames.Choices);
        }
        else if (kind == FieldNames.KindNumber)
        {
            allowed.AddRange(new[] { FieldNames.Low, FieldNames.High, FieldNames.LowColour, FieldNames.HighColour });
        }
        else if (kind == FieldNames.KindYesNo)
        {
            allowed.AddRange(new[] { FieldNames.YesColour, FieldNames.NoColour });
        }
        else if (kind == FieldNames.KindGroups)
        {
            allowed.AddRange(new[] { FieldNames.Levels, FieldNames.Groups, FieldNames.Overlapping });
        }
        else if (kind == FieldNames.KindStates)
        {
            allowed.AddRange(new[] { FieldNames.LinkKinds, FieldNames.States });
        }

        // Every kind may carry tags and be hidden (format 1.11).
        allowed.AddRange(new[] { FieldNames.Tags, FieldNames.Hidden });

        foreach (string known in FieldNames.KnownInAttribute)
        {
            if (!allowed.Contains(known) && item.Has(known))
            {
                problems.Add(JsonFieldReader.Join(item.Path, known) + ": not allowed in a \"" + kind + "\" attribute.");
            }
        }
    }
}
