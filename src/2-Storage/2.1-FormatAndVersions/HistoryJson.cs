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
// type. Unknown fields in a date or a change (from a newer app) are kept.
// Reading is in HistoryJsonRead.cs, writing here ("partial class").
//
// TWO THINGS ARE FORGIVEN, ON PURPOSE: an app of format 1.4 or older keeps
// "history" as an unknown field without understanding it. If such an app
// deletes an attribute, or a choice or group, the history may still name
// it. Refusing the whole file then would lock its owner out of the map, so:
//   - the history of an attribute that no longer exists is left out;
//   - a dated value naming a choice or group that no longer exists becomes
//     "no value from this date on". (Inside the app, a removed GROUP passes
//     its provinces to the nearest larger group, AttributeBook.Refitted;
//     the file no longer knows the removed group's parent, so here the
//     value is simply dropped.)

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the "dates" and each province's "history" (see the file header).</summary>
internal static partial class HistoryJson
{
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

    /// <summary>Writes a province's (or, since format 1.7, a city's) "history", in the attributes' order, each list sorted by date (nothing when it has none).</summary>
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

                MapJsonWriter.WriteExtras(writer, change.Value.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        if (started)
        {
            writer.WriteEndObject();
        }
    }
}
