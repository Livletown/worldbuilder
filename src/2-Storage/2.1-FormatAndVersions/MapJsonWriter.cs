// MapJsonWriter.cs
//
// WHAT: turns a MapDocument into the text of a map file (format 1.6).
//
// RULES IT FOLLOWS (so files are easy to read, compare and share):
//   - The map is checked first (MapValidator): the app never saves a file it
//     could not open again.
//   - Same map, same text, on every computer: elements in document order,
//     extra fields sorted by name, "\n" line ends (Windows would otherwise
//     use "\r\n"), numbers in the shortest form that reads back to exactly
//     the same value (both WriteNumber and the "R" format below do this,
//     identically on all systems, since .NET Core 3.0).
//   - Readable: two-space indentation; accented letters written as they are
//     (e with an acute accent stays one letter, not a six-character code).
//     Known limit: characters outside the basic range, such as emoji, are
//     still written as codes; the data is the same, only less readable.
//   - Compact lines: a list of positions is written on ONE line as
//     [x1, y1, x2, y2, ...] instead of one number per line, which would make
//     files much longer and hard to scroll through.
//   - Unknown fields (ExtraFields) are written back exactly as they were read.
//
// The file layout is described in docs/file-format.md.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Writes map files. Example: <c>string text = MapJsonWriter.Write(map);</c>.</summary>
public static class MapJsonWriter
{
    /// <summary>Writes a whole map as the text of a map file.</summary>
    /// <param name="map">The map to write.</param>
    /// <returns>The file's text (format <see cref="FormatVersion.Current"/>).</returns>
    /// <exception cref="MapFileException">The map is not consistent (see MapValidator); nothing is written.</exception>
    public static string Write(MapDocument map)
    {
        ArgumentNullException.ThrowIfNull(map);
        List<string> problems = MapValidator.FindProblems(map);
        if (problems.Count > 0)
        {
            throw new MapFileException(problems);
        }

        JsonWriterOptions options = new JsonWriterOptions
        {
            Indented = true,
            NewLine = "\n",
            // "Unsafe" only matters when JSON is pasted inside a web page's
            // HTML, which never happens here. It lets "Île" stay readable.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        using MemoryStream buffer = new MemoryStream();
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Format, FieldNames.FormatMarker);
            writer.WriteString(FieldNames.FormatVersion, FormatVersion.Current.ToString());

            // The attributes come first (when there are any): a reader of the
            // file then knows them before meeting the provinces' values.
            AttributesJson.Write(writer, map.Attributes);
            HistoryJson.WriteDates(writer, map.Time.Timeline);

            writer.WriteStartArray(FieldNames.Points);
            foreach (MapPoint point in map.Points)
            {
                WritePoint(writer, point);
            }

            writer.WriteEndArray();

            writer.WriteStartArray(FieldNames.Borders);
            foreach (Border border in map.Borders)
            {
                WriteBorder(writer, border, map.FindRecipe(border.Id));
            }

            writer.WriteEndArray();

            writer.WriteStartArray(FieldNames.Provinces);
            foreach (Province province in map.Provinces)
            {
                WriteProvince(writer, province, map.Time);
            }

            writer.WriteEndArray();

            BackgroundJson.Write(writer, map.Background);
            BackgroundJson.WriteOthers(writer, map.OtherBackgrounds);
            BackgroundAnglesJson.Write(writer, map.Background, map.OtherBackgrounds);
            FeaturesJson.Write(writer, map.Features, map.Time);
            LookJson.Write(writer, map.Look);
            CharactersJson.Write(writer, map.Characters);
            NotesJson.Write(writer, map.Notes);  // format 1.25
            TimelineJson.Write(writer, map.TimelineBook);  // format 1.26
            FoldersJson.Write(writer, map.Folders);  // format 1.30
            CartographyJson.Write(writer, map.Cartography);  // format 1.31
            SocietiesJson.Write(writer, map.Societies);  // format 1.37
            if (map.ViewMode)
            {
                // Format 1.27, written only when on, so a map not in view
                // mode is written exactly as before.
                writer.WriteBoolean(FieldNames.ViewMode, true);
            }

            WriteExtras(writer, map.Extras);
            writer.WriteEndObject();
        }

        // A map file ends with a line end, like most text files.
        return Encoding.UTF8.GetString(buffer.ToArray()) + "\n";
    }

    private static void WritePoint(Utf8JsonWriter writer, MapPoint point)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, point.Id);
        writer.WriteNumber(FieldNames.X, point.Position.X);
        writer.WriteNumber(FieldNames.Y, point.Position.Y);
        WriteExtras(writer, point.Extras);
        writer.WriteEndObject();
    }

    private static void WriteBorder(Utf8JsonWriter writer, Border border, BorderRecipe? recipe)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, border.Id);
        writer.WriteString(FieldNames.Start, border.StartPointId);
        writer.WriteString(FieldNames.End, border.EndPointId);
        WritePositions(writer, FieldNames.Line, border.InnerLine);
        RecipeJson.Write(writer, recipe);
        WriteExtras(writer, border.Extras);
        writer.WriteEndObject();
    }

    private static void WriteProvince(Utf8JsonWriter writer, Province province, TimedAttributes attributes)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, province.Id);
        writer.WriteString(FieldNames.Name, province.Name);
        writer.WriteStartArray(FieldNames.Rings);
        foreach (ProvinceRing ring in province.Rings)
        {
            writer.WriteStartArray();
            foreach (BorderStep step in ring.Steps)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Border, step.BorderId);
                writer.WriteBoolean(FieldNames.Reversed, step.Reversed);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        writer.WriteEndArray();
        ProvinceValuesJson.Write(writer, attributes.Starting, province.Id);
        HistoryJson.WriteProvince(writer, attributes, province.Id);
        WriteExtras(writer, province.Extras);
        writer.WriteEndObject();
    }

    // Writes "name": [x1, y1, x2, y2, ...] on one line. The writer would put
    // each number on its own line, so the list is built as text and handed
    // over "raw" (the writer still checks that it is valid JSON).
    internal static void WritePositions(Utf8JsonWriter writer, string name, IReadOnlyList<Position> positions)
    {
        StringBuilder text = new StringBuilder("[");
        for (int i = 0; i < positions.Count; i++)
        {
            if (i > 0)
            {
                text.Append(", ");
            }

            text.Append(positions[i].X.ToString("R", CultureInfo.InvariantCulture));
            text.Append(", ");
            text.Append(positions[i].Y.ToString("R", CultureInfo.InvariantCulture));
        }

        text.Append(']');
        writer.WritePropertyName(name);
        writer.WriteRawValue(text.ToString());
    }

    /// <summary>Writes extra fields (from newer app versions) back exactly as they were read.</summary>
    /// <param name="writer">The JSON writer, inside an object.</param>
    /// <param name="extras">The fields.</param>
    internal static void WriteExtras(Utf8JsonWriter writer, ExtraFields extras)
    {
        foreach (KeyValuePair<string, string> field in extras.All)
        {
            writer.WritePropertyName(field.Key);
            writer.WriteRawValue(field.Value);
        }
    }
}
