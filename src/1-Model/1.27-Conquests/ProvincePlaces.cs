// ProvincePlaces.cs
//
// WHAT: middles, distances and extents of provinces and lines, for the arrows
// of ArrowMaker.cs. The middle of a province takes some work to find, so each
// one is kept once found.
//
// WHY APART: this is plain geometry; ArrowMaker.cs keeps the decisions.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Conquests;

/// <summary>Middles and distances on a map (see the file header).</summary>
internal sealed class ProvincePlaces
{
    private readonly ProvinceMap map;
    private readonly Dictionary<string, Position> middles = new Dictionary<string, Position>(StringComparer.Ordinal);

    /// <summary>Prepares the work on a map.</summary>
    /// <param name="map">The provinces.</param>
    public ProvincePlaces(ProvinceMap map)
    {
        this.map = map;
    }

    /// <summary>The province of a list whose middle is nearest to a place.</summary>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <param name="to">The place.</param>
    /// <returns>Its ID.</returns>
    public string NearestProvince(List<string> provinceIds, Position to)
    {
        string nearest = provinceIds[0];
        foreach (string provinceId in provinceIds)
        {
            if (SegmentMath.Distance(MiddleOf(provinceId), to) < SegmentMath.Distance(MiddleOf(nearest), to))
            {
                nearest = provinceId;
            }
        }

        return nearest;
    }

    /// <summary>A place inside a province, about its middle.</summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>The place.</returns>
    public Position MiddleOf(string provinceId)
    {
        if (!middles.TryGetValue(provinceId, out Position middle))
        {
            IReadOnlyList<IReadOnlyList<Position>> outlines = map.OutlinesOf(provinceId);
            middle = PolygonMath.InnerPosition(outlines) ?? outlines[0][0];
            middles.Add(provinceId, middle);
        }

        return middle;
    }

    /// <summary>The middle of several provinces, the large ones counting more.</summary>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <returns>The place; it may lie outside of them.</returns>
    public Position MiddleOf(List<string> provinceIds)
    {
        double x = 0;
        double y = 0;
        double total = 0;
        foreach (string provinceId in provinceIds)
        {
            double area = Math.Max(map.AreaOf(provinceId), 1e-9);
            Position middle = MiddleOf(provinceId);
            x += area * middle.X;
            y += area * middle.Y;
            total += area;
        }

        return new Position(x / total, y / total);
    }

    /// <summary>The middle of several lines, the long ones counting more.</summary>
    /// <param name="lines">The lines, at least one.</param>
    /// <returns>The place.</returns>
    public static Position MiddleOfLines(List<IReadOnlyList<Position>> lines)
    {
        double x = 0;
        double y = 0;
        double total = 0;
        foreach (IReadOnlyList<Position> line in lines)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                double length = SegmentMath.Distance(line[i], line[i + 1]);
                x += length * (line[i].X + line[i + 1].X) / 2;
                y += length * (line[i].Y + line[i + 1].Y) / 2;
                total += length;
            }
        }

        return total < 1e-9 ? lines[0][0] : new Position(x / total, y / total);
    }

    /// <summary>The point of several lines that is nearest to a place.</summary>
    /// <param name="lines">The lines, at least one.</param>
    /// <param name="to">The place.</param>
    /// <returns>The point.</returns>
    public static Position NearestOn(List<IReadOnlyList<Position>> lines, Position to)
    {
        Position nearest = lines[0][0];
        foreach (IReadOnlyList<Position> line in lines)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Position candidate = SegmentMath.PointAt(line[i], line[i + 1], SegmentMath.ClosestParameter(to, line[i], line[i + 1]));
                if (SegmentMath.Distance(candidate, to) < SegmentMath.Distance(nearest, to))
                {
                    nearest = candidate;
                }
            }
        }

        return nearest;
    }

    /// <summary>How long a group of provinces is in a direction, from one end to the other.</summary>
    /// <param name="provinceIds">The provinces.</param>
    /// <param name="direction">The direction, one unit long.</param>
    /// <returns>The length, in map units.</returns>
    public double ExtentAlong(List<string> provinceIds, Position direction)
    {
        double smallest = double.PositiveInfinity;
        double largest = double.NegativeInfinity;
        foreach (string provinceId in provinceIds)
        {
            foreach (Position corner in map.OutlinesOf(provinceId)[0])
            {
                double place = Dot(corner, direction);
                smallest = Math.Min(smallest, place);
                largest = Math.Max(largest, place);
            }
        }

        return largest - smallest;
    }

    /// <summary>How far a place lies in a direction (the "dot product" of two pairs of numbers).</summary>
    /// <param name="a">The place.</param>
    /// <param name="b">The direction, one unit long.</param>
    /// <returns>The distance, from the origin of the map.</returns>
    public static double Dot(Position a, Position b)
    {
        return (a.X * b.X) + (a.Y * b.Y);
    }
}
