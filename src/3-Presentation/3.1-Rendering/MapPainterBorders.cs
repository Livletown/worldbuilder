// MapPainterBorders.cs
//
// WHAT: another part of the MapPainter class ("partial class"): which
// borders are drawn, following the map's look (0.19.0, the project owner's
// request of 6 December 2026: "not see borders of provinces but only the
// border of the group/attribute"):
//   - AllProvinces: every province border, thin and dark (as before);
//   - FaintProvinces: province borders faint, borders between different
//     values strong;
//   - ValuesOnly: only borders between different values (and coasts), so
//     the provinces of one value look like one area.
// "Different values" are told by the map mode (IRegionNaming.RegionKeyOf),
// not by colour: two values may share a colour.
//
// WHY BORDER BY BORDER: the strong lines must be drawn once per border,
// on top of both provinces. Each border's line is the same simplified line
// the provinces use (ProvinceShapes.BorderLineAt), so lines and fills match.
//
// Larger groups (MapLook.LargerGroupBorders): in a group level's map mode,
// a border between two provinces whose groups differ N levels up is drawn
// again on top, (1 + N) times as wide as a border between values: duchy
// borders twice, kingdom borders three times as wide, with counties shown.
//
// Seams: without borders, two filled shapes side by side can leave a hair-
// thin light gap where they meet (smoothed edges, "anti-aliasing"). When
// province borders are hidden, each province is outlined in its own fill
// colour, which closes the gap (only for solid fills: on see-through fills
// the overlap would show as a darker line).

using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Province borders and borders between values (see the file header).</summary>
public sealed partial class MapPainter
{
    /// <summary>How opaque province borders are with BorderDisplay.FaintProvinces (0 to 255).</summary>
    public const byte FaintAlpha = 0x48;

    // The pen of province borders, or null to draw none (see SeamPen).
    private Pen? ProvincePen(BorderDisplay display, Viewport viewport)
    {
        switch (display)
        {
            case BorderDisplay.FaintProvinces:
                Color faint = Color.FromArgb(FaintAlpha, BorderColour.R, BorderColour.G, BorderColour.B);
                return new Pen(BrushOf(faint), BorderPixels / viewport.Scale);
            case BorderDisplay.ValuesOnly:
                return null;
            default:
                return new Pen(BrushOf(BorderColour), BorderPixels / viewport.Scale);
        }
    }

    // A province outlined in its own colour, to close seams (see the file header).
    private Pen? SeamPen(Color fill, Viewport viewport)
    {
        if (fill.A < 255)
        {
            return null;
        }

        return new Pen(BrushOf(fill), BorderPixels / viewport.Scale);
    }

