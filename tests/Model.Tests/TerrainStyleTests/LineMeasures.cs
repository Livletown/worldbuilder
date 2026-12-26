// LineMeasures.cs
//
// WHAT: three numbers that describe how rough a line is, used to compare
// generated borders with real ones:
//   - sinuosity: length divided by the straight distance between the ends;
//   - fractal dimension: how fast the measured length grows when measured
//     with a shorter ruler (L. F. Richardson's "divider" method, 1961, made
//     famous by B. Mandelbrot, "How long is the coast of Britain?", 1967).
//     1.0 is a smooth line; Norway's coast is about 1.5;
//   - deviation: the largest distance from the straight line between the
//     ends, as a part of that straight distance.
//
// WHY: a style "looks real" is a judgement for the project owner; these numbers are an
// automatic first check that it is at least as rough as its references.
// Test code only, so it may use Math.Log freely.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

/// <summary>Roughness measures of a line (see the file header).</summary>
public sealed record LineMeasures(double Sinuosity, double FractalDimension, double Deviation)
{
    /// <summary>Measures a line.</summary>
    public static LineMeasures Of(IReadOnlyList<Position> line)
    {
        double chord = SegmentMath.Distance(line[0], line[line.Count - 1]);
        double length = 0;
        for (int i = 1; i < line.Count; i++)
        {
            length += SegmentMath.Distance(line[i - 1], line[i]);
        }

        // Rulers of 1/8, 1/16, 1/32 and 1/64 of the straight distance;
        // the dimension is minus the slope of log(steps) against log(ruler).
        double[] logRuler = new double[4];
        double[] logSteps = new double[4];
        for (int k = 0; k < 4; k++)
        {
            double ruler = chord / Math.Pow(2, k + 3);
            logRuler[k] = Math.Log(ruler);
            logSteps[k] = Math.Log(DividerSteps(line, ruler));
        }

        double meanX = (logRuler[0] + logRuler[1] + logRuler[2] + logRuler[3]) / 4;
        double meanY = (logSteps[0] + logSteps[1] + logSteps[2] + logSteps[3]) / 4;
        double top = 0;
        double bottom = 0;
        for (int k = 0; k < 4; k++)
        {
            top += (logRuler[k] - meanX) * (logSteps[k] - meanY);
            bottom += (logRuler[k] - meanX) * (logRuler[k] - meanX);
        }

        double deviation = 0;
        foreach (Position p in line)
        {
            deviation = Math.Max(deviation, SegmentMath.DistanceToSegment(p, line[0], line[line.Count - 1]));
        }

        return new LineMeasures(length / chord, -top / bottom, deviation / chord);
    }

    // Walks a ruler of fixed length along the line: from the current
    // position, the next one is where the line first gets "ruler" away.
    private static double DividerSteps(IReadOnlyList<Position> line, double ruler)
    {
        Position current = line[0];
        int next = 1;
        int steps = 0;
        while (true)
        {
            while (next < line.Count && SegmentMath.Distance(current, line[next]) < ruler)
            {
                next++;
            }

            if (next == line.Count)
            {
                break;
            }

            // Where the circle of radius "ruler" round current meets segment next-1 .. next.
            Position a = line[next - 1];
            Position b = line[next];
            double dx = b.X - a.X;
            double dy = b.Y - a.Y;
            double fx = a.X - current.X;
            double fy = a.Y - current.Y;
            double qa = (dx * dx) + (dy * dy);
            double qb = 2 * ((fx * dx) + (fy * dy));
            double qc = (fx * fx) + (fy * fy) - (ruler * ruler);
            double t = (-qb + Math.Sqrt(Math.Max((qb * qb) - (4 * qa * qc), 0))) / (2 * qa);
            current = new Position(a.X + (t * dx), a.Y + (t * dy));
            steps++;
        }

        return steps + (SegmentMath.Distance(current, line[line.Count - 1]) / ruler);
    }
}
