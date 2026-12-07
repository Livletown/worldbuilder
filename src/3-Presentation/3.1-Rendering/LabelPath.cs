// LabelPath.cs
//
// WHAT: lays the letters of one name along its path: each letter is put at
// its distance along the path, turned to follow the path there, and scaled
// to the name's size. Example: the 8 letters of "CATHOLIC" become 8 small
// moves-and-turns ("matrices") from the letter shapes to the map.
//
// HOW: the name is centred on the path: it starts at (path length - name
// length) / 2. A letter's direction is taken from a point half a letter
// before it to a point half a letter after it, so letters turn smoothly
// even where the path has corners. A name a little longer than its path
// (when the look's size is above 1) goes on straight past the path's ends.
// No angle is ever computed: a turn is written with the direction's two
// parts (x, y) directly, as a rotation matrix (any linear algebra book).

using System;
using System.Collections.Generic;
using Avalonia;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Lays a name's letters along its path (see the file header).</summary>
internal static class LabelPath
{
    /// <summary>Lays out one placed name.</summary>
    /// <param name="label">The name, its path and its final size (from MapLabeller).</param>
    /// <param name="letterSpacing">Extra space between letters, as a share of the font size.</param>
    /// <param name="letters">The letters of the font.</param>
    /// <returns>The name, ready to draw.</returns>
    public static DrawnName Lay(PlacedLabel label, double letterSpacing, LabelLetters letters)
    {
        double size = label.Placement.Size;
        double scale = size / LabelLetters.MadeSize;
        List<string> parts = LabelLetters.Split(label.Text);
        double[] lengths = Lengths(label.Placement.Path);
        double pathLength = lengths[^1];
        double nameLength = size * letters.WidthPerSize(label.Text, letterSpacing);
        double along = (pathLength - nameLength) / 2;

        // Where the name begins, and its direction there: a flag (format
        // 1.20) is drawn just before it (NameLabelFlags.cs).
        Position start = PointAt(label.Placement.Path, lengths, along);
        (double startX, double startY) = Direction(start, PointAt(label.Placement.Path, lengths, along + (size * 0.5)));

        List<PlacedLetter> placed = new List<PlacedLetter>();
        List<Position> corners = new List<Position>();
        foreach (string part in parts)
        {
            LabelLetters.Letter letter = letters.Get(part);
            double width = letter.Width * scale;
            double middle = along + (width / 2);
            if (letter.Shape != null)
            {
                Position at = PointAt(label.Placement.Path, lengths, middle);
                Position before = PointAt(label.Placement.Path, lengths, middle - Math.Max(width / 2, size * 0.2));
                Position after = PointAt(label.Placement.Path, lengths, middle + Math.Max(width / 2, size * 0.2));
                (double tx, double ty) = Direction(before, after);

                // Scale, then turn by (tx, ty), then move to 'at'.
                Matrix where = new Matrix(scale * tx, scale * ty, -scale * ty, scale * tx, at.X, at.Y);
                placed.Add(new PlacedLetter(letter.Shape, where));
                corners.Add(at);
            }

            along += width + (letterSpacing * size);
        }

        BoundingBox box = corners.Count == 0
            ? BoundingBox.Around(label.Placement.Path).Grow(size)
            : BoundingBox.Around(corners).Grow(size);
        return new DrawnName(placed, size, box) { Key = label.Key, Start = start, StartDirection = new Position(startX, startY) };
    }

    // The distance along the path to each of its positions (0 at the first).
    private static double[] Lengths(IReadOnlyList<Position> path)
    {
        double[] lengths = new double[path.Count];
        for (int i = 1; i < path.Count; i++)
        {
            lengths[i] = lengths[i - 1] + Distance(path[i - 1], path[i]);
        }

        return lengths;
    }

    // The point at a distance along the path; before the start or after the
    // end, the first or last piece is continued in a straight line.
    private static Position PointAt(IReadOnlyList<Position> path, double[] lengths, double along)
    {
        int piece = 1;
        while (piece < path.Count - 1 && lengths[piece] < along)
        {
            piece++;
        }

        Position a = path[piece - 1];
        Position b = path[piece];
        double pieceLength = lengths[piece] - lengths[piece - 1];
        if (pieceLength <= 0)
        {
            return a;
        }

        double t = (along - lengths[piece - 1]) / pieceLength;
        return new Position(a.X + ((b.X - a.X) * t), a.Y + ((b.Y - a.Y) * t));
    }

    // The unit direction from one point to another ((1, 0) when they are the same).
    private static (double X, double Y) Direction(Position from, Position to)
    {
        double length = Distance(from, to);
        if (length <= 0)
        {
            return (1, 0);
        }

        return ((to.X - from.X) / length, (to.Y - from.Y) / length);
    }

    private static double Distance(Position a, Position b)
    {
        return Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Y - a.Y) * (b.Y - a.Y)));
    }
}
