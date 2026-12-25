// LineagePresetsFile.cs
//
// WHAT: the file of lineage generator presets (spec 5.2 and 5.3): the
// app's own settings file of presets on this computer, and the files made
// by "Export" to give presets to friends or another computer (the same
// layout). Example:
//   {
//     "format": "worldbuilder-lineage-presets",
//     "formatVersion": "1.1",
//     "presets": [
//       { "name": "Medieval", "generations": 4, "childrenMin": 1, "childrenMax": 5,
//         "lifespanMin": 40, "lifespanMax": 75, "marriageAgeMin": 16, "marriageAgeMax": 30,
//         "marryPercent": 80, "childDeathPercent": 25, "outOfWedlockPercent": 5,
//         "adoptionPercent": 3, "yearsBetweenChildrenMin": 1, "yearsBetweenChildrenMax": 3,
//         "lastChildAge": 45 } ]
//   }
//
// WHY A FILE OF ITS OWN (not inside the name lists' file): the two are
// exported and imported separately, and an older app that reads the name
// lists' file must not lose presets it does not know when it saves.
//
// LAYOUT 1.1 (0.52.0) has the same fields as 1.0. The new number only says
// that the app that saved the file already offered the preset "Modern":
// LoadSettings adds it once to this computer's presets saved by an older
// app, and never again, so a user who removes "Modern" does not see it come
// back. Files given by friends (Import) are read as they are.
//
// WHY THESE RULES (as for name lists, NameListsFile.cs): reading is
// lenient: an unknown field is ignored, a missing or wrong number takes
// the "Medieval" value, a preset without a name is skipped; numbers are
// then checked (LineageSettings.Checked). A file of another kind, or of a
// newer MAJOR version, is refused with the reason. Saving goes through
// SafeFileWriter, so a crash while saving never damages the old file.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Reads and writes files of lineage presets (see the file header).</summary>
public static class LineagePresetsFile
{
    /// <summary>The marker written in every file of presets.</summary>
    public const string FormatMarker = "worldbuilder-lineage-presets";

    /// <summary>The layout version this app writes ("major.minor"; a newer major is refused).</summary>
    public const string CurrentVersion = "1.1";

    private const int CurrentMajor = 1;
    private const int CurrentMinor = 1;