    // Draws every visible border whose two sides have different values, and coasts.
    private void PaintValueBorders(DrawingContext context, ProvinceShapes shapes, IRegionNaming naming, BoundingBox visible, int level, Viewport viewport)
    {
        Dictionary<string, string?> keyOf = new Dictionary<string, string?>();
        HashSet<string> seen = new HashSet<string>();
        StreamGeometry lines = new StreamGeometry();
        using (StreamGeometryContext draw = lines.Open())
        {
            foreach (string provinceId in shapes.Index.FindTouching(visible))
            {
                foreach (ProvinceRing ring in shapes.ProvinceOf(provinceId).Rings)
                {
                    foreach (BorderStep step in ring.Steps)
                    {
                        if (seen.Add(step.BorderId) && SeparatesValues(shapes, naming, step.BorderId, keyOf))
                        {
                            AddLine(draw, shapes.BorderLineAt(step.BorderId, level));
                        }
                    }
                }
            }
        }

        Color colour = Color.FromRgb(Look.ValueBorderColour.Red, Look.ValueBorderColour.Green, Look.ValueBorderColour.Blue);
        Pen pen = new Pen(BrushOf(colour), Look.ValueBorderPixels / viewport.Scale, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        context.DrawGeometry(null, pen, lines);
    }

    // Draws the thicker borders of larger groups (see the file header).
    private void PaintLargerGroupBorders(DrawingContext context, ProvinceShapes shapes, IRegionNaming naming, BoundingBox visible, int level, Viewport viewport)
    {
        SortedDictionary<int, List<IReadOnlyList<Position>>> linesByRank = LargerGroupLines(shapes, naming, shapes.Index.FindTouching(visible),
            borderId => shapes.BorderLineAt(borderId, level));
        Color colour = Color.FromRgb(Look.ValueBorderColour.Red, Look.ValueBorderColour.Green, Look.ValueBorderColour.Blue);
        foreach (KeyValuePair<int, List<IReadOnlyList<Position>>> rank in linesByRank)
        {
            StreamGeometry lines = new StreamGeometry();
            using (StreamGeometryContext draw = lines.Open())
            {
                foreach (IReadOnlyList<Position> line in rank.Value)
                {
                    AddLine(draw, line);
                }
            }

            double pixels = Look.ValueBorderPixels * (1 + rank.Key);
            context.DrawGeometry(null, new Pen(BrushOf(colour), pixels / viewport.Scale, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), lines);
        }
    }

    /// <summary>
    /// The borders between larger groups, sorted by how many levels up the
    /// groups differ (1, 2...); borders inside one larger group are left out.
    /// Shared with the SVG export.
    /// </summary>
    /// <param name="shapes">The prepared provinces.</param>
    /// <param name="naming">The map mode (a group level, else nothing is found).</param>
    /// <param name="provinceIds">The provinces whose borders are looked at.</param>
    /// <param name="lineOf">A border's line (simplified for the screen, full for an export).</param>
    /// <returns>The lines, by rank.</returns>
    internal static SortedDictionary<int, List<IReadOnlyList<Position>>> LargerGroupLines(ProvinceShapes shapes, IRegionNaming naming,
        IEnumerable<string> provinceIds, System.Func<string, IReadOnlyList<Position>> lineOf)
    {
        SortedDictionary<int, List<IReadOnlyList<Position>>> byRank = new SortedDictionary<int, List<IReadOnlyList<Position>>>();
        HashSet<string> seen = new HashSet<string>();
        foreach (string provinceId in provinceIds)
        {
            foreach (ProvinceRing ring in shapes.ProvinceOf(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    List<string> sides = new List<string>(shapes.ProvincesUsing(step.BorderId));
                    if (!seen.Add(step.BorderId) || sides.Count != 2)
                    {
                        continue;
                    }

                    int rank = naming.LargerGroupsApart(sides[0], sides[1]);
                    if (rank > 0)
                    {
                        if (!byRank.TryGetValue(rank, out List<IReadOnlyList<Position>>? lines))
                        {
                            lines = new List<IReadOnlyList<Position>>();
                            byRank.Add(rank, lines);
                        }

                        lines.Add(lineOf(step.BorderId));
                    }
                }
            }
        }

        return byRank;
    }

    // True for a coast (one side only) or a border between two different values.
    // Two provinces with no value count as the same, so an unvalued area
    // (for example sea provinces) stays one area without inner borders.
    internal static bool SeparatesValues(ProvinceShapes shapes, IRegionNaming naming, string borderId, Dictionary<string, string?> keyOf)
    {
        IReadOnlyCollection<string> sides = shapes.ProvincesUsing(borderId);
        if (sides.Count < 2)
        {
            return true;
        }

        string? first = null;
        bool isFirst = true;
        foreach (string provinceId in sides)
        {
            if (!keyOf.TryGetValue(provinceId, out string? key))
            {
                key = naming.RegionKeyOf(provinceId);
                keyOf.Add(provinceId, key);
            }

            if (isFirst)
            {
                first = key;
                isFirst = false;
            }
            else if (key != first)
            {
                return true;
            }
        }

        return false;
    }

    private static void AddLine(StreamGeometryContext draw, IReadOnlyList<Position> line)
    {
        if (line.Count < 2)
        {
            return;
        }

        draw.BeginFigure(new Point(line[0].X, line[0].Y), false);
        for (int i = 1; i < line.Count; i++)
        {
            draw.LineTo(new Point(line[i].X, line[i].Y));
        }

        draw.EndFigure(false);
    }
}
