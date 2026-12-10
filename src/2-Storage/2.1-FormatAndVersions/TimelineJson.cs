// TimelineJson.cs
//
// WHAT: reads and writes the timeline (format 1.26, subset 1.12): the
// optional top-level "timeline" object. Example:
//   "timeline": {
//     "rulersOf": "st-france",
//     "periods": [ { "id": "tp-1", "name": "1st Empire", "from": { "year": 1804 },
//                    "to": { "year": 1815 }, "colour": "#E04040", "row": 0, "text": "Wars" } ],
//     "events": [ { "id": "te-1", "title": "Waterloo", "at": { "year": 1815, "month": 6, "day": 18 },
//                   "colour": "#C03030" },
//                 { "id": "te-2", "title": "World War", "at": { "year": 1914 }, "until": { "year": 1918 },
//                   "colour": "#806040" } ] }
// A date is { "year" } with an optional "month" (1 to 12) and "day" (1 to
// 31, only with a month). "row" is left out for 0 and "text" for none;
// "until" only for an event over a span. Nothing is written for a map
// without a timeline.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields of the timeline, of a period and of an event are KEPT;
//   - unknown fields inside a DATE are ignored and NOT kept (a date is
//     replaced whole when a band is dragged), so a new part of a date must
//     be a field of the period or event;
//   - "rulersOf" naming a state that does not exist is kept (an older app
//     may have removed the state; the row is then simply empty);
//   - a wrong date, an end before a start, a row out of range or two IDs
//     alike refuse the file with the reason, like every other wrong field.
//
// Reading one period, event or date: TimelineJsonRead.cs.
//
// OLDER APPS: an app of format 1.25 keeps "timeline" as an unknown
// top-level field and writes it back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the timeline (see the file header).</summary>
internal static partial class TimelineJson
{
    private const string RulersOf = "rulersOf";
    private const string Periods = "periods";
    private const string Events = "events";
    private const string Title = "title";
    private const string From = "from";
    private const string To = "to";
    private const string At = "at";
    private const string Until = "until";
    private const string Row = "row";
    private const string TextField = "text";
    private const string Year = "year";
    private const string Month = "month";
    private const string Day = "day";

    private static readonly string[] KnownInTimeline = { RulersOf, Periods, Events };
    private static readonly string[] KnownInPeriod = { FieldNames.Id, FieldNames.Name, From, To, FieldNames.Colour, Row, TextField };
    private static readonly string[] KnownInEvent = { FieldNames.Id, Title, At, Until, FieldNames.Colour, TextField };

    /// <summary>Writes the "timeline" object (left out when the timeline is empty).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="timeline">The timeline.</param>
    public static void Write(Utf8JsonWriter writer, TimelineBook timeline)
    {
        if (timeline.IsEmpty)
        {
            return;
        }

        writer.WriteStartObject(FieldNames.Timeline);
        if (timeline.RulersStateId != null)
        {
            writer.WriteString(RulersOf, timeline.RulersStateId);
        }

        if (timeline.Periods.Count > 0)
        {
            writer.WriteStartArray(Periods);
            foreach (TimelinePeriod period in timeline.Periods)
            {
                WritePeriod(writer, period);
            }

            writer.WriteEndArray();
        }

        if (timeline.Events.Count > 0)
        {
            writer.WriteStartArray(Events);
            foreach (TimelineEvent item in timeline.Events)
            {
                WriteEvent(writer, item);
            }

            writer.WriteEndArray();
        }

        MapJsonWriter.WriteExtras(writer, timeline.Extras);
        writer.WriteEndObject();
    }

    /// <summary>Reads the "timeline" object (an empty timeline when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added (the file is then refused).</param>
    /// <returns>The timeline read (wrong entries left out; problems say why).</returns>
    public static TimelineBook Read(JsonFieldReader top, List<string> problems)
    {
        JsonObject? source = top.OptionalObject(FieldNames.Timeline);
        if (source == null)
        {
            return TimelineBook.Empty;
        }

        JsonFieldReader timeline = new JsonFieldReader(source, FieldNames.Timeline, problems);
        string? rulersOf = CharactersJson.ReadOptionalId(timeline, RulersOf, problems);
        List<TimelinePeriod> periods = new List<TimelinePeriod>();
        foreach (JsonFieldReader item in Objects(timeline, Periods, problems))
        {
            TimelinePeriod? period = ReadPeriod(item, problems);
            if (period != null)
            {
                periods.Add(period);
            }
        }

        List<TimelineEvent> events = new List<TimelineEvent>();
        foreach (JsonFieldReader item in Objects(timeline, Events, problems))
        {
            TimelineEvent? read = ReadEvent(item, problems);
            if (read != null)
            {
                events.Add(read);
            }
        }

        try
        {
            return new TimelineBook(periods, events, rulersOf) { Extras = timeline.Extras(KnownInTimeline) };
        }
        catch (ArgumentException twoAlike)
        {
            problems.Add(FieldNames.Timeline + ": " + twoAlike.Message);
            return TimelineBook.Empty;
        }
    }

    private static void WritePeriod(Utf8JsonWriter writer, TimelinePeriod period)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, period.Id);
        writer.WriteString(FieldNames.Name, period.Name);
        WriteDate(writer, From, period.Start);
        WriteDate(writer, To, period.End);
        writer.WriteString(FieldNames.Colour, period.Colour.ToHex());
        if (period.Row != 0)
        {
            writer.WriteNumber(Row, period.Row);
        }

        if (period.Text.Length > 0)
        {
            writer.WriteString(TextField, period.Text);
        }

        MapJsonWriter.WriteExtras(writer, period.Extras);
        writer.WriteEndObject();
    }

    private static void WriteEvent(Utf8JsonWriter writer, TimelineEvent item)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, item.Id);
        writer.WriteString(Title, item.Title);
        WriteDate(writer, At, item.At);
        if (item.Until != null)
        {
            WriteDate(writer, Until, item.Until);
        }

        writer.WriteString(FieldNames.Colour, item.Colour.ToHex());
        if (item.Text.Length > 0)
        {
            writer.WriteString(TextField, item.Text);
        }

        MapJsonWriter.WriteExtras(writer, item.Extras);
        writer.WriteEndObject();
    }

    private static void WriteDate(Utf8JsonWriter writer, string name, TimelineDate date)
    {
        writer.WriteStartObject(name);
        writer.WriteNumber(Year, date.Year);
        if (date.Month != null)
        {
            writer.WriteNumber(Month, date.Month.Value);
        }

        if (date.Day != null)
        {
            writer.WriteNumber(Day, date.Day.Value);
        }

        writer.WriteEndObject();
    }
}
