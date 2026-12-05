// BoundingBox.cs
//
// WHAT: the smallest upright rectangle that contains a set of positions.
//
// WHY: testing whether a new line crosses a border means comparing every
// piece of one with every piece of the other, which is slow for long borders.
// Comparing two rectangles first is four comparisons: when the rectangles do
// not even touch, the two lines cannot meet and the slow test is skipped.
// This is the simplest form of a "spatial index"; a faster grid index can be
// added later if step 3's benchmark shows a need (inferred).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// An upright rectangle. Example: the box of (0,0), (4,1) and (2,3) goes from
/// MinX 0, MinY 0 to MaxX 4, MaxY 3.
/// </summary>
/// <param name="MinX">Left edge.</param>
/// <param name="MinY">Top edge (Y grows downwards).</param>
/// <param name="MaxX">Right edge.</param>
/// <param name="MaxY">Bottom edge.</param>
public readonly record struct BoundingBox(double MinX, double MinY, double MaxX, double MaxY)
{
    /// <summary>The box around some positions.</summary>
    /// <param name="positions">At least one position.</param>
    /// <returns>The smallest box containing all of them.</returns>
    /// <exception cref="ArgumentException">When the list is empty.</exception>
    public static BoundingBox Around(IEnumerable<Position> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);
        bool any = false;
        double minX = 0, minY = 0, maxX = 0, maxY = 0;
        foreach (Position p in positions)
        {
            if (!any)
            {
                minX = p.X;
                maxX = p.X;
                minY = p.Y;
                maxY = p.Y;
                any = true;
                continue;
            }

            minX = Math.Min(minX, p.X);
            maxX = Math.Max(maxX, p.X);
            minY = Math.Min(minY, p.Y);
            maxY = Math.Max(maxY, p.Y);
        }

        if (!any)
        {
            throw new ArgumentException("A bounding box needs at least one position.", nameof(positions));
        }

        return new BoundingBox(minX, minY, maxX, maxY);
    }

    /// <summary>The box around one segment (no list needed, so it is fast in long loops).</summary>
    /// <param name="a">One end.</param>
    /// <param name="b">The other end.</param>
    /// <returns>The smallest box containing both ends.</returns>
    public static BoundingBox OfSegment(Position a, Position b)
    {
        return new BoundingBox(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
    }

    /// <summary>The same box, made larger by a margin on every side.</summary>
    /// <param name="margin">How much to add on each side (for example the snap distance).</param>
    /// <returns>The larger box.</returns>
    public BoundingBox Grow(double margin)
    {
        return new BoundingBox(MinX - margin, MinY - margin, MaxX + margin, MaxY + margin);
    }

    /// <summary>True when the two boxes share at least one position (touching counts).</summary>
    /// <param name="other">The other box.</param>
    /// <returns>True if they overlap or touch.</returns>
    public bool Touches(BoundingBox other)
    {
        return MinX <= other.MaxX && other.MinX <= MaxX && MinY <= other.MaxY && other.MinY <= MaxY;
    }

    /// <summary>True when the position lies inside the box or on its edge.</summary>
    /// <param name="p">The position.</param>
    /// <returns>True if inside.</returns>
    public bool Contains(Position p)
    {
        return p.X >= MinX && p.X <= MaxX && p.Y >= MinY && p.Y <= MaxY;
    }
}
