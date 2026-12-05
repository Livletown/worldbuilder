// MapFingerprint.cs
//
// WHAT: turns a whole map (points, borders, provinces) into one text, so
// two maps can be compared with a single Assert.Equal.
//
// WHY: undo must give back EXACTLY the map that was there before. Comparing
// every field of every element by hand in each test would be long and easy
// to get wrong; a text holding all of them, sorted by ID, is simple.

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Tests.EditingTests;

/// <summary>A text describing every element of a map (see the file header).</summary>
internal static class MapFingerprint
{
    /// <summary>The text of a map: one line per element, sorted by ID.</summary>
    public static string Of(ProvinceMap map)
    {
        return Of(map.Points, map.Borders, map.Provinces);
    }

    /// <summary>The text of a set of elements: one line per element, sorted by ID.</summary>
    public static string Of(IEnumerable<MapPoint> points, IEnumerable<Border> borders, IEnumerable<Province> provinces)
    {
        List<string> lines = new List<string>();
        foreach (MapPoint point in points)
        {
            lines.Add("P " + point.Id + " " + Text(point.Position));
        }

        foreach (Border border in borders)
        {
            StringBuilder line = new StringBuilder("B " + border.Id + " " + border.StartPointId + " " + border.EndPointId);
            foreach (Position position in border.InnerLine)
            {
                line.Append(' ').Append(Text(position));
            }

            lines.Add(line.ToString());
        }

        foreach (Province province in provinces)
        {
            StringBuilder line = new StringBuilder("V " + province.Id + " '" + province.Name + "'");
            foreach (ProvinceRing ring in province.Rings)
            {
                line.Append(" |");
                foreach (BorderStep step in ring.Steps)
                {
                    line.Append(' ').Append(step.Reversed ? "-" : "+").Append(step.BorderId);
                }
            }

            lines.Add(line.ToString());
        }

        lines.Sort(string.CompareOrdinal);
        return string.Join("\n", lines);
    }

    // "R" keeps every digit, so two positions only look equal if they are.
    private static string Text(Position position)
    {
        return position.X.ToString("R", CultureInfo.InvariantCulture) + "," + position.Y.ToString("R", CultureInfo.InvariantCulture);
    }
}
