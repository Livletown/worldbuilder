// CustomStylesJson.cs
//
// WHAT: reads and writes the optional "borderStyles" list at the top of a
// map file (format 1.5, step 6c): the custom border styles the user made.
// Example (one version of one style):
//   "borderStyles": [
//     { "name": "custom-1", "version": 1, "displayName": "Desert border",
//       "big":   { "shape": "square", "pieceLength": 56, "maxDistance": 20,
//                  "cornerVariety": 11, "acuteShare": 0.18, "widestTurn": 45 },
//       "small": { "shape": "none", ... },
//       "roundCorners": false,
//       "twist":  { "twist": 0.3, "changeAlongRiver": 1, "changeBetweenRivers": 0.3 },  (optional)
//       "fjords": { "chance": 0.6, "startsFrom": 0.4, "length": 3,
//                   "mouthWidth": 22, "bend": 35 } } ]                                     (optional)
//
// WHY IN THE MAP FILE: a friend who opens the map gets its styles too, and
// can keep drawing with them.
//
// Layer shapes are written as words ("none", "smooth", "square",
// "fewTurns"), never as numbers, so the file stays readable and a new
// shape added later cannot be confused with an old one.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>Reads and writes the "borderStyles" list (see the file header).</summary>
internal static class CustomStylesJson
{
    // The words used in files for each layer shape.
    private static readonly Dictionary<string, LayerShape> ShapeWords = new Dictionary<string, LayerShape>(StringComparer.Ordinal)
    {
        ["none"] = LayerShape.None,
        ["smooth"] = LayerShape.Smooth,
        ["square"] = LayerShape.Square,
        ["fewTurns"] = LayerShape.FewTurns,
    };

    /// <summary>Reads the list; absent means no custom style.</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>Every style version that could be read (wrong ones are left out; problems say why).</returns>
    public static List<WalkStyle> Read(JsonFieldReader top, List<string> problems)
    {
        List<WalkStyle> styles = new List<WalkStyle>();
        if (!top.Has(FieldNames.BorderStyles))
        {
            return styles;
        }

        JsonArray list = top.List(FieldNames.BorderStyles);
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < list.Count; i++)
        {
            string path = FieldNames.BorderStyles + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            WalkStyle? style = ReadStyle(new JsonFieldReader(node.AsObject(), path, problems), path, problems);
            if (style != null && !seen.Add(style.Name + " " + style.Version))
            {
                problems.Add(path + ": the style " + style.Name + " version " + style.Version + " is listed twice.");
            }
            else if (style != null)
            {
                styles.Add(style);
            }
        }

