// FjordBuilder.cs
//
// WHAT: draws the outline of one fjord: a narrow inlet that starts between
// two "mouth corners" on the coast, winds inland while getting narrower,
// ends in a point, and may have side arms (smaller fjords branching off,
// which may branch once more).
//
// WHY: fjords are the defining shape of a fjord coast (see FjordCoastStyle).
//
// How: a centre line is walked in 20 steps (12 for a side arm), its heading
// bending slowly with smooth noise. The two walls lie half the width to
// each side; the width shrinks to 0 at the tip. The outline is walked the
// way the coast is walked (land on the right): up the right wall, round the
// tip, back down the left wall. A side arm is the same drawing started
// between two neighbouring wall positions, turned away from the fjord.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Builds fjord outlines (see the file header).</summary>
public sealed class FjordBuilder
{
    private readonly SeededRandom random;

    /// <summary>Creates a builder.</summary>
    /// <param name="random">The numbers used for bends, widths and side arms.</param>
    public FjordBuilder(SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        this.random = random;
    }

    /// <summary>
    /// The positions of a fjord's outline, between its two mouth corners
    /// (the corners themselves are not included).
    /// </summary>
    /// <param name="rightCorner">The corner reached first when walking along the coast.</param>
    /// <param name="leftCorner">The corner where the coast continues.</param>
    /// <param name="inland">Unit direction pointing into the land.</param>
    /// <param name="depth">How far inland the fjord reaches (along its winding centre).</param>
    /// <param name="level">0 for a fjord, 1 for a side arm, 2 for an arm of an arm.</param>
    /// <returns>The outline, from just after the right corner to just before the left one.</returns>
    public List<Position> Build(Position rightCorner, Position leftCorner, Position inland, double depth, int level)
    {
        int steps = level == 0 ? 20 : 12;
        Position[] right = new Position[steps];
        Position[] left = new Position[steps];
        Position[] headings = new Position[steps];
        Position tip = BuildWalls(rightCorner, leftCorner, inland, depth / steps, right, left, headings);

        // Side arms: where they start (a wall step) and on which side.
        int armCount = level >= 2 ? 0 : random.NextInt(level == 0 ? 4 : 2);
        int[] armSteps = new int[armCount];
        bool[] armOnRight = new bool[armCount];
        for (int a = 0; a < armCount; a++)
        {
            armSteps[a] = 2 + random.NextInt(Math.Max(1, (steps / 2) - 1));
            armOnRight[a] = random.NextBool();
        }

        List<Position> outline = new List<Position>();
        for (int k = 1; k < steps; k++)
        {
            outline.Add(right[k]);
            AddArms(outline, k, armSteps, armOnRight, right, headings, depth, level, k + 1 < steps ? right[k + 1] : tip);
        }

        outline.Add(tip);
        for (int k = steps - 1; k >= 1; k--)
        {
            Position from = outline[outline.Count - 1];
            AddArmsBefore(outline, k, armSteps, armOnRight, from, left[k], headings, depth, level);
            outline.Add(left[k]);
        }

        return outline;
    }

    // Walks the centre line and fills the two walls and the headings
    // (index 0 is the mouth); returns the tip.
    private Position BuildWalls(Position rightCorner, Position leftCorner, Position inland, double stepLength,
        Position[] right, Position[] left, Position[] headings)
    {
        int steps = right.Length;
        double mouthWidth = SegmentMath.Distance(rightCorner, leftCorner);
        ulong bendKey = random.NextBits();
        double bendOffset = random.NextBetween(0, 10);

        Position centre = SegmentMath.PointAt(rightCorner, leftCorner, 0.5);
        right[0] = rightCorner;
        left[0] = leftCorner;
        headings[0] = inland;
        for (int k = 1; k < steps; k++)
        {
            double along = bendOffset + (k / (double)steps);
            double bend = (0.8 * SmoothNoise.Line(bendKey, along * 2.5)) + (0.35 * SmoothNoise.Line(bendKey + 1, along * 7));
            Position heading = FjordCoastStyle.Rotate(inland, bend);
            centre = new Position(centre.X + (heading.X * stepLength), centre.Y + (heading.Y * stepLength));
            double taper = 1 - (k / (double)steps);
            // Nearly the same width all along, narrowing only near the tip
            // (square root: exact everywhere, unlike Math.Pow).
            double halfWidth = mouthWidth * 0.5 * (0.35 + (0.65 * Math.Sqrt(taper)));
            halfWidth *= 1 + (0.4 * SmoothNoise.Line(bendKey + 2, along * 4));  // basins and narrows
            // Right of the heading is (-y, x) on a screen whose y points down.
            Position side = new Position(-heading.Y, heading.X);
            right[k] = Offset(centre, side, halfWidth * random.NextBetween(0.75, 1.25));
            left[k] = Offset(centre, side, -halfWidth * random.NextBetween(0.75, 1.25));
            headings[k] = heading;
        }

        return Offset(centre, headings[steps - 1], stepLength);
    }

    // Side arms on the right wall, between wall step k and the next position.
    private void AddArms(List<Position> outline, int k, int[] armSteps, bool[] armOnRight,
        Position[] wall, Position[] headings, double depth, int level, Position next)
    {
        for (int a = 0; a < armSteps.Length; a++)
        {
            if (armSteps[a] == k && armOnRight[a])
            {
                Position direction = FjordCoastStyle.Rotate(headings[k], random.NextBetween(0.8, 1.3));
                double armDepth = depth * random.NextBetween(0.25, 0.55);
                // The arm's mouth takes half of the wall step, so it is narrower than the fjord.
                Position armCorner = SegmentMath.PointAt(wall[k], next, 0.5);
                outline.AddRange(Build(wall[k], armCorner, direction, armDepth, level + 1));
                outline.Add(armCorner);
                return;  // at most one arm per wall step
            }
        }
    }

    // Side arms on the left wall, between the last position added and wall step k.
    private void AddArmsBefore(List<Position> outline, int k, int[] armSteps, bool[] armOnRight,
        Position from, Position to, Position[] headings, double depth, int level)
    {
        for (int a = 0; a < armSteps.Length; a++)
        {
            if (armSteps[a] == k && !armOnRight[a])
            {
                // Turning left (negative angle) points away from the fjord on its left side.
                Position direction = FjordCoastStyle.Rotate(headings[k], -random.NextBetween(0.8, 1.3));
                double armDepth = depth * random.NextBetween(0.25, 0.55);
                Position armCorner = SegmentMath.PointAt(from, to, 0.5);
                outline.AddRange(Build(from, armCorner, direction, armDepth, level + 1));
                outline.Add(armCorner);
                return;
            }
        }
    }

    private static Position Offset(Position from, Position direction, double distance)
    {
        return new Position(from.X + (direction.X * distance), from.Y + (direction.Y * distance));
    }
}
