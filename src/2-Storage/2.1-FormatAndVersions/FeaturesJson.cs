// FeaturesJson.cs
//
// WHAT: reads and writes the optional "rivers" and "cities" lists at the
// top of a map file (format 1.4, step 7b). Example:
//   "rivers": [
//     { "id": "rv-...", "name": "Aulne", "line": [x1, y1, x2, y2, ...],
//       "recipe": { "guide": [...], "style": "river", "styleVersion": 1,
//                   "roughness": 0.4, "seed": 7 },        (optional)
//       "magnet": false, "split": false, "channel": true, "channelWidth": 12 } ],
//   "cities": [ { "id": "ct-...", "name": "Kemper", "x": 120, "y": 80,
//                 "values": { ... }, "history": { ... } } ]
//
// Since format 1.7 (step 10c) a city may have "values" and "history",
// written exactly like a province's (ProvinceValuesJson.cs, HistoryJson.cs):
// cities have the same attributes as provinces. Both are optional; an
// older app keeps them as unknown fields.
//
// Wrong city values are left out instead of refusing the file: see
// CityValuesJson.cs, which reads them.
//
// WHY A SEPARATE FILE: MapJsonReader and MapJsonWriter are near the
// 300-line limit; this keeps everything about rivers and cities in one place.
//
// The record of a carved water channel (ShapeRecord, subset 1.5) is NOT
// written: it is kept in memory only. Unknown fields in a river or a city
// (from a newer app) are kept as extra fields.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the "rivers" and "cities" lists of a map file (see the file header).</summary>
internal static class FeaturesJson
{
    /// <summary>Reads both lists; absent lists give no rivers or no cities.</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="foundValues">Where each city's "values" object is added (read later, with the provinces' values).</param>
    /// <param name="foundHistory">Where each city's "history" object is added.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The rivers and cities (wrong ones are left out; problems say why).</returns>
    public static MapFeatures Read(JsonFieldReader top, List<FoundValues> foundValues, List<FoundValues> foundHistory,
        List<string> problems)
    {
        List<River> rivers = new List<River>();
        foreach (JsonFieldReader item in Items(top, FieldNames.Rivers, problems))
        {
            River? river = ReadRiver(item, problems);
            if (river != null)
            {
                rivers.Add(river);
            }
        }

        List<City> cities = new List<City>();
        foreach (JsonFieldReader item in Items(top, FieldNames.Cities, problems))
        {
            string id = item.Text(FieldNames.Id);
            string name = item.Text(FieldNames.Name);
            Position position = new Position(item.Number(FieldNames.X), item.Number(FieldNames.Y));
            cities.Add(new City(id, name, position, item.Extras(FieldNames.KnownInCity)));
            FindValues(item, id, foundValues, foundHistory);
        }

        // Two features with the same ID: the problem is reported here, and
        // the second one is left out so the MapFeatures can still be made.
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        List<River> keptRivers = new List<River>();
        foreach (River river in rivers)
        {
            if (seen.Add(river.Id))
            {
                keptRivers.Add(river);
            }
            else
            {
                problems.Add("rivers ('" + river.Id + "'): the ID is used twice.");
            }
        }

        List<City> keptCities = new List<City>();
        foreach (City city in cities)
        {
            if (seen.Add(city.Id))
            {
                keptCities.Add(city);
            }
            else
            {
                problems.Add("cities ('" + city.Id + "'): the ID is already used by another river or city.");
            }
        }

        return new MapFeatures(keptRivers, keptCities, CustomStylesJson.Read(top, problems));
    }

    /// <summary>Writes both lists (nothing for an empty list, so such files look as before).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="time">The attributes with their history (for the cities' values).</param>
    public static void Write(Utf8JsonWriter writer, MapFeatures features, TimedAttributes time)
    {
        if (features.Rivers.Count > 0)
        {
            writer.WriteStartArray(FieldNames.Rivers);
            foreach (River river in features.Rivers)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Id, river.Id);
                writer.WriteString(FieldNames.Name, river.Name);
                MapJsonWriter.WritePositions(writer, FieldNames.Line, river.Line);
                RecipeJson.Write(writer, river.Recipe);
                writer.WriteBoolean(FieldNames.Magnet, river.Effects.Magnet);
                writer.WriteBoolean(FieldNames.Split, river.Effects.Split);
                writer.WriteBoolean(FieldNames.Channel, river.Effects.Channel);
                writer.WriteNumber(FieldNames.ChannelWidth, river.Effects.ChannelWidth);
                MapJsonWriter.WriteExtras(writer, river.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        if (features.Cities.Count > 0)
        {
            writer.WriteStartArray(FieldNames.Cities);
            foreach (City city in features.Cities)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Id, city.Id);
                writer.WriteString(FieldNames.Name, city.Name);
                writer.WriteNumber(FieldNames.X, city.Position.X);
                writer.WriteNumber(FieldNames.Y, city.Position.Y);
                ProvinceValuesJson.Write(writer, time.Starting, city.Id);
                HistoryJson.WriteProvince(writer, time, city.Id);
                MapJsonWriter.WriteExtras(writer, city.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        CustomStylesJson.Write(writer, features.CustomStyles);
    }

    // Notes a city's optional "values" and "history" objects; they are read
    // once every attribute and date is known (MapJsonReader.Read).
    private static void FindValues(JsonFieldReader item, string cityId, List<FoundValues> foundValues, List<FoundValues> foundHistory)
    {
        JsonObject? values = item.OptionalObject(FieldNames.Values);
        if (values != null)
        {
            foundValues.Add(new FoundValues(cityId, values, JsonFieldReader.Join(item.Path, FieldNames.Values)));
        }

        JsonObject? history = item.OptionalObject(FieldNames.History);
        if (history != null)
        {
            foundHistory.Add(new FoundValues(cityId, history, JsonFieldReader.Join(item.Path, FieldNames.History)));
        }
    }

    // Reads one river; null (with a problem) when it cannot be made.
    private static River? ReadRiver(JsonFieldReader item, List<string> problems)
    {
        int problemsBefore = problems.Count;
        string id = item.Text(FieldNames.Id);
        string name = item.Text(FieldNames.Name);
        List<Position> line = item.Positions(FieldNames.Line);
        BorderRecipe? recipe = RecipeJson.Read(item, id, problems);
        RiverEffects effects = new RiverEffects(
            item.TrueOrFalse(FieldNames.Magnet),
            item.TrueOrFalse(FieldNames.Split),
            item.TrueOrFalse(FieldNames.Channel),
            item.Number(FieldNames.ChannelWidth));
        ExtraFields extras = item.Extras(FieldNames.KnownInRiver);
        if (problems.Count > problemsBefore)
        {
            return null;
        }

        if (line.Count < 2)
        {
            problems.Add(JsonFieldReader.Join(item.Path, FieldNames.Line) + ": a river needs at least 2 positions.");
            return null;
        }

        if (!effects.HasValidWidth)
        {
            problems.Add(JsonFieldReader.Join(item.Path, FieldNames.ChannelWidth) + ": must be a number above 0.");
            return null;
        }

        return new River(id, name, line, recipe, effects, extras);
    }

    // The objects of an optional list at the top of the file.
    private static List<JsonFieldReader> Items(JsonFieldReader top, string listName, List<string> problems)
    {
        List<JsonFieldReader> items = new List<JsonFieldReader>();
        if (!top.Has(listName))
        {
            return items;
        }

        JsonArray list = top.List(listName);
        for (int i = 0; i < list.Count; i++)
        {
            string path = listName + "[" + i + "]";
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
