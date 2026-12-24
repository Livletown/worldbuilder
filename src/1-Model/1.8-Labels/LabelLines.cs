// LabelLines.cs
//
// WHAT: names of several lines (0.50.0): a substate's name with its
// attributes under it, such as "Burgundy", then "Monarchy". The lines are
// written in one text, separated by line breaks. MapLabeller places that
// text like any name, using the width and height worked out here; Split then
// cuts the placed name into one name per line, each on its own path.
//
// HOW HIGH: LabelPlacer gives a one-line name of font size S a room of
// 2 x thickness = 2 S / SizePerThickness = 1.33 S. A block of lines is higher
// than that; HeightRatio says how many times, and LabelPlacer then allows
// that many times less size where the region's thickness is the limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Labels;

/// <summary>Measures and cuts names of several lines (see the file header).</summary>
public static class LabelLines
{
    /// <summary>The font size of the lines under the first, as a share of the first line's.</summary>
    public const double LowerLineSize = 0.75;

    // The height one line takes, as a share of its font size (a little air between lines).
    private const double LineHeight = 1.1;

    /// <summary>The width of a text of one or more lines, divided by its first line's font size.</summary>
    /// <param name="text">The text; lines are separated by "\n".</param>
    /// <param name="widthOfLine">The width of one line divided by its own font size.</param>
    /// <returns>The widest line's width.</returns>
    public static double WidthPerSize(string text, Func<string, double> widthOfLine)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(widthOfLine);
        string[] lines = text.Split('\n');
        double widest = widthOfLine(lines[0]);
        for (int i = 1; i < lines.Length; i++)
        {
            widest = Math.Max(widest, widthOfLine(lines[i]) * LowerLineSize);
        }

        return widest;
    }

    /// <summary>How many times higher than the room of one line a text is (1 for one line; about 1.4 for two, 2.1 for three).</summary>
    /// <param name="text">The text; lines are separated by "\n".</param>
    /// <returns>The ratio, 1 or more.</returns>
    public static double HeightRatio(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        double roomOfOneLine = 2 / LabelPlacer.SizePerThickness;
        return Math.Max(1, HeightOf(text.Split('\n').Length) / roomOfOneLine);
    }

    // The height of a block of lines whose first line has size 1.
    private static double HeightOf(int lineCount)
    {
        return LineHeight * (1 + (LowerLineSize * (lineCount - 1)));
    }

    /// <summary>
    /// Cuts a placed name into its lines. Example: "Burgundy\nMonarchy" at
    /// size 80 gives "Burgundy" at size 80 a little higher than the place
    /// found, and "Monarchy" at size 60 a little lower. A one-line name comes back as it is.
    /// </summary>
    /// <param name="label">The placed name.</param>
    /// <returns>One placed name per line, from top to bottom.</returns>
    public static List<PlacedLabel> Split(PlacedLabel label)
    {
        ArgumentNullException.ThrowIfNull(label);
        string[] lines = label.Text.Split('\n');
        if (lines.Length == 1)
        {
            return new List<PlacedLabel> { label };
        }

        double firstSize = label.Placement.Size;
        List<PlacedLabel> split = new List<PlacedLabel>();
        double top = -HeightOf(lines.Length) * firstSize / 2;  // distance below the place found; negative is above
        for (int i = 0; i < lines.Length; i++)
        {
            double size = i == 0 ? firstSize : firstSize * LowerLineSize;
            double middle = top + (size * LineHeight / 2);
            split.Add(new PlacedLabel(label.Key, lines[i], new LabelPlacement(MovedDown(label.Placement.Path, middle), size)));
            top += size * LineHeight;
        }

        return split;
    }

    // The path moved sideways by a distance, towards what is "down" for a
    // reader of the name: each position moves square to the path's direction
    // there. On the map y grows downwards, so for a direction (1, 0) down is (0, 1).
    private static List<Position> MovedDown(IReadOnlyList<Position> path, double distance)
    {
        List<Position> moved = new List<Position>();
        for (int i = 0; i < path.Count; i++)
        {
            Position before = path[Math.Max(0, i - 1)];
            Position after = path[Math.Min(path.Count - 1, i + 1)];
            double dx = after.X - before.X;
            double dy = after.Y - before.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            moved.Add(length > 0
                ? new Position(path[i].X - (dy / length * distance), path[i].Y + (dx / length * distance))
                : path[i]);
        }

        return moved;
    }
}
