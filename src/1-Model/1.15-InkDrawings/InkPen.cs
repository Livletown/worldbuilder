// InkPen.cs
//
// WHAT: the drawing hand used by every symbol of this subset: it collects
// strokes (InkStroke.cs) and knows the few gestures of an old engraver: a
// line, a smooth curve, a filled shape, and rows of short parallel lines
// for the shaded side ("hatching").
//
// UNITS: a symbol is drawn 1 unit wide, standing on the point (0, 0); x goes
// right and y goes DOWN, as on the map, so a mountain's top has a negative
// y. Symbols always stand upright, towards the north of the map.
//
// WHY RANDOM: two hills engraved by hand are never the same. Every symbol
// has a number (its "variant"); the same number always gives the same
// drawing, so a saved map looks the same tomorrow (SeededRandom, 1.2).
//
// OBSERVED ON OLD MAPS (John Speed, "The Kingdome of China", 1626, and
// Johann Baptist Homann, "Mississipi", about 1720, both looked at in the
// Smithsonian Open Access collection): light comes from the left, the right
// side is hatched with slanted lines that start on a ridge, hills have no
// line under them, and a few loose strokes lie on the ground at the right.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Collects the strokes of one drawing (see the file header).</summary>
public sealed class InkPen
{
    /// <summary>The width of an ordinary line, in drawing units.</summary>
    public const double Thin = 0.009;

    /// <summary>The width of an outline.</summary>
    public const double Thick = 0.017;

    private readonly List<InkStroke> strokes = new List<InkStroke>();
    private readonly SeededRandom random;

    // Where the pen's unit square is placed (see MoveTo).
    private double originX;
    private double originY;
    private double scale = 1;

    /// <summary>Takes a pen for one drawing.</summary>
    /// <param name="variant">The drawing's number: the same number gives the same drawing.</param>
    /// <param name="stream">Separates the kinds of drawing, so hill 3 and tree 3 do not wobble alike.</param>
    public InkPen(int variant, ulong stream)
    {
        random = new SeededRandom(variant, stream);
    }

    /// <summary>The colour of the lines drawn from now on: ink, unless changed.</summary>
    public InkTone LineTone { get; set; } = InkTone.Ink;

    /// <summary>The strokes so far, in painting order.</summary>
    public IReadOnlyList<InkStroke> Strokes
    {
        get { return strokes; }
    }

    /// <summary>
    /// Places what is drawn next: a village is made of houses drawn smaller,
    /// side by side. Lines keep their width, whatever the scale.
    /// </summary>
    /// <param name="x">Where the next unit square stands, horizontally.</param>
    /// <param name="y">Where it stands, vertically.</param>
    /// <param name="newScale">Its size (1 = the whole drawing).</param>
    public void MoveTo(double x, double y, double newScale)
    {
        originX = x;
        originY = y;
        scale = newScale;
    }

    /// <summary>A random number between two values.</summary>
    /// <param name="low">The smallest.</param>
    /// <param name="high">The largest.</param>
    /// <returns>The number.</returns>
    public double Between(double low, double high)
    {
        return random.NextBetween(low, high);
    }

    /// <summary>A line through points given as x, y, x, y...</summary>
    /// <param name="width">The line's width.</param>
    /// <param name="numbers">The points.</param>
    public void Line(double width, params double[] numbers)
    {
        Add(PointsOf(numbers), width, InkTone.None, false);
    }

    /// <summary>A smooth curve through points given as x, y, x, y...</summary>
    /// <param name="width">The line's width.</param>
    /// <param name="numbers">The points.</param>
    public void Curve(double width, params double[] numbers)
    {
        Add(Smooth(PointsOf(numbers), false), width, InkTone.None, false);
    }

    /// <summary>A filled shape with straight sides, points given as x, y, x, y...</summary>
    /// <param name="width">The width of the line round it (0: none).</param>
    /// <param name="fill">What it is filled with.</param>
    /// <param name="numbers">The corners.</param>
    public void Shape(double width, InkTone fill, params double[] numbers)
    {
        Add(PointsOf(numbers), width, fill, true);
    }

    /// <summary>A filled shape with rounded sides, points given as x, y, x, y...</summary>
    /// <param name="width">The width of the line round it (0: none).</param>
    /// <param name="fill">What it is filled with.</param>
    /// <param name="numbers">Points on its edge.</param>
    public void Blob(double width, InkTone fill, params double[] numbers)
    {
        Add(Smooth(PointsOf(numbers), true), width, fill, true);
    }

    /// <summary>A circle, or an ellipse.</summary>
    /// <param name="width">The width of the line round it (0: none).</param>
    /// <param name="fill">What it is filled with.</param>
    /// <param name="x">Its centre, horizontally.</param>
    /// <param name="y">Its centre, vertically.</param>
    /// <param name="radiusX">Half its width.</param>
    /// <param name="radiusY">Half its height.</param>
    public void Ellipse(double width, InkTone fill, double x, double y, double radiusX, double radiusY)
    {
        List<Position> points = new List<Position>();
        const int Corners = 24;
        for (int i = 0; i < Corners; i++)
        {
            double angle = 2 * Math.PI * i / Corners;
            points.Add(new Position(x + (radiusX * Math.Cos(angle)), y + (radiusY * Math.Sin(angle))));
        }

        Add(points, width, fill, true);
    }

