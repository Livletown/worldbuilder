// LineSimplifier.cs
//
// WHAT: makes a border line with fewer positions that still looks the same
// at a given size: every removed position lies closer than a "tolerance"
// to the simplified line.
//
// WHY: design document, "Level of detail": zoomed out, a border of 200
// positions may cover 3 pixels on screen. Drawing all 200 costs time and
// shows nothing more. The renderer (subset 3.1) asks for a simplified line
// whose error is under half a pixel, so the picture does not change.
//
// Algorithm: Douglas and Peucker, "Algorithms for the reduction of the
// number of points required to represent a digitized line or its
// caricature", The Canadian Cartographer 10(2), 1973. Keep the two ends;
// find the position farthest from the segment joining them; if it is
// farther than the tolerance, keep it and repeat on both halves, otherwise
// drop everything in between. Written with a to-do list instead of
// recursion, so a very long line cannot overflow the call stack.
//
// Shared borders stay shared: each border is simplified once, in its own
// direction, and both neighbouring provinces use that same result, so no
// gap can open between them at any zoom.
//
// Plain arithmetic only (CLAUDE.md rule 7): squared distances, no square
// roots, so Windows and macOS keep exactly the same positions.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Douglas-Peucker line simplification (see the file header).</summary>
public static class LineSimplifier
{
    /// <summary>
    /// Returns a line with fewer positions, where every dropped position lies
    /// within <paramref name="tolerance"/> of the new line. The first and last
    /// positions are always kept. A closed line (first equals last) keeps at
    /// least 3 positions, so it still goes round something.
    /// </summary>
    /// <param name="line">The positions, at least 2.</param>
    /// <param name="tolerance">The largest allowed error, 0 or more (0 removes only positions exactly on the line).</param>
    /// <returns>A new list. Example: (0,0) (5,0.1) (10,0) with tolerance 1 gives (0,0) (10,0).</returns>
    /// <exception cref="ArgumentException">When the line has fewer than 2 positions or the tolerance is negative.</exception>
    public static List<Position> Simplify(IReadOnlyList<Position> line, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Count < 2)
        {
            throw new ArgumentException("A line needs at least 2 positions.", nameof(line));
        }

        if (tolerance < 0 || double.IsNaN(tolerance))
        {
            throw new ArgumentException("The tolerance must be 0 or more.", nameof(tolerance));
        }

        bool[] keep = new bool[line.Count];
        keep[0] = true;
        keep[line.Count - 1] = true;

        if (line[0] == line[line.Count - 1] && line.Count > 2)
        {
            // A closed line: the "segment joining the ends" is a single point,
            // so the plain method would happily drop everything. Keep the
            // position farthest from the start, then simplify each half.
            int farthest = FarthestFromPoint(line, line[0]);
            keep[farthest] = true;
            MarkKept(line, 0, farthest, tolerance, keep);
            MarkKept(line, farthest, line.Count - 1, tolerance, keep);
            KeepOneMoreIfTooFew(line, farthest, keep);
        }
        else
        {
            MarkKept(line, 0, line.Count - 1, tolerance, keep);
        }

        List<Position> result = new List<Position>();
        for (int i = 0; i < line.Count; i++)
        {
            if (keep[i])
            {
                result.Add(line[i]);
            }
        }

        return result;
    }

    // The Douglas-Peucker loop between two kept positions (both ends included).
    private static void MarkKept(IReadOnlyList<Position> line, int first, int last, double tolerance, bool[] keep)
    {
        double squaredTolerance = tolerance * tolerance;
        Stack<(int First, int Last)> toDo = new Stack<(int First, int Last)>();
        toDo.Push((first, last));
        while (toDo.Count > 0)
        {
            (int start, int end) = toDo.Pop();
            int farthest = -1;
            double farthestDistance = -1;
            for (int i = start + 1; i < end; i++)
            {
                double distance = SquaredDistanceToSegment(line[i], line[start], line[end]);
                if (distance > farthestDistance)
                {
                    farthest = i;
                    farthestDistance = distance;
                }
            }

            // Strictly farther than the tolerance: a position exactly at the
            // tolerance may go, which is what "within the tolerance" means.
            if (farthest >= 0 && farthestDistance > squaredTolerance)
            {
                keep[farthest] = true;
                toDo.Push((start, farthest));
                toDo.Push((farthest, end));
            }
        }
    }

    // A closed line with only "start, farthest, start" left would be flat.
    // Add the position farthest from the segment start-farthest, if any.
    private static void KeepOneMoreIfTooFew(IReadOnlyList<Position> line, int farthest, bool[] keep)
    {
        int kept = 0;
        foreach (bool k in keep)
        {
            kept += k ? 1 : 0;
        }

        if (kept >= 4)
        {
            return;
        }

        int best = -1;
        double bestDistance = -1;
        for (int i = 1; i < line.Count - 1; i++)
        {
            if (i == farthest)
            {
                continue;
            }

            double distance = SquaredDistanceToSegment(line[i], line[0], line[farthest]);
            if (distance > bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }

        if (best >= 0)
        {
            keep[best] = true;
        }
    }

    private static int FarthestFromPoint(IReadOnlyList<Position> line, Position from)
    {
        int best = 1;
        double bestDistance = -1;
        for (int i = 1; i < line.Count - 1; i++)
        {
            double dx = line[i].X - from.X;
            double dy = line[i].Y - from.Y;
            double distance = (dx * dx) + (dy * dy);
            if (distance > bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>
    /// The squared distance from <paramref name="p"/> to the segment from
    /// <paramref name="a"/> to <paramref name="b"/> (squared, so no square root is needed).
    /// </summary>
    /// <param name="p">The position.</param>
    /// <param name="a">One end of the segment.</param>
    /// <param name="b">The other end (may equal <paramref name="a"/>).</param>
    /// <returns>The squared distance, 0 or more.</returns>
    public static double SquaredDistanceToSegment(Position p, Position a, Position b)
    {
        double abX = b.X - a.X;
        double abY = b.Y - a.Y;
        double apX = p.X - a.X;
        double apY = p.Y - a.Y;
        double lengthSquared = (abX * abX) + (abY * abY);

        // How far along the segment the closest position is, from 0 (at a) to
        // 1 (at b). A segment of length 0 is just the point a.
        double t = 0;
        if (lengthSquared > 0)
        {
            t = ((apX * abX) + (apY * abY)) / lengthSquared;
            t = Math.Clamp(t, 0, 1);
        }

        double dx = apX - (t * abX);
        double dy = apY - (t * abY);
        return (dx * dx) + (dy * dy);
    }
}