        return styles;
    }

    /// <summary>Writes the list (nothing when there is no custom style, so such files look as before).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="styles">Every version of every custom style.</param>
    public static void Write(Utf8JsonWriter writer, IReadOnlyList<WalkStyle> styles)
    {
        if (styles.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.BorderStyles);
        foreach (WalkStyle style in styles)
        {
            WalkSettings s = style.Settings;
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Name, style.Name);
            writer.WriteNumber(FieldNames.Version, style.Version);
            writer.WriteString(FieldNames.DisplayName, style.DisplayName);
            WriteLayer(writer, FieldNames.Big, s.Big);
            WriteLayer(writer, FieldNames.Small, s.Small);
            writer.WriteBoolean(FieldNames.RoundCorners, s.RoundCorners);
            if (s.Twist != null)
            {
                writer.WriteStartObject(FieldNames.Twist);
                writer.WriteNumber(FieldNames.Twist, s.Twist.Twist);
                writer.WriteNumber(FieldNames.ChangeAlongRiver, s.Twist.ChangeAlongRiver);
                writer.WriteNumber(FieldNames.ChangeBetweenRivers, s.Twist.ChangeBetweenRivers);
                writer.WriteEndObject();
            }

            if (s.Fjords != null)
            {
                writer.WriteStartObject(FieldNames.Fjords);
                writer.WriteNumber(FieldNames.Chance, s.Fjords.Chance);
                writer.WriteNumber(FieldNames.StartsFrom, s.Fjords.StartsFrom);
                writer.WriteNumber(FieldNames.Length, s.Fjords.Length);
                writer.WriteNumber(FieldNames.MouthWidth, s.Fjords.MouthWidth);
                writer.WriteNumber(FieldNames.Bend, s.Fjords.Bend);
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    // Reads one style version; null (with a problem) when it cannot be made.
    private static WalkStyle? ReadStyle(JsonFieldReader item, string path, List<string> problems)
    {
        int problemsBefore = problems.Count;
        string name = item.Text(FieldNames.Name);
        int version = item.WholeNumber(FieldNames.Version);
        string displayName = item.Text(FieldNames.DisplayName);
        LayerSettings? big = ReadLayer(item, FieldNames.Big, problems);
        LayerSettings? small = ReadLayer(item, FieldNames.Small, problems);
        bool roundCorners = item.TrueOrFalse(FieldNames.RoundCorners);
        TwistSettings? twist = null;
        JsonObject? twistObject = item.OptionalObject(FieldNames.Twist);
        if (twistObject != null)
        {
            JsonFieldReader t = new JsonFieldReader(twistObject, JsonFieldReader.Join(path, FieldNames.Twist), problems);
            twist = new TwistSettings
            {
                Twist = t.Number(FieldNames.Twist),
                ChangeAlongRiver = t.Number(FieldNames.ChangeAlongRiver),
                ChangeBetweenRivers = t.Number(FieldNames.ChangeBetweenRivers),
            };
        }

        FjordSettings? fjords = null;
        JsonObject? fjordObject = item.OptionalObject(FieldNames.Fjords);
        if (fjordObject != null)
        {
            JsonFieldReader f = new JsonFieldReader(fjordObject, JsonFieldReader.Join(path, FieldNames.Fjords), problems);
            fjords = new FjordSettings
            {
                Chance = f.Number(FieldNames.Chance),
                StartsFrom = f.Number(FieldNames.StartsFrom),
                Length = f.Number(FieldNames.Length),
                MouthWidth = f.Number(FieldNames.MouthWidth),
                Bend = f.Number(FieldNames.Bend),
            };
        }

        if (problems.Count > problemsBefore || big == null || small == null)
        {
            return null;
        }

        if (!name.StartsWith("custom-", StringComparison.Ordinal) || !int.TryParse(name.Substring(7), out int number) || number < 1 || version < 1)
        {
            problems.Add(path + ": a custom style is named \"custom-\" and a number, with a version of 1 or more.");
            return null;
        }

        try
        {
            WalkSettings settings = new WalkSettings { Big = big, Small = small, RoundCorners = roundCorners, Twist = twist, Fjords = fjords };
            return new WalkStyle(name, version, displayName, settings);
        }
        catch (ArgumentException problem)
        {
            problems.Add(path + ": " + problem.Message);
            return null;
        }
    }

    private static LayerSettings? ReadLayer(JsonFieldReader item, string field, List<string> problems)
    {
        JsonObject? layerObject = item.OptionalObject(field);
        string path = JsonFieldReader.Join(item.Path, field);
        if (layerObject == null)
        {
            problems.Add(path + ": is missing.");
            return null;
        }

        JsonFieldReader layer = new JsonFieldReader(layerObject, path, problems);
        string shapeWord = layer.Text(FieldNames.Shape);
        if (!ShapeWords.TryGetValue(shapeWord, out LayerShape shape))
        {
            problems.Add(JsonFieldReader.Join(path, FieldNames.Shape) + ": must be none, smooth, square or fewTurns.");
            return null;
        }

        return new LayerSettings
        {
            Shape = shape,
            PieceLength = layer.Number(FieldNames.PieceLength),
            MaxDistance = layer.Number(FieldNames.MaxDistance),
            CornerVariety = layer.Number(FieldNames.CornerVariety),
            AcuteShare = layer.Number(FieldNames.AcuteShare),
            WidestTurn = layer.Number(FieldNames.WidestTurn),
        };
    }

    private static void WriteLayer(Utf8JsonWriter writer, string field, LayerSettings layer)
    {
        string shapeWord = "none";
        foreach (KeyValuePair<string, LayerShape> pair in ShapeWords)
        {
            if (pair.Value == layer.Shape)
            {
                shapeWord = pair.Key;
            }
        }

        writer.WriteStartObject(field);
        writer.WriteString(FieldNames.Shape, shapeWord);
        writer.WriteNumber(FieldNames.PieceLength, layer.PieceLength);
        writer.WriteNumber(FieldNames.MaxDistance, layer.MaxDistance);
        writer.WriteNumber(FieldNames.CornerVariety, layer.CornerVariety);
        writer.WriteNumber(FieldNames.AcuteShare, layer.AcuteShare);
        writer.WriteNumber(FieldNames.WidestTurn, layer.WidestTurn);
        writer.WriteEndObject();
    }
}
