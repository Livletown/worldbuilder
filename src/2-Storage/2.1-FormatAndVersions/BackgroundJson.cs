// BackgroundJson.cs
//
// WHAT: reads and writes the optional "background" field at the top of a
// map file (format 1.1, step 6):
//   "background": { "file": "europe.background.png",
//                   "x": 0, "y": 0, "width": 1600, "height": 1000 }
// "file" is the name of the image saved BESIDE the map file (Alban's choice,
// 5 December 2026); x and y are its top-left corner on the map, width and
// height its size, in map units.
//
// WHY A SEPARATE FILE: MapJsonReader and MapJsonWriter are already close to
// the 300-line limit; this keeps everything about one field in one place.
//
// WHY UNKNOWN FIELDS INSIDE "background" ARE REFUSED (and not kept): the
// background is not stored with "extra fields" in the model. So, like the
// ring steps (docs/file-format.md, section 3), adding a field inside it
// later needs a major version; refusing now makes such a file fail clearly
// instead of losing the new field silently.

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the "background" field of a map file (see the file header).</summary>
internal static class BackgroundJson
{
    private const string File = "file";
    private const string X = "x";
    private const string Y = "y";
    private const string Width = "width";
    private const string Height = "height";
    private static readonly string[] KnownFields = { File, X, Y, Width, Height };

    /// <summary>Reads the field, or returns null when the file has none or it is wrong (problems are then added).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The background, or null.</returns>
    public static BackgroundImage? Read(JsonFieldReader top, List<string> problems)
    {
        JsonObject? source = top.OptionalObject(FieldNames.Background);
        if (source == null)
        {
            return null;
        }

        int problemsBefore = problems.Count;
        foreach (KeyValuePair<string, JsonNode?> field in source)
        {
            if (System.Array.IndexOf(KnownFields, field.Key) < 0)
            {
                problems.Add("background." + field.Key + ": unknown field (this app version cannot keep it).");
            }
        }

        JsonFieldReader reader = new JsonFieldReader(source, FieldNames.Background, problems);
        string fileName = reader.Text(File);
        double x = reader.Number(X);
        double y = reader.Number(Y);
        double width = reader.Number(Width);
        double height = reader.Number(Height);
        if (problems.Count > problemsBefore)
        {
            return null;
        }

        if (!BackgroundImage.IsPlainFileName(fileName))
        {
            problems.Add("background.file: '" + fileName + "' must be a plain image file name (such as \"map.background.png\"), without folders.");
            return null;
        }

        BoundingBox area = new BoundingBox(x, y, x + width, y + height);
        if (!(width > 0) || !(height > 0) || !BackgroundImage.IsValidArea(area))
        {
            problems.Add("background: width and height must be above 0 (and not too large).");
            return null;
        }

        return new BackgroundImage(fileName, area);
    }

    /// <summary>Writes the field (nothing when there is no background).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="background">The background, or null.</param>
    public static void Write(Utf8JsonWriter writer, BackgroundImage? background)
    {
        if (background == null)
        {
            return;
        }

        writer.WriteStartObject(FieldNames.Background);
        writer.WriteString(File, background.FileName);
        writer.WriteNumber(X, background.Area.MinX);
        writer.WriteNumber(Y, background.Area.MinY);
        writer.WriteNumber(Width, background.Area.MaxX - background.Area.MinX);
        writer.WriteNumber(Height, background.Area.MaxY - background.Area.MinY);
        writer.WriteEndObject();
    }
}
