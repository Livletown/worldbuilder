// ShapeTransform.cs
//
// WHAT: a move, a resize and a turn of map positions together (step 10c):
// every position is first scaled and turned round a centre ("pivot"),
// then shifted by an offset. Example: scale 2 round (10, 10) turns
// (11, 10) into (12, 10); an angle of 90 degrees round (0, 0) turns
// (1, 0) into (0, 1) (Y points down on the map, so this turns clockwise
// on screen).
//
// WHY PLAIN ARITHMETIC: CLAUDE.md rule 7. The sine and cosine come from
// PlainMath (subset 1.2), written with + - * / only, so a rotation gives
// the same bits on Windows and macOS.
//
// The formula (any geometry textbook, "rotation matrix"):
//   dx = x - pivotX, dy = y - pivotY
//   x' = pivotX + scale * (dx * cos - dy * sin) + offsetX
//   y' = pivotY + scale * (dx * sin + dy * cos) + offsetY

using System;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A move, resize and turn of positions (see the file header).</summary>
public sealed class ShapeTransform
{
    private readonly double cosine;
    private readonly double sine;

    /// <summary>Creates a transform.</summary>
    /// <param name="offset">The shift, in map units, applied last.</param>
    /// <param name="pivot">The centre of the resize and the turn.</param>
    /// <param name="scale">The size factor, above 0 (1 keeps the size, 2 doubles it).</param>
    /// <param name="angleDegrees">The turn in degrees (0 for none; positive turns clockwise on screen).</param>
    /// <exception cref="ArgumentException">When a number is not usable (scale not above 0, not finite).</exception>
    public ShapeTransform(Position offset, Position pivot, double scale, double angleDegrees)
    {
        if (!double.IsFinite(scale) || scale <= 0)
        {
            throw new ArgumentException("The scale must be a number above 0.", nameof(scale));
        }

        if (!double.IsFinite(angleDegrees) || !double.IsFinite(offset.X) || !double.IsFinite(offset.Y)
            || !double.IsFinite(pivot.X) || !double.IsFinite(pivot.Y))
        {
            throw new ArgumentException("The offset, centre and angle must be ordinary numbers.");
        }

        Offset = offset;
        Pivot = pivot;
        Scale = scale;
        AngleDegrees = angleDegrees;
        double radians = angleDegrees * Math.PI / 180.0;
        cosine = PlainMath.Cosine(radians);
        sine = PlainMath.Sine(radians);
        // Exact values for whole quarter turns (0, 90, 180, 270 degrees...):
        // PlainMath is accurate to about 1e-11, so a quarter turn and back
        // would otherwise leave tiny crumbs on every position.
        double quarters = angleDegrees / 90.0;
        if (quarters == Math.Floor(quarters))
        {
            long turn = ((long)quarters % 4 + 4) % 4;
            cosine = turn == 0 ? 1 : (turn == 2 ? -1 : 0);
            sine = turn == 1 ? 1 : (turn == 3 ? -1 : 0);
        }
    }

    /// <summary>A plain move by an offset.</summary>
    /// <param name="offset">The shift, in map units.</param>
    /// <returns>The transform.</returns>
    public static ShapeTransform Move(Position offset)
    {
        return new ShapeTransform(offset, new Position(0, 0), 1, 0);
    }

    /// <summary>The shift, applied last.</summary>
    public Position Offset { get; }

    /// <summary>The centre of the resize and the turn.</summary>
    public Position Pivot { get; }

    /// <summary>The size factor.</summary>
    public double Scale { get; }

    /// <summary>The turn, in degrees.</summary>
    public double AngleDegrees { get; }

    /// <summary>True when the transform only shifts positions (no resize, no turn).</summary>
    public bool IsMoveOnly
    {
        get { return Scale == 1 && AngleDegrees == 0; }
    }

    /// <summary>True when the transform changes nothing at all.</summary>
    public bool ChangesNothing
    {
        get { return IsMoveOnly && Offset.X == 0 && Offset.Y == 0; }
    }

    /// <summary>Where a position goes.</summary>
    /// <param name="p">The position.</param>
    /// <returns>The new position.</returns>
    public Position Apply(Position p)
    {
        double dx = p.X - Pivot.X;
        double dy = p.Y - Pivot.Y;
        double x = Pivot.X + Scale * ((dx * cosine) - (dy * sine)) + Offset.X;
        double y = Pivot.Y + Scale * ((dx * sine) + (dy * cosine)) + Offset.Y;
        return new Position(x, y);
    }
}
