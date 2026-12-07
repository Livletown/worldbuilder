// BackgroundAnglesJson.cs
//
// WHAT: reads and writes the optional "backgroundAngles" field at the top
// of a map file (format 1.23, 0.42.0): the turn of each background image,
// in degrees, under the image's file name:
//   "backgroundAngles": { "europe.background.png": 12.5 }
// An image whose name is not listed is not turned (angle 0). The field is
// written only when at least one image is turned, so a map without turned
// images is written exactly as by 0.41.0.
//
// WHY A FIELD OF ITS OWN, AND NOT "angle" INSIDE "background": apps from
// format 1.1 on REFUSE an unknown field inside "background" (BackgroundJson.cs,
// docs/file-format.md section 3), so adding one would need a major format
// version: every older app would refuse the file. A new field at the top
// is kept unchanged by older apps, which simply show the image unturned.
//
// WHY UNDER THE FILE NAME: an older app may reorder, add or remove images
// while keeping this field as it was; a name still finds its image, a
// position in a list would point at the wrong one. Known limits: two
// entries for the SAME picture file (the shown one and a kept one; with
// several images the copies are named after their content, so the same
// picture gets the same name) share one angle, the shown image's; and a
// 1.22 app that renames the copies when saving loses their angles (the
// images themselves stay, unturned).

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the "backgroundAngles" field of a map file (see the file header).</summary>
internal static class BackgroundAnglesJson
{
    /// <summary>
    /// Reads the field and gives the images back with their angles. A wrong
    /// field adds a problem; a name that matches no image is ignored (an
    /// older app may have removed the image and kept the field).
    /// </summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="shown">The shown image read from "background", or null.</param>
    /// <param name="others">The kept images read from "otherBackgrounds".</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The same images, turned as the field says.</returns>
    public static (BackgroundImage? Shown, List<BackgroundImage> Others) Read(JsonFieldReader top, BackgroundImage? shown,
        List<BackgroundImage> others, List<string> problems)
    {
        JsonObject? source = top.OptionalObject(FieldNames.BackgroundAngles);
        if (source == null)
        {
            return (shown, others);
        }

        Dictionary<string, double> angles = new Dictionary<string, double>(System.StringComparer.Ordinal);
        JsonFieldReader reader = new JsonFieldReader(source, FieldNames.BackgroundAngles, problems);
        foreach (KeyValuePair<string, JsonNode?> field in source)
        {
            int problemsBefore = problems.Count;
            double angle = reader.Number(field.Key);
            if (problems.Count == problemsBefore)
            {
                angles[field.Key] = angle;
            }
        }

        List<BackgroundImage> turnedOthers = new List<BackgroundImage>();
        foreach (BackgroundImage image in others)
        {
            turnedOthers.Add(Turned(image, angles));
        }

        return (shown == null ? null : Turned(shown, angles), turnedOthers);
    }

    /// <summary>Writes the field, only when at least one image is turned.</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="shown">The shown image, or null.</param>
    /// <param name="others">The kept images.</param>
    public static void Write(Utf8JsonWriter writer, BackgroundImage? shown, IReadOnlyList<BackgroundImage> others)
    {
        List<BackgroundImage> all = new List<BackgroundImage>();
        if (shown != null)
        {
            all.Add(shown);
        }

        all.AddRange(others);
        // Each name once (the first, so the shown image wins), only the turned ones.
        HashSet<string> written = new HashSet<string>(System.StringComparer.Ordinal);
        bool started = false;
        foreach (BackgroundImage image in all)
        {
            if (!written.Add(image.FileName) || image.AngleDegrees == 0)
            {
                continue;
            }

            if (!started)
            {
                writer.WriteStartObject(FieldNames.BackgroundAngles);
                started = true;
            }

            writer.WriteNumber(image.FileName, image.AngleDegrees);
        }

        if (started)
        {
            writer.WriteEndObject();
        }
    }

    // The image with the angle listed under its name, or unchanged.
    private static BackgroundImage Turned(BackgroundImage image, Dictionary<string, double> angles)
    {
        if (!angles.TryGetValue(image.FileName, out double angle))
        {
            return image;
        }

        return new BackgroundImage(image.FileName, image.Area, angle);
    }
}
