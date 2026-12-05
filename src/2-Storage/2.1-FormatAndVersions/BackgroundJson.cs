// BackgroundJson.cs
//
// WHAT: reads and writes the optional "background" field at the top of a
// map file (format 1.1, step 6), and the optional "otherBackgrounds" list
// (format 1.8): the images kept but not shown, each written like
// "background". An app older than 1.8 keeps that list as an unknown field
// and shows the "background" image, so nothing is lost there:
//   "background": { "file": "europe.background.png",
//                   "x": 0, "y": 0, "width": 1600, "height": 1000 }
// "file" is the name of the image saved BESIDE the map file (the project owner's choice,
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
        return source == null ? null : ReadOne(source, FieldNames.Background, problems);
    }

    /// <summary>Reads the "otherBackgrounds" list (format 1.8): empty when the file has none or it is wrong (problems are then added).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="hasShownImage">True when the file has a "background": other images are only allowed beside it.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The other images, in file order.</returns>
    public static List<BackgroundImage> ReadOthers(JsonFieldReader top, bool hasShownImage, List<string> problems)
    {
        List<BackgroundImage> others = new List<BackgroundImage>();
        if (!top.Has(FieldNames.OtherBackgrounds))
        {
            return others;
        }

        JsonArray list = top.List(FieldNames.OtherBackgrounds);
        if (list.Count > 0 && !hasShownImage)
        {
            problems.Add(FieldNames.OtherBackgrounds + ": other images are only allowed beside a \"background\".");
            return others;
        }

        for (int i = 0; i < list.Count; i++)
        {
            string path = FieldNames.OtherBackgrounds + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            BackgroundImage? image = ReadOne(node.AsObject(), path, problems);
            if (image != null)
            {
                others.Add(image);
            }
        }

        return others;
    }

    // Reads one image object; "where" names it in problems.
    private static BackgroundImage? ReadOne(JsonObject source, string where, List<string> problems)
    {
        int problemsBefore = problems.Count;
        foreach (KeyValuePair<string, JsonNode?> field in source)
        {
            if (System.Array.IndexOf(KnownFields, field.Key) < 0)
            {
                problems.Add(where + "." + field.Key + ": unknown field (this app version cannot keep it).");
            }
        }

        JsonFieldReader reader = new JsonFieldReader(source, where, problems);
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
            problems.Add(where + ".file: '" + fileName + "' must be a plain image file name (such as \"map.background.png\"), without folders.");
            return null;
        }

        BoundingBox area = new BoundingBox(x, y, x + width, y + height);
        if (!(width > 0) || !(height > 0) || !BackgroundImage.IsValidArea(area))
        {
            problems.Add(where + ": width and height must be above 0 (and not too large).");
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
        WriteFields(writer, background);
        writer.WriteEndObject();
    }

    /// <summary>Writes the "otherBackgrounds" list (nothing when there are none, so older-looking files stay as they were).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="others">The other images.</param>
    public static void WriteOthers(Utf8JsonWriter writer, IReadOnlyList<BackgroundImage> others)
    {
        if (others.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.OtherBackgrounds);
        foreach (BackgroundImage image in others)
        {
            writer.WriteStartObject();
            WriteFields(writer, image);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    // The fields of one image object.
    private static void WriteFields(Utf8JsonWriter writer, BackgroundImage background)
    {
        writer.WriteString(File, background.FileName);
        writer.WriteNumber(X, background.Area.MinX);
        writer.WriteNumber(Y, background.Area.MinY);
        writer.WriteNumber(Width, background.Area.MaxX - background.Area.MinX);
        writer.WriteNumber(Height, background.Area.MaxY - background.Area.MinY);
    }
}
