// GuideFrame.cs
//
// WHAT: the guide line (the rough line the user drew) seen as a "ruler":
// for a distance s along the guide and a sideways distance t, it gives the
// map position s along and t to the side. Styles first shape a line in
// these (s, t) terms, as if the guide were straight, and the frame bends
// the result back onto the real guide.
//
// WHY: it lets each style be written once for a straight line, whatever
// shape the user drew.
//
// Sides: t > 0 is on the RIGHT of the guide when one walks along it as
// drawn on screen (the map's y axis points down, like the screen's). The
// coast styles put land on that side.
//
// Smoothing: a hand-drawn guide has corners. If sideways offsets used the
// exact corner directions, offsets would fold over at every inner corner.
// So the sideways direction at each place is taken from a stretch of the
// guide around it (a moving average of the direction), which turns smoothly.
//
// Ends: Envelope(s) is 0 at both ends and 1 in the middle, so styles can
// fade their wiggles to nothing where the border meets other borders
// (design document section 4: junctions stay fixed).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>
/// An evenly spaced copy of a guide line with a smooth sideways direction
/// at every sample. Example: for the guide (0,0)-(100,0), Map(50, 10) is (50, 10).
/// </summary>
public sealed class GuideFrame
{
    // Part of the length at each end where the envelope rises from 0 to 1.
    private const double FadeFraction = 0.12;

    private readonly Position[] samples;
    private readonly Position[] sideways;  // unit vectors pointing right

    /// <summary>Builds the frame.</summary>
    /// <param name="guide">The guide, at least 2 positions, not all at one place.</param>
    /// <param name="sampleCount">Number of equal steps along the guide, at least 2.</param>
    /// <exception cref="ArgumentException">Too few positions or steps, or a guide of length 0.</exception>
    /// <param name="bends">Leave out to count the guide's bends (GuideBends); give it to keep
    /// the count of the guide this one was made from (a rounded copy, FittedStyle.RoundedFrame).</param>
    public GuideFrame(IReadOnlyList<Position> guide, int sampleCount, int? bends = null)
    {
        ArgumentNullException.ThrowIfNull(guide);
        if (guide.Count < 2 || sampleCount < 2)
        {
            throw new ArgumentException("A guide needs at least 2 positions and 2 steps.", nameof(guide));
        }

        double length = 0;
        for (int i = 1; i < guide.Count; i++)
        {
            length += SegmentMath.Distance(guide[i - 1], guide[i]);
        }

        if (!(length > 0) || double.IsInfinity(length))
        {
            throw new ArgumentException("The guide has no length.", nameof(guide));
        }

        Length = length;
        Start = guide[0];
        End = guide[guide.Count - 1];
        IsClosed = Start == End;
        StepLength = length / sampleCount;
        samples = Resample(guide, sampleCount, StepLength);
        Bends = bends ?? GuideBends.Count(guide, length);
        sideways = SmoothSideways(samples, IsClosed);
    }

    /// <summary>
    /// How many straight pieces the guide has, ignoring small wobbles
    /// (GuideBends.Count): 1 for a straight guide, more for a guide that
    /// already follows the big shape of the border. Fitted styles use it to
    /// add the big shapes a coarse guide leaves out (FittedStyle.CoarseOffset).
    /// Part of every fitted style's recipe: never change how it is counted.
    /// </summary>
    public int Bends { get; }

    /// <summary>Total length of the guide.</summary>
    public double Length { get; }

    /// <summary>Distance between two neighbouring samples.</summary>
    public double StepLength { get; }

    /// <summary>Number of steps (the samples are this plus 1).</summary>
    public int StepCount
    {
        get { return samples.Length - 1; }
    }

    /// <summary>The guide's first position (kept exactly).</summary>
    public Position Start { get; }

    /// <summary>The guide's last position (kept exactly).</summary>
    public Position End { get; }

    /// <summary>True when the guide ends where it starts (an island's coast, for example).</summary>
    public bool IsClosed { get; }

