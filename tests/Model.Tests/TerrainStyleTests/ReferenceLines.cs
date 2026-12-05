// ReferenceLines.cs
//
// WHAT: reads References/reference-lines.json: real coastlines and borders
// (Natural Earth 1:10m, public domain), three per terrain style.
//
// WHY: the style lab compares each style with real places (design
// document, step 5); the file and the script that made it
// (extract_references.py) sit beside this file.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

/// <summary>One real reference line.</summary>
/// <param name="Style">The terrain style it illustrates, for example "mountain".</param>
/// <param name="Name">Where it is, for example "France and Spain (Pyrenees)".</param>
/// <param name="Points">Positions in kilometres, y pointing north.</param>
public sealed record ReferenceLine(string Style, string Name, List<Position> Points);

/// <summary>Loads the reference lines (see the file header).</summary>
public static class ReferenceLines
{
    /// <summary>All reference lines, in file order.</summary>
    public static List<ReferenceLine> Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TerrainStyleTests", "References", "reference-lines.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        List<ReferenceLine> result = new List<ReferenceLine>();
        foreach (JsonElement line in document.RootElement.GetProperty("lines").EnumerateArray())
        {
            List<Position> points = new List<Position>();
            foreach (JsonElement pair in line.GetProperty("points").EnumerateArray())
            {
                points.Add(new Position(pair[0].GetDouble(), pair[1].GetDouble()));
            }

            result.Add(new ReferenceLine(line.GetProperty("style").GetString()!, line.GetProperty("name").GetString()!, points));
        }

        return result;
    }
}
