// HistoryJson.cs
//
// WHAT: reads and writes the history of a map (format 1.5, step 9):
//   - the optional "dates" list at the top of the file:
//       "dates": [ { "id": "dt-...", "label": "Year 1066", "order": 1066 } ]
//   - the optional "history" of each province: for each attribute, the
//     changes "from this date on, this value" (null: no value from then on):
//       "history": { "at-owner": [ { "date": "dt-1066", "value": "ch-ash" },
//                                  { "date": "dt-1204", "value": null } ] }
// A value is written exactly as in the province's "values" (ProvinceValuesJson).
//
// WHY THE HISTORY SITS INSIDE EACH PROVINCE: like "values", reading a
// province in the file then shows its whole story in one place. Dates are
// written sorted by number, and each province's changes by date, so the
// text reads like a chronicle and the same map always gives the same text.
//
// RULES CHECKED WHILE READING (each broken rule is a precise problem):
// unique date IDs and numbers, labels not empty, every change names an
// existing date, one change per date per attribute, values of the right
// type. A change holds only "date" and "value".
//
// TWO THINGS ARE FORGIVEN, ON PURPOSE: an app of format 1.4 or older keeps
// "history" as an unknown field without understanding it. If such an app
// deletes an attribute, or a choice or group, the history may still name
// it. Refusing the whole file then would lock its owner out of the map, so:
//   - the history of an attribute that no longer exists is left out;
//   - a dated value naming a choice or group that no longer exists becomes
//     "no value from this date on" (the rule used when a choice is removed
//     in this app, AttributeBook.Refitted).

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;

using FantasyMap.Model.Attributes;
using FantasyMap.Model.Time;

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>Reads and writes the "dates" and each province's "history" (see the file header).</summary>
internal static class HistoryJson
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
    /// <returns>The dated changes (wrong ones are left out; problems say why).</returns>
    public static ChangeLog ReadAll(AttributeBook book, Timeline timeline, List<FoundValues> found, List<string> problems)
    {
        ChangeLog log = ChangeLog.Empty;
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

    /// <summary>Writes the "dates" list, sorted by number (nothing when there is no date).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="timeline">The dates.</param>
    public static void WriteDates(Utf8JsonWriter writer, Timeline timeline)
    {
        if (timeline.Dates.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Dates);
        foreach (HistoryDate date in timeline.Dates)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, date.Id);
            writer.WriteString(FieldNames.Label, date.Label);
            writer.WriteNumber(FieldNames.Order, date.Order);
            MapJsonWriter.WriteExtras(writer, date.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>Writes a province's "history", in the attributes' order, each list sorted by date (nothing when it has none).</summary>
    /// <param name="writer">The JSON writer, inside the province's object.</param>
    /// <param name="history">The attributes with their history.</param>
    /// <param name="provinceId">The province's ID.</param>
    public static void WriteProvince(Utf8JsonWriter writer, TimedAttributes history, string provinceId)
    {
        bool started = false;
        foreach (AttributeDefinition attribute in history.Starting.Attributes)
        {
            List<KeyValuePair<HistoryDate, ValueChange>> changes = history.SortedChanges(attribute.Id, provinceId);
            if (changes.Count == 0)
            {
                continue;
            }

            if (!started)
            {
                writer.WriteStartObject(FieldNames.History);
                started = true;
            }

            writer.WriteStartArray(attribute.Id);
            foreach (KeyValuePair<HistoryDate, ValueChange> change in changes)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Date, change.Key.Id);
                writer.WritePropertyName(FieldNames.Value);
                if (change.Value.Value == null)
                {
                    writer.WriteNullValue();
                }
                else
                {
                    ProvinceValuesJson.WriteValue(writer, change.Value.Value);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        if (started)
        {
            writer.WriteEndObject();
        }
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
            foreach (KeyValuePair<string, string> unknown in change.Extras(FieldNames.KnownInChange).All)
            {
                problems.Add(JsonFieldReader.Join(path, unknown.Key) + ": a dated change cannot hold other fields");
            }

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

        JsonNode? valueNode = change.Node(FieldNames.Value);
        if (valueNode == null || NamesAMissingChoice(attribute, valueNode))
        {
            return new ValueChange(dateId, null);
        }

        AttributeValue? value = ProvinceValuesJson.ReadValue(attribute, valueNode, JsonFieldReader.Join(change.Path, FieldNames.Value), problems);
        return value == null ? null : new ValueChange(dateId, value);
    }

    // True for a text naming a choice (category) or a group (family) that
    // does not exist: forgiven, see the file header.
    private static bool NamesAMissingChoice(AttributeDefinition attribute, JsonNode node)
    {
        if (node.GetValueKind() != JsonValueKind.String)
        {
            return false;
        }

        string id = node.GetValue<string>();
        return (attribute.Kind == AttributeKind.Category && attribute.FindChoice(id) == null)
            || (attribute.Kind == AttributeKind.Groups && attribute.FindGroup(id) == null);
    }
}
