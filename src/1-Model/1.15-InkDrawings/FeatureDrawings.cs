// FeatureDrawings.cs
//
// WHAT: the map's own cities and rivers turned into drawings, so that they
// match the rest of the Cartography layer. The cities and rivers of the map
// are only read, never changed.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>Turns cities and rivers into drawings (see the file header).</summary>
public static class FeatureDrawings
{
    /// <summary>The size of a city's little town, compared with a mountain.</summary>
    public const double TownSize = 0.75;

    /// <summary>A city as a symbol. The same city always gets the same drawing.</summary>
    /// <param name="city">The city.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <param name="medieval">True for the town of the Medieval style, false for the town of the 1600s.</param>
    /// <returns>A little town, with the city's ID.</returns>
    public static DrawnSymbol TownOf(City city, double mountainSize, bool medieval = false)
    {
        ArgumentNullException.ThrowIfNull(city);
        int variant = 0;
        foreach (char letter in city.Id)
        {
            variant = ((variant * 31) + letter) % 1000;
        }

        // The symbol stands ON its place; a little lower, the city's point is in the middle of the houses.
        double size = mountainSize * TownSize;
        Position foot = new Position(city.Position.X, city.Position.Y + (size * 0.15));
        return new DrawnSymbol(city.Id, medieval ? "old-town" : "town", foot, size, variant, false, ExtraFields.None);
    }

    /// <summary>
    /// True when most symbols of the layer are medieval: the map's cities are
    /// then drawn in that style too, so that no town of 1650 stands among the
    /// heaps of scales. Nothing about it is saved in the file.
    /// </summary>
    /// <param name="drawings">The layer's drawings.</param>
    /// <returns>True for the Medieval style; false for the 1600s, and for a layer without symbols.</returns>
    public static bool AreMedieval(IEnumerable<Drawing> drawings)
    {
        ArgumentNullException.ThrowIfNull(drawings);
        int medieval = 0;
        int engraved = 0;
        foreach (Drawing drawing in drawings)
        {
            SymbolStyle? style = drawing is DrawnSymbol symbol ? SymbolKind.Find(symbol.Kind)?.Style : null;
            medieval += style == SymbolStyle.Medieval ? 1 : 0;
            engraved += style == SymbolStyle.Engraved ? 1 : 0;
        }

        return medieval > engraved;
    }

    /// <summary>
    /// The rivers in ink. A river is thin at its source and wide at its
    /// mouth: the end nearer to a coast is taken as the mouth.
    /// </summary>
    /// <param name="rivers">The map's rivers.</param>
    /// <param name="coasts">The coastlines.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <returns>The lines, with the rivers' IDs.</returns>
    public static List<DrawnLine> RiversOf(IReadOnlyList<River> rivers, IReadOnlyList<List<Position>> coasts, double mountainSize)
    {
        ArgumentNullException.ThrowIfNull(rivers);
        ArgumentNullException.ThrowIfNull(coasts);
        List<DrawnLine> inked = new List<DrawnLine>();
        foreach (River river in rivers)
        {
            if (river.Line.Count < 2)
            {
                continue;
            }

            List<Position> points = new List<Position>(river.Line);
            if (DistanceToCoast(points[0], coasts) < DistanceToCoast(points[^1], coasts))
            {
                points.Reverse();
            }

            inked.Add(new DrawnLine(river.Id, "river", points, mountainSize, ExtraFields.None));
        }

        return inked;
    }

    private static double DistanceToCoast(Position place, IReadOnlyList<List<Position>> coasts)
    {
        double nearest = double.MaxValue;
        foreach (List<Position> ring in coasts)
        {
            foreach (Position point in ring)
            {
                nearest = Math.Min(nearest, SegmentMath.Distance(point, place));
            }
        }

        return nearest;
    }
}
