// AppPreferencesText.cs (subset 3.3 Interface)
//
// WHAT: the app's settings written as the text of their file, and read
// back. Example:
//   {
//     "format": "worldbuilder-settings",
//     "formatVersion": "1.1",
//     "theme": "dark", "toolNames": true, "splash": true,
//     "startWith": "LastMap", "autosaveMinutes": 2,
//     "lookForUpdates": true, "skippedVersion": "",
//     "keys": { "Tool.Draw": "Ctrl+D" },
//     "recentMaps": [ "C:\\Maps\\Europe.map.json" ]
//   }
// The file itself is written by the app host (subset 4.3).
//
// READING IS LENIENT: a missing or wrong field takes its usual value, so a
// file touched by hand never stops the app. A file of another kind, or of a
// newer MAJOR version, is refused with the reason (it is then copied aside).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The app's settings as text (see the file header).</summary>
public static class AppPreferencesText
{
    /// <summary>The marker written in the file.</summary>
    public const string FormatMarker = "worldbuilder-settings";

    /// <summary>The layout version this app writes ("major.minor").</summary>
    public const string CurrentVersion = "1.1";

    /// <summary>Writes the settings.</summary>
    /// <param name="preferences">The settings.</param>
    /// <returns>The JSON text.</returns>
    public static string Write(AppPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        JsonObject keys = new JsonObject();
        foreach (KeyValuePair<string, string> entry in preferences.Keys)
        {
            keys[entry.Key] = entry.Value;
        }

        JsonArray recent = new JsonArray();
        foreach (string path in preferences.RecentMaps)
        {
            recent.Add(JsonValue.Create(path));
        }

        JsonObject file = new JsonObject
        {
            ["format"] = FormatMarker,
            ["formatVersion"] = CurrentVersion,
            ["theme"] = preferences.Theme,
            ["toolNames"] = preferences.ToolNames,
            ["splash"] = preferences.Splash,
            ["startWith"] = preferences.StartWith.ToString(),
            ["autosaveMinutes"] = preferences.AutosaveMinutes,
            ["lookForUpdates"] = preferences.LookForUpdates,
            ["skippedVersion"] = preferences.SkippedVersion,
            ["keys"] = keys,
            ["recentMaps"] = recent,
        };
        return file.ToJsonString(new JsonSerializerOptions { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    /// <summary>Reads the settings.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="InvalidDataException">When the text is not a settings file this app can read; the message says why.</exception>
    public static AppPreferences Read(string text)
    {
        JsonObject file = Parse(text);
        if (TextOf(file, "format") != FormatMarker)
        {
            throw new InvalidDataException("it is not a settings file of Worldbuilder");
        }

        if (VersionPart(file, 0) > VersionPartOf(CurrentVersion, 0))
        {
            throw new InvalidDataException("it was made by a newer version of Worldbuilder");
        }

        AppPreferences usual = AppPreferences.Default;
        Dictionary<string, string> keys = new Dictionary<string, string>();
        foreach (KeyValuePair<string, JsonNode?> entry in file["keys"] as JsonObject ?? new JsonObject())
        {
            if (entry.Value is JsonValue value && value.TryGetValue(out string? own))
            {
                keys[entry.Key] = own;
            }
        }

        List<string> recent = new List<string>();
        foreach (JsonNode? entry in file["recentMaps"] as JsonArray ?? new JsonArray())
        {
            if (entry is JsonValue value && value.TryGetValue(out string? path) && path.Length > 0 && recent.Count < AppPreferences.MostRecentMaps)
            {
                recent.Add(path);
            }
        }

        return new AppPreferences
        {
            Theme = TextOf(file, "theme") ?? usual.Theme,
            ToolNames = YesNoOf(file, "toolNames", usual.ToolNames),
            Splash = YesNoOf(file, "splash", usual.Splash),
            StartWith = Enum.TryParse(TextOf(file, "startWith"), out StartMap start) && Enum.IsDefined(start) ? start : usual.StartWith,
            AutosaveMinutes = Math.Clamp(NumberOf(file, "autosaveMinutes", usual.AutosaveMinutes), 1, 60),
            LookForUpdates = YesNoOf(file, "lookForUpdates", usual.LookForUpdates),
            SkippedVersion = TextOf(file, "skippedVersion") ?? usual.SkippedVersion,
            Keys = keys,
            RecentMaps = recent,
        };
    }

    /// <summary>True when a newer app wrote the file: it may hold settings this app does not know.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>True for a higher version number.</returns>
    public static bool IsNewer(string text)
    {
        JsonObject file = Parse(text);
        int major = VersionPart(file, 0);
        int known = VersionPartOf(CurrentVersion, 0);
        return major > known || (major == known && VersionPart(file, 1) > VersionPartOf(CurrentVersion, 1));
    }

    private static JsonObject Parse(string text)
    {
        try
        {
            JsonDocumentOptions options = new JsonDocumentOptions { AllowDuplicateProperties = false };
            return JsonNode.Parse(text, null, options) as JsonObject ?? throw new InvalidDataException("it is not a settings file");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("it is damaged: " + error.Message, error);
        }
    }

    private static string? TextOf(JsonObject file, string field)
    {
        return file[field] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
    }

    private static bool YesNoOf(JsonObject file, string field, bool usual)
    {
        return file[field] is JsonValue value && value.TryGetValue(out bool yes) ? yes : usual;
    }

    private static int NumberOf(JsonObject file, string field, int usual)
    {
        return file[field] is JsonValue value && value.TryGetValue(out int number) ? number : usual;
    }

    // The first (0) or second (1) number of the file's version.
    private static int VersionPart(JsonObject file, int part)
    {
        return VersionPartOf(TextOf(file, "formatVersion") ?? CurrentVersion, part);
    }

    private static int VersionPartOf(string version, int part)
    {
        string[] numbers = version.Split('.');
        return part < numbers.Length && int.TryParse(numbers[part], NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;
    }
}
