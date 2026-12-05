// ExportNames.cs (subset 3.3 Interface)
//
// WHAT: the file name suggested when exporting, made from the map's file
// name, the map mode and the date. Example: "Europe - Culture - Year 1066.png".
// Characters that Windows or macOS refuse in file names (\ / : * ? " < > |)
// become "-"; a name Windows keeps for devices (CON, NUL, COM1...) gets
// " map" added; a very long name is cut to MostCharacters.
//
// WHY: a friend exporting one picture per date ends up with a folder of
// pictures; names that say which map, mode and date they show keep them
// apart without opening each one.

using System;
using System.Collections.Generic;
using System.Text;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Suggests export file names (see the file header).</summary>
public static class ExportNames
{
    /// <summary>The longest name suggested, ending included (Windows refuses paths over 260 characters by default).</summary>
    public const int MostCharacters = 150;

    // Names Windows keeps for devices, whatever ending follows them.
    private static readonly HashSet<string> DeviceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>The suggested file name of an export.</summary>
    /// <param name="mapPath">The map's file path, or null when it was never saved.</param>
    /// <param name="modeName">The map mode's name, for example "Culture".</param>
    /// <param name="dateLabel">The date's label, or "" when the map has no dates.</param>
    /// <param name="svg">True for ".svg", false for ".png".</param>
    /// <returns>For example "Europe - Culture - Year 1066.png".</returns>
    public static string Suggest(string? mapPath, string modeName, string dateLabel, bool svg)
    {
        ArgumentNullException.ThrowIfNull(modeName);
        ArgumentNullException.ThrowIfNull(dateLabel);
        List<string> parts = new List<string> { MapName(mapPath) };
        if (modeName.Length > 0)
        {
            parts.Add(modeName);
        }

        if (dateLabel.Length > 0)
        {
            parts.Add(dateLabel);
        }

        string name = Safe(string.Join(" - ", parts));
        if (name.Length > MostCharacters - 4)
        {
            name = Safe(name.Substring(0, MostCharacters - 4));
        }

        return name + (svg ? ".svg" : ".png");
    }

    /// <summary>A text made usable as a file name on Windows and macOS.</summary>
    /// <param name="text">Any text.</param>
    /// <returns>The text with refused characters replaced by "-", without spaces or dots at its ends; "Map" when nothing is left;
    /// "NUL map" for a device name such as "NUL".</returns>
    public static string Safe(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder safe = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            bool refused = c < ' ' || c == '\\' || c == '/' || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|';
            safe.Append(refused ? '-' : c);
        }

        // Windows drops a dot or space at the end of a name without saying so.
        string result = safe.ToString().Trim().Trim('.').Trim();
        if (result.Length == 0)
        {
            return "Map";
        }

        return DeviceNames.Contains(result) ? result + " map" : result;
    }

    // "Europe" from ".../Europe.map.json" or ".../Europe.map.json.gz"; "Map" when there is no file yet.
    private static string MapName(string? mapPath)
    {
        if (mapPath == null)
        {
            return "Map";
        }

        string name = System.IO.Path.GetFileName(mapPath);
        foreach (string ending in new[] { ".gz", ".json", ".map" })
        {
            if (name.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - ending.Length);
            }
        }

        return name;
    }
}