    /// <summary>Writes presets as text.</summary>
    /// <param name="presets">The presets.</param>
    /// <returns>The JSON text ("\n" line ends).</returns>
    public static string ToText(LineagePresets presets)
    {
        ArgumentNullException.ThrowIfNull(presets);
        JsonWriterOptions options = new JsonWriterOptions
        {
            Indented = true,
            NewLine = "\n",
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,  // keeps "Îles" readable
        };
        using MemoryStream buffer = new MemoryStream();
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteString("format", FormatMarker);
            writer.WriteString("formatVersion", CurrentVersion);
            writer.WriteStartArray("presets");
            foreach (LineagePreset preset in presets.Presets)
            {
                writer.WriteStartObject();
                writer.WriteString("name", preset.Name);
                foreach ((string field, int value) in Numbers(preset.Settings))
                {
                    writer.WriteNumber(field, value);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>Reads presets from text.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The presets (names used twice are kept both, "X (2)").</returns>
    /// <exception cref="InvalidDataException">When the text is not a file of presets this app can read; the message says why.</exception>
    public static LineagePresets FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        JsonObject root = ParseRoot(text);
        if (TextOf(root["format"]) != FormatMarker)
        {
            throw new InvalidDataException("This is not a file of lineage presets (it has no \"format\": \"" + FormatMarker + "\").");
        }

        CheckVersion(TextOf(root["formatVersion"]));
        List<LineagePreset> presets = new List<LineagePreset>();
        if (root["presets"] is JsonArray items)
        {
            foreach (JsonNode? item in items)
            {
                if (item is JsonObject preset && TextOf(preset["name"]) is string name && name.Trim().Length > 0)
                {
                    presets.Add(new LineagePreset(name.Trim(), ReadSettings(preset)));
                }
            }
        }

        return LineagePresets.From(presets);
    }

    /// <summary>Reads a file of presets; a missing file gives null (the caller then starts with LineagePresets.Starting).</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The presets, or null when there is no file.</returns>
    /// <exception cref="InvalidDataException">When the file is not a file of presets this app can read.</exception>
    /// <exception cref="IOException">When the file exists but cannot be read.</exception>
    public static LineagePresets? Load(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        return FromText(File.ReadAllText(path, Encoding.UTF8));
    }

    /// <summary>Reads this computer's own presets, adding "Modern" when they were saved before it existed (see the file header).</summary>
    /// <param name="path">The settings file's path.</param>
    /// <returns>The presets; LineagePresets.Starting when there is no file.</returns>
    /// <exception cref="InvalidDataException">When the file is not a file of presets this app can read.</exception>
    /// <exception cref="IOException">When the file exists but cannot be read.</exception>
    public static LineagePresets LoadSettings(string path)
    {
        if (!File.Exists(path))
        {
            return LineagePresets.Starting;
        }

        string text = File.ReadAllText(path, Encoding.UTF8);
        LineagePresets presets = FromText(text);
        bool savedBeforeModern = TextOf(ParseRoot(text)["formatVersion"]) == "1.0";
        if (savedBeforeModern && presets.Find(LineagePresets.ModernName) == null)
        {
            return presets.WithSaved(LineagePresets.ModernName, LineageSettings.Modern);
        }

        return presets;
    }

    /// <summary>Saves presets safely (a crash while saving leaves the old file whole).</summary>
    /// <param name="path">The file to create or replace; its folder is created when missing.</param>
    /// <param name="presets">The presets.</param>
    /// <exception cref="IOException">When the file cannot be written.</exception>
    public static void Save(string path, LineagePresets presets)
    {
        string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        byte[] bytes = Encoding.UTF8.GetBytes(ToText(presets));
        SafeFileWriter.Write(path, stream => stream.Write(bytes, 0, bytes.Length));
    }

    /// <summary>True when the text is a file of presets of a NEWER layout than this app writes (its unknown fields would be lost by saving).</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>True for a newer version such as "1.2"; false otherwise, also for text that is not such a file.</returns>
    public static bool IsNewerThanThisApp(string text)
    {
        try
        {
            string[] parts = (TextOf(ParseRoot(text)["formatVersion"]) ?? "").Split('.');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int major) || !int.TryParse(parts[1], out int minor))
            {
                return false;
            }

            return major > CurrentMajor || (major == CurrentMajor && minor > CurrentMinor);
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    // Each number of the settings with its field name, in the file's order.
    private static (string Field, int Value)[] Numbers(LineageSettings settings)
    {
        return new[]
        {
            ("generations", settings.Generations),
            ("childrenMin", settings.ChildrenMin),
            ("childrenMax", settings.ChildrenMax),
            ("lifespanMin", settings.LifespanMin),
            ("lifespanMax", settings.LifespanMax),
            ("marriageAgeMin", settings.MarriageAgeMin),
            ("marriageAgeMax", settings.MarriageAgeMax),
            ("marryPercent", settings.MarryPercent),
            ("childDeathPercent", settings.ChildDeathPercent),
            ("outOfWedlockPercent", settings.OutOfWedlockPercent),
            ("adoptionPercent", settings.AdoptionPercent),
            ("yearsBetweenChildrenMin", settings.YearsBetweenChildrenMin),
            ("yearsBetweenChildrenMax", settings.YearsBetweenChildrenMax),
            ("lastChildAge", settings.LastChildAge),
        };
    }

    // The numbers of one preset; a missing or wrong number takes the Medieval value.
    private static LineageSettings ReadSettings(JsonObject preset)
    {
        LineageSettings start = LineageSettings.Medieval;
        return new LineageSettings
        {
            Generations = NumberOf(preset, "generations", start.Generations),
            ChildrenMin = NumberOf(preset, "childrenMin", start.ChildrenMin),
            ChildrenMax = NumberOf(preset, "childrenMax", start.ChildrenMax),
            LifespanMin = NumberOf(preset, "lifespanMin", start.LifespanMin),
            LifespanMax = NumberOf(preset, "lifespanMax", start.LifespanMax),
            MarriageAgeMin = NumberOf(preset, "marriageAgeMin", start.MarriageAgeMin),
            MarriageAgeMax = NumberOf(preset, "marriageAgeMax", start.MarriageAgeMax),
            MarryPercent = NumberOf(preset, "marryPercent", start.MarryPercent),
            ChildDeathPercent = NumberOf(preset, "childDeathPercent", start.ChildDeathPercent),
            OutOfWedlockPercent = NumberOf(preset, "outOfWedlockPercent", start.OutOfWedlockPercent),
            AdoptionPercent = NumberOf(preset, "adoptionPercent", start.AdoptionPercent),
            YearsBetweenChildrenMin = NumberOf(preset, "yearsBetweenChildrenMin", start.YearsBetweenChildrenMin),
            YearsBetweenChildrenMax = NumberOf(preset, "yearsBetweenChildrenMax", start.YearsBetweenChildrenMax),
            LastChildAge = NumberOf(preset, "lastChildAge", start.LastChildAge),
        }.Checked();
    }

    // A whole number field, or the fallback when missing or not a whole number.
    private static int NumberOf(JsonObject item, string field, int fallback)
    {
        JsonNode? node = item[field];
        if (node != null && node.GetValueKind() == JsonValueKind.Number && node.AsValue().TryGetValue(out int read))
        {
            return read;
        }

        return fallback;
    }

    private static JsonObject ParseRoot(string text)
    {
        JsonDocumentOptions parseOptions = new JsonDocumentOptions { AllowDuplicateProperties = false };
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(text, nodeOptions: null, documentOptions: parseOptions);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("The file is not valid JSON text: " + error.Message);
        }

        if (root == null || root.GetValueKind() != JsonValueKind.Object)
        {
            throw new InvalidDataException("This is not a file of lineage presets (it must start with '{').");
        }

        return root.AsObject();
    }

    private static void CheckVersion(string? version)
    {
        string[] parts = (version ?? "").Split('.');
        if (parts.Length != 2 || !int.TryParse(parts[0], out int major))
        {
            throw new InvalidDataException("The file's \"formatVersion\" is missing or not like \"1.0\".");
        }

        if (major > CurrentMajor)
        {
            throw new InvalidDataException("This file of lineage presets was made by a newer version of Worldbuilder (layout " + version + "): update the app to read it.");
        }
    }

    // The text of a JSON string, or null for anything else.
    private static string? TextOf(JsonNode? node)
    {
        if (node == null || node.GetValueKind() != JsonValueKind.String)
        {
            return null;
        }

        return node.GetValue<string>();
    }
}
