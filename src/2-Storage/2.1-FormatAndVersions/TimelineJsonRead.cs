// TimelineJsonRead.cs
//
// WHAT: another part of the TimelineJson class ("partial class"): reading
// one period, one event, one date and the lists of the "timeline" object
// (format 1.26). The rules are in TimelineJson.cs.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reading the parts of the timeline (see the file header).</summary>
internal static partial class TimelineJson
{
    // One period; null (with problems added) when it is wrong.
    private static TimelinePeriod? ReadPeriod(JsonFieldReader item, List<string> problems)
    {
        int before = problems.Count;
        string id = CharactersJson.RequiredId(item, problems);
        string name = item.Text(FieldNames.Name);
        TimelineDate? start = ReadDate(item, From, problems);
        TimelineDate? end = ReadDate(item, To, problems);
        MapColour colour = AttributesJson.ReadColour(item, FieldNames.Colour, problems);
        int row = item.Has(Row) ? item.WholeNumber(Row) : 0;
        string text = item.Has(TextField) ? item.Text(TextField) : "";
        if (problems.Count > before || start == null || end == null)
        {
            return null;
        }

        try
        {
            return new TimelinePeriod(id, name, start, end) { Colour = colour, Row = row, Text = text, Extras = item.Extras(KnownInPeriod) };
        }
        catch (ArgumentException wrong)
        {
            problems.Add(item.Path + ": " + wrong.Message);  // an empty name, an end before the start, a row out of range
            return null;
        }
    }

    // One event; null (with problems added) when it is wrong.
    private static TimelineEvent? ReadEvent(JsonFieldReader item, List<string> problems)
    {
        int before = problems.Count;
        string id = CharactersJson.RequiredId(item, problems);
        string title = item.Text(Title);
        TimelineDate? at = ReadDate(item, At, problems);
        TimelineDate? until = item.Has(Until) ? ReadDate(item, Until, problems) : null;
        MapColour colour = AttributesJson.ReadColour(item, FieldNames.Colour, problems);
        string text = item.Has(TextField) ? item.Text(TextField) : "";
        if (problems.Count > before || at == null)
        {
            return null;
        }

        try
        {
            return new TimelineEvent(id, title, at, until) { Colour = colour, Text = text, Extras = item.Extras(KnownInEvent) };
        }
        catch (ArgumentException wrong)
        {
            problems.Add(item.Path + ": " + wrong.Message);  // an empty title, an end before the start
            return null;
        }
    }

    // A date object { "year", "month", "day" }; null (with a problem) when it is missing or wrong.
    private static TimelineDate? ReadDate(JsonFieldReader item, string name, List<string> problems)
    {
        if (!item.Has(name))
        {
            problems.Add(JsonFieldReader.Join(item.Path, name) + ": is missing");
            return null;
        }

        JsonObject? source = item.OptionalObject(name);
        if (source == null)
        {
            return null;  // OptionalObject has added the problem
        }

        int before = problems.Count;
        JsonFieldReader date = new JsonFieldReader(source, JsonFieldReader.Join(item.Path, name), problems);
        int year = date.WholeNumber(Year);
        int? month = date.Has(Month) ? date.WholeNumber(Month) : null;
        int? day = date.Has(Day) ? date.WholeNumber(Day) : null;
        if (problems.Count > before)
        {
            return null;
        }

        try
        {
            return new TimelineDate(year, month, day);
        }
        catch (ArgumentException wrong)
        {
            problems.Add(date.Path + ": " + wrong.Message);
            return null;
        }
    }

    // The objects of an optional list inside the timeline, with their full place in the file.
    private static List<JsonFieldReader> Objects(JsonFieldReader timeline, string listName, List<string> problems)
    {
        List<JsonFieldReader> items = new List<JsonFieldReader>();
        if (!timeline.Has(listName))
        {
            return items;
        }

        JsonArray list = timeline.List(listName);
        for (int i = 0; i < list.Count; i++)
        {
            string path = JsonFieldReader.Join(timeline.Path, listName) + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            items.Add(new JsonFieldReader(node.AsObject(), path, problems));
        }

        return items;
    }
}
