// RealWindows.cs
//
// WHAT: reads the real border windows (real line + guide, in km) written by
// Data/extract_real_borders.py, grouped by terrain style.
//
// WHY: the fitting program and the tests both need them; the file format is
// plain JSON so it can be checked by eye.

using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Tools.StyleFitting;

/// <summary>One piece of a real border with the rough guide a person would draw for it.</summary>
/// <param name="Source">Where it comes from, for example "GSHHG full, Brittany".</param>
/// <param name="Real">The real line, in km.</param>
/// <param name="Guide">The guide: the 13 ruler (divider) positions on the real line, in km, with the same two ends.</param>
/// <param name="Spacing">The typical distance between the real line's positions, in km.</param>
public sealed record RealWindow(string Source, List<Position> Real, List<Position> Guide, double Spacing);

/// <summary>Reads real-borders.json (see the file header).</summary>
public static class RealWindows
{
    /// <summary>Reads the file.</summary>
    /// <param name="path">The path of real-borders.json.</param>
    /// <returns>The windows of each style, by style name.</returns>
    public static Dictionary<string, List<RealWindow>> Read(string path)
    {
        Dictionary<string, List<RealWindow>> result = new Dictionary<string, List<RealWindow>>();
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        foreach (JsonProperty style in document.RootElement.GetProperty("windows").EnumerateObject())
        {
            List<RealWindow> windows = new List<RealWindow>();
            foreach (JsonElement window in style.Value.EnumerateArray())
            {
                List<Position> real = ReadLine(window.GetProperty("real"));
                List<Position> guide = ReadLine(window.GetProperty("guide"));
                windows.Add(new RealWindow(window.GetProperty("source").GetString() ?? "", real, guide, LineStatistics.MedianSpacing(real)));
            }

            result.Add(style.Name, windows);
        }

        return result;
    }

    private static List<Position> ReadLine(JsonElement array)
    {
        List<Position> line = new List<Position>();
        foreach (JsonElement pair in array.EnumerateArray())
        {
            line.Add(new Position(pair[0].GetDouble(), pair[1].GetDouble()));
        }

        return line;
    }
}
