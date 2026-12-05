// ProvincePage.cs
//
// WHAT: draws example situations of the province map into one web page,
// artifacts/visual-tests/provinces.html, with every province filled in its
// own colour, so a person can SEE which areas became provinces.
//
// WHY: same reason as the step 2a page (BorderGraphTests/VisualPage.cs): a
// wrong province (a missing hole, two areas merged by mistake) is obvious
// in a picture and hard to spot in numbers. The page is written by a normal
// test (ProvincePageTests.cs), so every test run rebuilds it.
//
// How to read it: each coloured area is one province, labelled with a letter
// (or its name). Black lines are borders. A hole shows the colour of the
// province inside it.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Tests.BorderGraphTests;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

/// <summary>One example: lines drawn in order, then merges (each merges the province at one position into the one at another).</summary>
internal sealed record ProvinceCase(string Title, string Explanation, double[][] Lines, double[][] Merges);

internal static class ProvincePage
{
    private static readonly string[] Colours =
    {
        "#a6cee3", "#b2df8a", "#fb9a99", "#fdbf6f", "#cab2d6", "#ffff99", "#8dd3c7", "#bebada", "#fccde5", "#d9d9d9",
    };

    /// <summary>Draws every case (checking each map) and writes the page. Returns its path.</summary>
    public static string Write(IReadOnlyList<ProvinceCase> cases)
    {
        StringBuilder html = new StringBuilder();
        html.Append("<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\"><title>Worldbuilder: province visual tests</title>\n");
        html.Append("<style>body{font-family:sans-serif;margin:24px;background:#fafafa}.case{display:inline-block;vertical-align:top;width:300px;margin:0 16px 24px 0}");
        html.Append("svg{background:#fff;border:1px solid #ccc}p{font-size:13px;color:#333}</style></head><body>\n");
        html.Append("<h1>Provinces: visual tests (step 2b)</h1>\n");
        html.Append("<p>Each coloured area is one province, with a letter. Black lines are borders. ");
        html.Append("White areas belong to no province (outside the map).</p>\n");
        foreach (ProvinceCase provinceCase in cases)
        {
            AppendCase(html, provinceCase);
        }

        html.Append("</body></html>\n");
        string folder = Path.Combine(VisualPage.RepositoryFolder(), "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "provinces.html");
        File.WriteAllText(path, html.ToString());
        return path;
    }

    private static void AppendCase(StringBuilder html, ProvinceCase provinceCase)
    {
        ProvinceMap map = new ProvinceMap();
        List<Position> everything = new List<Position>();
        foreach (double[] xy in provinceCase.Lines)
        {
            Position[] line = Shapes.Line(xy);
            everything.AddRange(line);
            map.AddLine(line, Shapes.Snap);
        }

        foreach (double[] merge in provinceCase.Merges)
        {
            string? kept = map.FindProvinceAt(new Position(merge[0], merge[1]));
            string? absorbed = map.FindProvinceAt(new Position(merge[2], merge[3]));
            if (kept == null || absorbed == null)
            {
                throw new InvalidOperationException(provinceCase.Title + ": a merge position lies in no province.");
            }

            map.MergeProvinces(kept, absorbed);
        }

        ProvinceChecks.AssertConsistent(map, Shapes.Snap, provinceCase.Merges.Length == 0);
        BoundingBox box = BoundingBox.Around(everything).Grow(1.5);
        double scale = 280 / Math.Max(box.MaxX - box.MinX, box.MaxY - box.MinY);

        html.Append("<div class=\"case\"><h3>").Append(provinceCase.Title).Append("</h3>\n");
        html.Append("<svg width=\"300\" height=\"300\" viewBox=\"-10 -10 300 300\">\n");
        List<Province> provinces = SortedByPlace(map);
        for (int i = 0; i < provinces.Count; i++)
        {
            AppendProvince(html, map, provinces[i], Colours[i % Colours.Length], box, scale, Label(provinces[i], i));
        }

        foreach (Border border in map.Borders)
        {
            html.Append("<polyline style=\"stroke:#000;stroke-width:1.5;fill:none\" points=\"");
            foreach (Position p in map.FullLine(border))
            {
                html.Append(X(p, box, scale)).Append(',').Append(Y(p, box, scale)).Append(' ');
            }

            html.Append("\"/>\n");
        }

        html.Append("</svg>\n<p>").Append(provinceCase.Explanation).Append("<br><b>Result:</b> ");
        html.Append($"{map.ProvinceCount} provinces, {map.Borders.Count} borders.</p></div>\n");
    }

    // One SVG path for all rings, filled with the "evenodd" rule so holes stay open.
    private static void AppendProvince(StringBuilder html, ProvinceMap map, Province province, string colour,
        BoundingBox box, double scale, string label)
    {
        html.Append("<path fill-rule=\"evenodd\" style=\"fill:").Append(colour).Append(";stroke:none\" d=\"");
        List<IReadOnlyList<Position>> outlines = new List<IReadOnlyList<Position>>();
        foreach (ProvinceRing ring in province.Rings)
        {
            List<Position> outline = ProvinceChecks.Outline(map, ring);
            outlines.Add(outline);
            for (int i = 0; i < outline.Count; i++)
            {
                html.Append(i == 0 ? "M" : "L").Append(X(outline[i], box, scale)).Append(' ').Append(Y(outline[i], box, scale)).Append(' ');
            }

            html.Append("Z ");
        }

        html.Append("\"/>\n");
        Position? inside = PolygonMath.InnerPosition(outlines);
        if (inside != null)
        {
            html.Append($"<text x=\"{X(inside.Value, box, scale)}\" y=\"{Y(inside.Value, box, scale)}\" font-size=\"13\" ");
            html.Append("text-anchor=\"middle\" dominant-baseline=\"middle\">").Append(label).Append("</text>\n");
        }
    }

    // Letters follow the position of each province (IDs are random), so the
    // same drawing always gets the same letters.
    private static List<Province> SortedByPlace(ProvinceMap map)
    {
        List<Province> provinces = new List<Province>(map.Provinces);
        provinces.Sort((first, second) =>
        {
            Position a = PolygonMath.InnerPosition(Outlines(map, first)) ?? default;
            Position b = PolygonMath.InnerPosition(Outlines(map, second)) ?? default;
            int byY = a.Y.CompareTo(b.Y);
            return byY != 0 ? byY : a.X.CompareTo(b.X);
        });
        return provinces;
    }

    private static List<IReadOnlyList<Position>> Outlines(ProvinceMap map, Province province)
    {
        List<IReadOnlyList<Position>> outlines = new List<IReadOnlyList<Position>>();
        foreach (ProvinceRing ring in province.Rings)
        {
            outlines.Add(ProvinceChecks.Outline(map, ring));
        }

        return outlines;
    }

    private static string Label(Province province, int index)
    {
        return province.Name.Length > 0 ? province.Name : ((char)('A' + index % 26)).ToString();
    }

    private static string X(Position p, BoundingBox box, double scale)
    {
        return VisualPage.Number((p.X - box.MinX) * scale);
    }

    private static string Y(Position p, BoundingBox box, double scale)
    {
        return VisualPage.Number((p.Y - box.MinY) * scale);
    }
}
