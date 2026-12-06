// HistoryJsonRead.cs
//
// WHAT: the reading half of HistoryJson ("partial class": one class in two
// files): the "dates" list and each province's "history" (format 1.5,
// step 9). The layout, the rules and the two forgiven cases are described
// at the top of HistoryJson.cs.
//
// WHY A SEPARATE FILE: reading checks many things, each with a precise
// message; apart from writing, both halves stay short.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads the "dates" and each province's "history" (see HistoryJson.cs).</summary>
internal static partial class HistoryJson
{
    /// <summary>Reads the "dates" list (absent: no date).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The timeline (wrong dates are left out; problems say why).</returns>
    public static Timeline ReadDates(JsonFieldReader top, List<string> problems)
    {
        Timeline timeline = Timeline.Empty;
        if (!top.Has(FieldNames.Dates))
        {
            return timeline;
        }

        JsonArray list = top.List(FieldNames.Dates);
        for (int i = 0; i < list.Count; i++)
        {
            string path = FieldNames.Dates + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            HistoryDate? date = ReadDate(new JsonFieldReader(node.AsObject(), path, problems), timeline, problems);
            if (date != null)
            {
                timeline = timeline.WithDate(date);
            }
        }

        return timeline;
    }

    /// <summary>Reads the "history" objects found in the provinces.</summary>
    /// <param name="book">The attributes (already read).</param>
    /// <param name="timeline">The dates (already read).</param>
    /// <param name="found">The "history" objects, in file order.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <param name="start">The changes already read (for example the provinces'), to which these are added; null for none.</param>
    /// <returns>The dated changes (wrong ones are left out; problems say why).</returns>
    public static ChangeLog ReadAll(AttributeBook book, Timeline timeline, List<FoundValues> found, List<string> problems,
        ChangeLog? start = null)
    {
        ChangeLog log = start ?? ChangeLog.Empty;
        foreach (FoundValues history in found)
        {
            foreach (KeyValuePair<string, JsonNode?> entry in history.Values)
            {
                string where = JsonFieldReader.Join(history.Path, entry.Key);
                AttributeDefinition? attribute = book.Find(entry.Key);
                if (attribute == null)
                {
                    // Forgiven (see the file header): the attribute was deleted.
                    continue;
                }

                if (entry.Value == null || entry.Value.GetValueKind() != JsonValueKind.Array)
                {
                    problems.Add(where + ": must be a list in square brackets [ ]");
                    continue;
                }

                ImmutableList<ValueChange> changes = ReadChanges(attribute, timeline, entry.Value.AsArray(), where, problems);
                log = log.WithList(attribute.Id, history.ProvinceId, changes);
            }
        }

        return log;
    }

    private static HistoryDate? ReadDate(JsonFieldReader item, Timeline timeline, List<string> problems)
    {
        int before = problems.Count;
        string id = item.Text(FieldNames.Id);
        string label = item.Text(FieldNames.Label);
        double order = item.Number(FieldNames.Order);
        if (problems.Count > before)
        {
            return null;
        }

        if (id.Length == 0 || label.Trim().Length == 0)
        {
            problems.Add(item.Path + ": the ID and the label must not be empty.");
            return null;
        }

        if (timeline.Find(id) != null)
        {
            problems.Add(item.Path + " ('" + id + "'): the ID is used twice.");
            return null;
        }

        HistoryDate? same = timeline.FindByOrder(order);
        if (same != null)
        {
            problems.Add(item.Path + " ('" + id + "'): the number " + order + " is already used by the date '" + same.Label + "'; each date needs its own number.");
            return null;
        }

        return new HistoryDate(id, label, order, item.Extras(FieldNames.KnownInDate));
    }

    // One attribute's list of changes in a province's history.
    private static ImmutableList<ValueChange> ReadChanges(AttributeDefinition attribute, Timeline timeline, JsonArray list,
        string where, List<string> problems)
    {
        ImmutableList<ValueChange> changes = ImmutableList<ValueChange>.Empty;
        HashSet<string> datesSeen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < list.Count; i++)
        {
            string path = where + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object like {\"date\": \"dt-...\", \"value\": ...}");
                continue;
            }

            JsonFieldReader change = new JsonFieldReader(node.AsObject(), path, problems);
            ValueChange? read = ReadChange(attribute, timeline, change, datesSeen, problems);
            if (read != null)
            {
                changes = changes.Add(read);
            }
        }

        return changes;
    }

    private static ValueChange? ReadChange(AttributeDefinition attribute, Timeline timeline, JsonFieldReader change,
        HashSet<string> datesSeen, List<string> problems)
    {
        int before = problems.Count;
        string dateId = change.Text(FieldNames.Date);
        if (problems.Count > before)
        {
            return null;
        }

        if (timeline.Find(dateId) == null)
        {
            problems.Add(JsonFieldReader.Join(change.Path, FieldNames.Date) + ": no date has the ID '" + dateId + "'.");
            return null;
        }

        if (!datesSeen.Add(dateId))
        {
            problems.Add(change.Path + ": a second change at the same date; keep one change per date.");
            return null;
        }

        if (!change.Has(FieldNames.Value))
        {
            problems.Add(JsonFieldReader.Join(change.Path, FieldNames.Value) + ": missing (write null for \"no value from this date on\")");
            return null;
        }

        ExtraFields extras = change.Extras(FieldNames.KnownInChange);
        JsonNode? valueNode = change.Node(FieldNames.Value);
        if (valueNode == null || NamesAMissingChoice(attribute, valueNode))
        {
            return new ValueChange(dateId, null, extras);
        }

        AttributeValue? value = ProvinceValuesJson.ReadValue(attribute, valueNode, JsonFieldReader.Join(change.Path, FieldNames.Value), problems);
        return value == null ? null : new ValueChange(dateId, value, extras);
    }

    // True for a text naming a choice (category), a group (family) or a state that
    // does not exist: forgiven, see the file header.
    private static bool NamesAMissingChoice(AttributeDefinition attribute, JsonNode node)
    {
        if (node.GetValueKind() != JsonValueKind.String)
        {
            return false;
        }

        string id = node.GetValue<string>();
        return (attribute.Kind == AttributeKind.Category && attribute.FindChoice(id) == null)
            || (attribute.Kind == AttributeKind.Groups && attribute.FindGroup(id) == null)
            || (attribute.Kind == AttributeKind.States && attribute.FindState(id) == null);
    }
}