    /// <summary>The map position at distance s along the guide, moved t to the right.</summary>
    /// <param name="s">Distance along the guide; clamped to 0 .. Length.</param>
    /// <param name="t">Sideways distance; positive is to the right.</param>
    /// <returns>A map position.</returns>
    public Position Map(double s, double t)
    {
        Position place = AlongAt(s, samples);
        Position right = AlongAt(s, sideways);
        return new Position(place.X + (right.X * t), place.Y + (right.Y * t));
    }

    /// <summary>The smooth sideways (rightward) unit direction at distance s.</summary>
    /// <param name="s">Distance along the guide; clamped to 0 .. Length.</param>
    /// <returns>A vector of length about 1.</returns>
    public Position RightAt(double s)
    {
        return AlongAt(s, sideways);
    }

    /// <summary>0 at both ends of the guide, 1 away from them, a smooth rise in between.</summary>
    /// <param name="s">Distance along the guide.</param>
    /// <returns>A value from 0 to 1.</returns>
    public double Envelope(double s)
    {
        double u = s / Length;
        return PlainMath.SmoothStep(0, FadeFraction, u) * PlainMath.SmoothStep(0, FadeFraction, 1 - u);
    }

    // Linear interpolation in a list of evenly spaced values.
    private Position AlongAt(double s, Position[] values)
    {
        double steps = PlainMath.Clamp(s / StepLength, 0, values.Length - 1);
        int i = (int)Math.Floor(steps);
        if (i >= values.Length - 1)
        {
            return values[values.Length - 1];
        }

        return SegmentMath.PointAt(values[i], values[i + 1], steps - i);
    }

    // Positions every "step" along the guide, first and last kept exactly.
    private static Position[] Resample(IReadOnlyList<Position> guide, int count, double step)
    {
        Position[] result = new Position[count + 1];
        result[0] = guide[0];
        result[count] = guide[guide.Count - 1];
        int segment = 0;
        double segmentStart = 0;  // distance along the guide where "segment" begins
        for (int k = 1; k < count; k++)
        {
            double wanted = k * step;
            double segmentLength = SegmentMath.Distance(guide[segment], guide[segment + 1]);
            while (segmentStart + segmentLength < wanted && segment < guide.Count - 2)
            {
                segmentStart += segmentLength;
                segment++;
                segmentLength = SegmentMath.Distance(guide[segment], guide[segment + 1]);
            }

            double t = segmentLength > 0 ? PlainMath.Clamp((wanted - segmentStart) / segmentLength, 0, 1) : 0;
            result[k] = SegmentMath.PointAt(guide[segment], guide[segment + 1], t);
        }

        return result;
    }

    // The rightward direction at each sample, averaged over about a tenth of
    // the line on each side (wrapping round for a closed guide).
    private static Position[] SmoothSideways(Position[] points, bool closed)
    {
        int last = points.Length - 1;
        int reach = Math.Max(1, last / 20);
        Position[] result = new Position[points.Length];
        for (int i = 0; i <= last; i++)
        {
            Position ahead = PointAtIndex(points, i + reach, closed);
            Position behind = PointAtIndex(points, i - reach, closed);
            double dx = ahead.X - behind.X;
            double dy = ahead.Y - behind.Y;
            double size = Math.Sqrt((dx * dx) + (dy * dy));
            if (size == 0)
            {
                // Degenerate (for example a guide that doubles back on
                // itself exactly): fall back to the neighbouring direction.
                result[i] = i > 0 ? result[i - 1] : new Position(0, 1);
                continue;
            }

            // Walking along (dx, dy) with y pointing down, the right-hand
            // side is (-dy, dx).
            result[i] = new Position(-dy / size, dx / size);
        }

        return result;
    }

    private static Position PointAtIndex(Position[] points, int index, bool closed)
    {
        int last = points.Length - 1;
        if (closed)
        {
            // Index "last" and index 0 are the same place on a closed guide.
            int wrapped = ((index % last) + last) % last;
            return points[wrapped];
        }

        return points[Math.Clamp(index, 0, last)];
    }
}
