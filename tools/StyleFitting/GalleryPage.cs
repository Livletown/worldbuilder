// GalleryPage.cs
//
// WHAT: writes the gallery page Alban checks the fitted styles with: for
// each fitted style, three rows, one per coarseness of guide (12 pieces:
// the guide follows the big shape; 4 pieces; 1 piece: a straight line).
// Each row has 2 real borders (orange frame, labelled) and 6 borders the
// style generated from other real guides, drawn as small pictures with the
// guide in light grey. 5 styles x 18 = 90 generated borders.
//
// WHY: statistics say the borders are "on average" like real ones; only a
// person can say whether they look real. Alban approves (or not) the
// fitted styles from this page before they are merged.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Tools.StyleFitting;

/// <summary>Builds the gallery page (see the file header).</summary>
public static class GalleryPage
{
    private const int Size = 210;

    /// <summary>Builds the page.</summary>
    /// <param name="data">The real windows by style.</param>
    /// <returns>The HTML text.</returns>
    public static string Build(Dictionary<string, List<RealWindow>> data)
    {
        StringBuilder html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Worldbuilder: fitted terrain styles</title>");
        html.Append("<style>body{font-family:system-ui,sans-serif;margin:24px;background:#f4f2ec;color:#222}h2{margin-top:36px}");
        html.Append(".grid{display:grid;grid-template-columns:repeat(8,max-content);gap:8px}.cell{background:#fff;border:1px solid #ccc;border-radius:4px;padding:4px;font-size:11px}");
        html.Append(".real{border:2px solid #b0602a}.row{grid-column:1/-1;font-weight:600;margin-top:6px}svg{display:block}</style></head><body>");
        html.Append("<h1>Fitted terrain styles: do they look real?</h1>");
        html.Append("<p>For each style, three rows: guides that follow the big shape (12 pieces), rougher guides (4 pieces) and straight guides (1 piece). Each row has 2 real borders (orange frame, labelled) and 6 generated ones, drawn by the style from the guide (light grey) of another real border, at roughness 0.5.</p>");
        foreach (KeyValuePair<string, FitPlan> entry in FitPlans.All)
        {
            List<RealWindow> windows = data[entry.Key];
            TerrainStyle style = StyleRegistry.FindNewest(entry.Key) ?? throw new InvalidOperationException(entry.Key);
            html.Append($"<h2>{entry.Value.DisplayName} (version {style.Version})</h2><div class=\"grid\">");
            int[] rows = { 12, 4, 1 };
            for (int row = 0; row < rows.Length; row++)
            {
                html.Append($"<div class=\"row\">Guide of {rows[row]} piece{(rows[row] == 1 ? "" : "s")}</div>");
                for (int i = 0; i < 8; i++)
                {
                    int n = (row * 8) + i;
                    RealWindow window = windows[(n * 7919) % windows.Count];
                    List<Position> guide = MomentFit.CoarserGuide(window.Guide, rows[row]);
                    bool real = i == 0 || i == 5;
                    List<Position> line = real ? window.Real : style.Generate(guide, 0.5, 500 + n);
                    string label = real ? "REAL: " + window.Source : "generated #" + n.ToString(CultureInfo.InvariantCulture);
                    html.Append($"<div class=\"cell{(real ? " real" : "")}\">{Svg(line, guide)}{label}</div>");
                }
            }

            html.Append("</div>");
        }

        return html.Append("</body></html>").ToString();
    }

    // One small picture: the line in dark blue over its guide in grey,
    // scaled to fit, the same scale on both axes.
    private static string Svg(List<Position> line, List<Position> guide)
    {
        BoundingBox box = BoundingBox.Around(line);
        BoundingBox guideBox = BoundingBox.Around(guide);
        double minX = Math.Min(box.MinX, guideBox.MinX);
        double minY = Math.Min(box.MinY, guideBox.MinY);
        double span = Math.Max(Math.Max(box.MaxX, guideBox.MaxX) - minX, Math.Max(box.MaxY, guideBox.MaxY) - minY);
        double scale = (Size - 10) / span;
        Func<Position, string> at = p => string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0}",
            5 + ((p.X - minX) * scale), Size - 5 - ((p.Y - minY) * scale));
        StringBuilder svg = new StringBuilder($"<svg width=\"{Size}\" height=\"{Size}\">");
        svg.Append("<polyline fill=\"none\" stroke=\"#cfcfcf\" stroke-width=\"3\" points=\"");
        foreach (Position p in guide)
        {
            svg.Append(at(p)).Append(' ');
        }

        svg.Append("\"/><polyline fill=\"none\" stroke=\"#1d3557\" stroke-width=\"1\" points=\"");
        foreach (Position p in line)
        {
            svg.Append(at(p)).Append(' ');
        }

        return svg.Append("\"/></svg>").ToString();
    }
}