    /// <summary>
    /// Hatching: slanted lines from a first curve to a second one, for the
    /// shaded side of a hill. Each line goes a little further along the
    /// second curve than along the first, which slants it.
    /// </summary>
    /// <param name="from">Where the lines start, for example the ridge from top to foot.</param>
    /// <param name="to">Where they end, for example the right side from top to foot.</param>
    /// <param name="count">How many lines, at full size.</param>
    /// <param name="slant">How much further each line ends (0.2 = a fifth of the curve).</param>
    /// <param name="width">The lines' width.</param>
    public void Hatch(IReadOnlyList<Position> from, IReadOnlyList<Position> to, int count, double slant, double width)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        // A hill drawn at half size gets half the lines: they keep their width, so as many would make it black.
        int lines = Math.Max(4, (int)(count * scale));
        for (int i = 0; i < lines; i++)
        {
            double along = (i + 0.4 + Between(-0.15, 0.15)) / lines;
            Position start = PointAlong(from, along);
            Position end = PointAlong(to, Math.Min(1, along + slant));
            double reach = Between(0.7, 0.98);
            double endX = start.X + ((end.X - start.X) * reach);
            double endY = start.Y + ((end.Y - start.Y) * reach);
            double length = Math.Abs(endX - start.X) + Math.Abs(endY - start.Y);
            // The middle sags a little: a wrist draws arcs, not ruler lines.
            Add(new List<Position>
            {
                start,
                new Position(((start.X + endX) / 2) + (0.05 * length), ((start.Y + endY) / 2) - (0.05 * length)),
                new Position(endX, endY),
            }, width, InkTone.None, false);
        }
    }

    /// <summary>Points given as x, y, x, y... turned into a list, each moved a little at random.</summary>
    /// <param name="wobble">The largest move.</param>
    /// <param name="numbers">The points.</param>
    /// <returns>The points.</returns>
    public List<Position> Wobbly(double wobble, params double[] numbers)
    {
        List<Position> points = PointsOf(numbers);
        for (int i = 0; i < points.Count; i++)
        {
            points[i] = new Position(points[i].X + Between(-wobble, wobble), points[i].Y + Between(-wobble, wobble));
        }

        return points;
    }

    /// <summary>Adds a stroke whose points are already a list.</summary>
    /// <param name="points">The points, in drawing units.</param>
    /// <param name="width">The line's width (0: none).</param>
    /// <param name="fill">What it is filled with.</param>
    /// <param name="closed">True to join the last point to the first.</param>
    public void Add(IReadOnlyList<Position> points, double width, InkTone fill, bool closed)
    {
        ArgumentNullException.ThrowIfNull(points);
        List<Position> placed = new List<Position>(points.Count);
        foreach (Position point in points)
        {
            placed.Add(new Position(originX + (point.X * scale), originY + (point.Y * scale)));
        }

        strokes.Add(new InkStroke(placed, width, fill, closed, LineTone));
    }

    /// <summary>
    /// A smooth curve through points: the "Catmull-Rom" curve (E. Catmull and
    /// R. Rom, "A class of local interpolating splines", 1974), cut into
    /// short straight pieces. It passes through every point.
    /// </summary>
    /// <param name="points">The points.</param>
    /// <param name="closed">True for a closed curve.</param>
    /// <returns>More points, on the curve.</returns>
    public static List<Position> Smooth(IReadOnlyList<Position> points, bool closed)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 3)
        {
            return new List<Position>(points);
        }

        const int Pieces = 5;
        List<Position> smooth = new List<Position>();
        int last = closed ? points.Count : points.Count - 1;
        for (int i = 0; i < last; i++)
        {
            Position before = At(points, i - 1, closed);
            Position start = At(points, i, closed);
            Position end = At(points, i + 1, closed);
            Position after = At(points, i + 2, closed);
            for (int piece = 0; piece < Pieces; piece++)
            {
                double t = piece / (double)Pieces;
                smooth.Add(new Position(
                    CatmullRom(before.X, start.X, end.X, after.X, t),
                    CatmullRom(before.Y, start.Y, end.Y, after.Y, t)));
            }
        }

        if (!closed)
        {
            smooth.Add(points[points.Count - 1]);
        }

        return smooth;
    }

    /// <summary>The point a fraction of the way along a list of points (each piece counts the same).</summary>
    /// <param name="points">The points, at least one.</param>
    /// <param name="fraction">From 0 (the first point) to 1 (the last).</param>
    /// <returns>The point.</returns>
    public static Position PointAlong(IReadOnlyList<Position> points, double fraction)
    {
        ArgumentNullException.ThrowIfNull(points);
        double place = Math.Clamp(fraction, 0, 1) * (points.Count - 1);
        int index = Math.Min((int)place, points.Count - 1);
        int next = Math.Min(index + 1, points.Count - 1);
        return SegmentMath.PointAt(points[index], points[next], place - index);
    }

    private static List<Position> PointsOf(double[] numbers)
    {
        List<Position> points = new List<Position>(numbers.Length / 2);
        for (int i = 0; i + 1 < numbers.Length; i += 2)
        {
            points.Add(new Position(numbers[i], numbers[i + 1]));
        }

        return points;
    }

    // The point of a list, going round when closed, stopping at the ends otherwise.
    private static Position At(IReadOnlyList<Position> points, int index, bool closed)
    {
        if (closed)
        {
            return points[(index + points.Count) % points.Count];
        }

        return points[Math.Clamp(index, 0, points.Count - 1)];
    }

    // The Catmull-Rom formula for one coordinate (t from 0, at "start", to 1, at "end").
    private static double CatmullRom(double before, double start, double end, double after, double t)
    {
        double a = 2 * start;
        double b = end - before;
        double c = (2 * before) - (5 * start) + (4 * end) - after;
        double d = (3 * start) - before - (3 * end) + after;
        return 0.5 * (a + (b * t) + (c * t * t) + (d * t * t * t));
    }
}
