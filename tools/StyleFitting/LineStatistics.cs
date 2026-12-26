// LineStatistics.cs
//
// WHAT: the "moments" of a border: thirteen numbers that describe its shape
// compared with its rough guide, all without units (lengths divided by the
// guide's length), so a 30 km Breton coast and a 100 km Norwegian one can
// be compared:
//   0-5  detail per zoom scale: log of the line's length measured with a
//        ruler of 1/8, 1/16 ... 1/256 of the guide, divided by the guide's
//        length (L. F. Richardson's divider method, 1961). How fast it grows
//        when the ruler shrinks is the fractal dimension;
//   6-7  turning angles: the average turn between ruler steps of 1/32 of the
//        guide, and the share of turns sharper than a right angle (hairpins
//        at the tips of fjords and meanders);
//   8-10 distance from the guide: the median, the 90th percentile and the
//        largest distance of the line from its guide (inlet depth, lobes);
//   11   flat tops ("square" shapes, the project owner, 5 Dec 2026): the share of the
//        line that is more than half as far from the guide as its farthest
//        point; a pointed bump (a "triangle") has little, a block-shaped
//        headland much;
//   12   square corners: the share of turns between ruler steps of 1/16
//        of the guide that lie between 60 and 120 degrees.
//
// WHY: the method of simulated moments (D. McFadden, Econometrica 1989)
// fits a random generator by making the AVERAGE of these numbers over many
// generated borders equal their average over real borders. A real border
// cannot be reproduced point by point, but its statistics can.
//
// A moment is NaN (not a number: "not measurable") when the data is too
// coarse for it: a ruler must be at least twice the data's typical spacing.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Tools.StyleFitting;

/// <summary>Shape statistics of a border against its guide (see the file header).</summary>
public static class LineStatistics
{
    /// <summary>The names of the moments, in order, for reports.</summary>
    public static readonly string[] Names =
    {
        "length at 1/8", "length at 1/16", "length at 1/32", "length at 1/64", "length at 1/128", "length at 1/256",
        "mean turn", "sharp turns", "distance median", "distance 90%", "distance max",
        "flat tops", "square corners",
    };

    /// <summary>How many moments there are.</summary>
    public static int Count
    {
        get { return Names.Length; }
    }

    /// <summary>Measures a line against its guide.</summary>
    /// <param name="line">The border.</param>
    /// <param name="guide">Its rough guide.</param>
    /// <param name="spacing">The typical distance between the data's positions (moments needing a finer ruler are NaN).</param>
    /// <returns>The moments (Count values; NaN where not measurable).</returns>
    public static double[] Measure(IReadOnlyList<Position> line, IReadOnlyList<Position> guide, double spacing)
    {
        double g = LengthOf(guide);
        double[] m = new double[Count];
        for (int k = 0; k < 6; k++)
        {
            double ruler = g / (8 << k);
            m[k] = ruler >= 2 * spacing ? Math.Log(DividerLength(line, ruler) / g) : double.NaN;
        }

        double turnRuler = g / 32;
        if (turnRuler >= 2 * spacing)
        {
            List<Position> steps = DividerPositions(line, turnRuler);
            (m[6], m[7]) = Turns(steps);
        }
        else
        {
            m[6] = double.NaN;
            m[7] = double.NaN;
        }

        double cornerRuler = g / 16;
        m[12] = cornerRuler >= 2 * spacing ? SquareCorners(DividerPositions(line, cornerRuler)) : double.NaN;

        List<double> distances = new List<double>();
        foreach (Position p in DividerPositions(line, Math.Max(g / 512, spacing)))
        {
            distances.Add(DistanceToLine(guide, p) / g);
        }

        distances.Sort();
        m[8] = distances[distances.Count / 2];
        m[9] = distances[(int)(distances.Count * 0.9)];
        m[10] = distances[distances.Count - 1];
        int far = 0;
        foreach (double d in distances)
        {
            far += d > 0.5 * m[10] ? 1 : 0;
        }

        m[11] = far / (double)distances.Count;
        return m;
    }

