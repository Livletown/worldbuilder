// ShapeTransform.cs
//
// WHAT: a move, a resize and a turn of map positions together (step 10c):
// every position is first scaled and turned round a centre ("pivot"),
// then shifted by an offset. Example: scale 2 round (10, 10) turns
// (11, 10) into (12, 10); an angle of 90 degrees round (0, 0) turns
// (1, 0) into (0, 1) (Y points down on the map, so this turns clockwise
// on screen).
//
// STRETCH AND MIRROR (0.42.0, the project owner's request): the size
// factor may differ across (X) and down (Y), which stretches a shape
// without keeping its proportions; a NEGATIVE factor mirrors it. Example:
// ScaleX -1 round (10, 10) turns (12, 10) into (8, 10): a left-right
// mirror. The stretch is done first, along the map's own axes, then the
// turn.
//
// WHY PLAIN ARITHMETIC: CLAUDE.md rule 7. The sine and cosine come from
// PlainMath (subset 1.2), written with + - * / only, so a rotation gives
// the same bits on Windows and macOS.
//
// The formula (any geometry textbook, "rotation matrix"):
//   dx = (x - pivotX) * scaleX, dy = (y - pivotY) * scaleY
//   x' = pivotX + (dx * cos - dy * sin) + offsetX
//   y' = pivotY + (dx * sin + dy * cos) + offsetY

using System;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A move, resize (or stretch, or mirror) and turn of positions (see the file header).</summary>
public sealed class ShapeTransform
{
    private readonly double cosine;
    private readonly double sine;

    /// <summary>Creates a transform that keeps proportions (the same factor across and down).</summary>
    /// <param name="offset">The shift, in map units, applied last.</param>
    /// <param name="pivot">The centre of the resize and the turn.</param>
    /// <param name="scale">The size factor, above 0 (1 keeps the size, 2 doubles it).</param>
    /// <param name="angleDegrees">The turn in degrees (0 for none; positive turns clockwise on screen).</param>
    /// <exception cref="ArgumentException">When a number is not usable (scale not above 0, not finite).</exception>
    public ShapeTransform(Position offset, Position pivot, double scale, double angleDegrees)
        : this(offset, pivot, CheckedPositive(scale), scale, angleDegrees)
    {
    }

    /// <summary>
    /// Creates a transform with its own factor across and down. Example:
    /// <c>new ShapeTransform(new Position(0, 0), centre, -1, 1, 0)</c> mirrors left-right round the centre;
    /// <c>new ShapeTransform(new Position(0, 0), centre, 2, 1, 0)</c> makes shapes twice as wide, as high as before.
    /// </summary>
    /// <param name="offset">The shift, in map units, applied last.</param>
    /// <param name="pivot">The centre of the stretch, the mirror and the turn.</param>
    /// <param name="scaleX">The factor across: 1 keeps the width, 2 doubles it, -1 mirrors left-right. Never 0.</param>
    /// <param name="scaleY">The factor down: 1 keeps the height, -1 mirrors upside down. Never 0.</param>
    /// <param name="angleDegrees">The turn in degrees, done after the stretch (0 for none).</param>
    /// <exception cref="ArgumentException">When a number is not usable (a factor of 0, not finite).</exception>
    public ShapeTransform(Position offset, Position pivot, double scaleX, double scaleY, double angleDegrees)
    {
        // A factor of 0 would flatten every shape into a line.
        if (!double.IsFinite(scaleX) || !double.IsFinite(scaleY) || scaleX == 0 || scaleY == 0)
        {
            throw new ArgumentException("The size factors must be ordinary numbers other than 0.");
        }

        if (!double.IsFinite(angleDegrees) || !double.IsFinite(offset.X) || !double.IsFinite(offset.Y)
            || !double.IsFinite(pivot.X) || !double.IsFinite(pivot.Y))
        {
            throw new ArgumentException("The offset, centre and angle must be ordinary numbers.");
        }

        Offset = offset;
        Pivot = pivot;
        ScaleX = scaleX;
        ScaleY = scaleY;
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

    /// <summary>A mirror of positions round a centre: left-right (across) or upside down.</summary>
    /// <param name="pivot">The centre: positions on the line through it stay where they are.</param>
    /// <param name="leftRight">True: left and right swap (a vertical mirror line). False: top and bottom swap.</param>
    /// <returns>The transform.</returns>
    public static ShapeTransform Mirror(Position pivot, bool leftRight)
    {
        return new ShapeTransform(new Position(0, 0), pivot, leftRight ? -1 : 1, leftRight ? 1 : -1, 0);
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

    /// <summary>The size factor across (negative: mirrored left-right).</summary>
    public double ScaleX { get; }

    /// <summary>The size factor down (negative: mirrored upside down).</summary>
    public double ScaleY { get; }

    /// <summary>True when the size changes (a factor other than 1 or -1): styled borders may then be generated again.</summary>
    public bool ChangesSize
    {
        get { return Math.Abs(ScaleX) != 1 || Math.Abs(ScaleY) != 1; }
    }

    /// <summary>True when shapes are mirrored (exactly one factor below 0; both below 0 is a half turn, not a mirror).</summary>
    public bool Mirrors
    {
        get { return (ScaleX < 0) != (ScaleY < 0); }
    }

    /// <summary>The turn, in degrees.</summary>
    public double AngleDegrees { get; }

    /// <summary>True when the transform only shifts positions (no resize, no turn).</summary>
    public bool IsMoveOnly
    {
        get { return ScaleX == 1 && ScaleY == 1 && AngleDegrees == 0; }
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
        double dx = (p.X - Pivot.X) * ScaleX;
        double dy = (p.Y - Pivot.Y) * ScaleY;
        double x = Pivot.X + ((dx * cosine) - (dy * sine)) + Offset.X;
        double y = Pivot.Y + ((dx * sine) + (dy * cosine)) + Offset.Y;
        return new Position(x, y);
    }

    // The one-factor constructor accepts only sizes above 0 (a mirror
    // goes through the two-factor one), as before 0.42.0.
    private static double CheckedPositive(double scale)
    {
        if (!double.IsFinite(scale) || scale <= 0)
        {
            throw new ArgumentException("The scale must be a number above 0.", nameof(scale));
        }

        return scale;
    }
}
