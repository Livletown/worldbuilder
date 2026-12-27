// MapLabeller.cs
//
// WHAT: the whole job of naming a map mode's regions, in one call: find
// the regions (RegionFinder), place one name in each (RegionGrid then
// LabelPlacer), and drop the smaller of two names that would overlap
// (LabelSpacing). Example: in a religion map mode, every touching area of
// Catholic provinces gets "Catholic" written along its shape.
//
// WHY THE CALLER GIVES FUNCTIONS: this subset knows nothing about map modes
// or fonts. The screen tells it, through small functions, each province's
// value (keyOf), the name to write for a value (nameOf), each border's line
// (lineOf: the screen already keeps them), and how wide a name is when
// written (widthPerSize: only the screen knows the font, and which
// names are in italic).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Labels;

/// <summary>
/// One name placed on the map.
/// Example: Key "c-12", Text "CATHOLIC", along a curve, font size 80 map units.
/// </summary>
/// <param name="Key">The value of the region (as given by keyOf).</param>
/// <param name="Text">The text to write.</param>
/// <param name="Placement">Where and how large.</param>
public sealed record PlacedLabel(string Key, string Text, LabelPlacement Placement);

/// <summary>Names the regions of a map mode (see the file header).</summary>
public static class MapLabeller
{
    /// <summary>Places the names of every region.</summary>
    /// <param name="map">The map.</param>
    /// <param name="keyOf">A province's value as a key, or null when it has none (by province ID).</param>
    /// <param name="nameOf">The text to write for a key; an empty (or blank) text means "no name", and line breaks separate lines written under each other (by key).</param>
    /// <param name="lineOf">A border's line, junctions included (by border ID).</param>
    /// <param name="widthPerSize">A line's written width divided by its font size (by key, then text: the names of some values are in italic).</param>
    /// <param name="shape">Curved, straight or level.</param>
    /// <param name="sizeFactor">The look's size factor: each name's size is the size that fits times this (1 = as large as fits).</param>
    /// <returns>The names (one per line of text), largest first, none overlapping (at their final size).</returns>
    public static List<PlacedLabel> Label(ProvinceMap map, Func<string, string?> keyOf, Func<string, string> nameOf,
        Func<string, IReadOnlyList<Position>> lineOf, Func<string, string, double> widthPerSize, LabelShape shape, double sizeFactor = 1)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nameOf);
        ArgumentNullException.ThrowIfNull(lineOf);
        ArgumentNullException.ThrowIfNull(widthPerSize);

        List<PlacedLabel> placed = new List<PlacedLabel>();
        foreach (MapRegion region in RegionFinder.Find(map, keyOf))
        {
            string text = nameOf(region.Key);
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            List<IReadOnlyList<Position>> edges = new List<IReadOnlyList<Position>>();
            foreach (string borderId in region.EdgeBorderIds)
            {
                edges.Add(lineOf(borderId));
            }

            RegionGrid grid = new RegionGrid(edges, CellsAcross(region.ProvinceIds.Count));
            LabelPlacement? placement = LabelPlacer.Place(grid, LabelLines.WidthPerSize(text, line => widthPerSize(region.Key, line)), shape, LabelLines.HeightRatio(text));
            if (placement != null)
            {
                // The final size BEFORE overlaps are checked, so names
                // enlarged by the look never overlap each other.
                placed.Add(new PlacedLabel(region.Key, text, placement with { Size = placement.Size * sizeFactor }));
            }
        }

        // A name of several lines (a substate and its attributes, 0.50.0) is
        // kept or dropped whole, then becomes one name per line.
        List<PlacedLabel> lines = new List<PlacedLabel>();
        foreach (PlacedLabel label in LabelSpacing.KeepClear(placed))
        {
            lines.AddRange(LabelLines.Split(label));
        }

        return lines;
    }

    /// <summary>
    /// How fine the grid over a region is: 16 cells across for one province,
    /// more for larger regions (they have more shape to follow), at most 80.
    /// The cost grows with the square of this number, so it stays modest.
    /// </summary>
    /// <param name="provinceCount">How many provinces the region has.</param>
    /// <returns>The number of cells across the region's longer side.</returns>
    public static int CellsAcross(int provinceCount)
    {
        double wanted = 16 + (6 * Math.Sqrt(Math.Max(0, provinceCount - 1)));
        return (int)Math.Min(80, Math.Round(wanted));
    }
}