    /// <summary>The median distance between neighbouring positions of a line.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The median segment length.</returns>
    public static double MedianSpacing(IReadOnlyList<Position> line)
    {
        List<double> lengths = new List<double>();
        for (int i = 1; i < line.Count; i++)
        {
            lengths.Add(SegmentMath.Distance(line[i - 1], line[i]));
        }

        lengths.Sort();
        return lengths[lengths.Count / 2];
    }

    /// <summary>The length of a line.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The sum of its segment lengths.</returns>
    public static double LengthOf(IReadOnlyList<Position> line)
    {
        double length = 0;
        for (int i = 1; i < line.Count; i++)
        {
            length += SegmentMath.Distance(line[i - 1], line[i]);
        }

        return length;
    }

    // The divider length: steps of the ruler times the ruler, plus the last bit to the end.
    private static double DividerLength(IReadOnlyList<Position> line, double ruler)
    {
        List<Position> steps = DividerPositions(line, ruler);
        return ((steps.Count - 1) * ruler) + SegmentMath.Distance(steps[steps.Count - 1], line[line.Count - 1]);
    }

    // Walks a ruler of fixed length along the line: from the current
    // position, the next is where the line first gets "ruler" away from it.
    private static List<Position> DividerPositions(IReadOnlyList<Position> line, double ruler)
    {
        List<Position> steps = new List<Position> { line[0] };
        Position current = line[0];
        int i = 0;
        double t = 0;
        while (i < line.Count - 1)
        {
            Position a = line[i];
            Position b = line[i + 1];
            if (TryCircleExit(current, ruler, a, b, t, out double exit))
            {
                current = SegmentMath.PointAt(a, b, exit);
                steps.Add(current);
                t = exit;
            }
            else
            {
                i++;
                t = 0;
            }
        }

        return steps;
    }

    // The first t >= from on segment a-b where the distance to the centre
    // becomes the radius (the segment leaves the circle).
    private static bool TryCircleExit(Position centre, double radius, Position a, Position b, double from, out double t)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double fx = a.X - centre.X;
        double fy = a.Y - centre.Y;
        double qa = (dx * dx) + (dy * dy);
        double qb = 2 * ((fx * dx) + (fy * dy));
        double qc = (fx * fx) + (fy * fy) - (radius * radius);
        double disc = (qb * qb) - (4 * qa * qc);
        t = 0;
        if (qa == 0 || disc < 0)
        {
            return false;
        }

        double root = Math.Sqrt(disc);
        double t2 = (-qb + root) / (2 * qa);
        if (t2 > from + 1e-12 && t2 <= 1)
        {
            t = t2;
            return true;
        }

        return false;
    }

    private static (double Mean, double SharpShare) Turns(List<Position> steps)
    {
        double sum = 0;
        int sharp = 0;
        int count = 0;
        for (int i = 1; i + 1 < steps.Count; i++)
        {
            double a1 = Math.Atan2(steps[i].Y - steps[i - 1].Y, steps[i].X - steps[i - 1].X);
            double a2 = Math.Atan2(steps[i + 1].Y - steps[i].Y, steps[i + 1].X - steps[i].X);
            double turn = Math.Abs(Math.IEEERemainder(a2 - a1, 2 * Math.PI));
            sum += turn;
            sharp += turn > Math.PI / 2 ? 1 : 0;
            count++;
        }

        return count == 0 ? (0, 0) : (sum / count, sharp / (double)count);
    }

    // The share of turns between 60 and 120 degrees.
    private static double SquareCorners(List<Position> steps)
    {
        int square = 0;
        int count = 0;
        for (int i = 1; i + 1 < steps.Count; i++)
        {
            double a1 = Math.Atan2(steps[i].Y - steps[i - 1].Y, steps[i].X - steps[i - 1].X);
            double a2 = Math.Atan2(steps[i + 1].Y - steps[i].Y, steps[i + 1].X - steps[i].X);
            double turn = Math.Abs(Math.IEEERemainder(a2 - a1, 2 * Math.PI));
            square += turn > Math.PI / 3 && turn < 2 * Math.PI / 3 ? 1 : 0;
            count++;
        }

        return count == 0 ? 0 : square / (double)count;
    }

    private static double DistanceToLine(IReadOnlyList<Position> line, Position p)
    {
        double best = double.MaxValue;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            best = Math.Min(best, SegmentMath.DistanceToSegment(p, line[i], line[i + 1]));
        }

        return best;
    }
}
