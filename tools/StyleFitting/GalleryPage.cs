// GalleryPage.cs
//
// WHAT: writes the gallery page Alban checks the fitted styles with: for
// each fitted style, 4 real borders (labelled "real") and 20 borders the
// style generated from other real guides, all drawn as small pictures with
// the guide in light grey. 5 styles x 20 = 100 generated borders.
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
    private const int Size = 230;

    /// <summary>Builds the page.</summary>
    /// <param name="data">The real windows by style.</param>
    /// <returns>The HTML text.</returns>
    public static string Build(Dictionary<string, List<RealWindow>> data)
    {
        StringBuilder html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Worldbuilder: fitted terrain styles</title>");
        html.Append("<style>body{font-family:system-ui,sans-serif;margin:24px;background:#f4f2ec;color:#222}h2{margin-top:36px}");
        html.Append(".grid{display:flex;flex-wrap:wrap;gap:8px}.cell{background:#fff;border:1px solid #ccc;border-radius:4px;padding:4px;font-size:11px}");
        html.Append(".real{border:2px solid #b0602a}svg{display:block}</style></head><body>");
        html.Append("<h1>Fitted terrain styles: do they look real?</h1>");
        html.Append("<p>For each style: 4 real borders (orange frame, labelled) and 20 generated ones, each drawn by the style from the guide (light grey) of another real border, at roughness 0.5. Land is on the right of the direction of drawing.</p>");
        foreach (KeyValuePair<string, FitPlan> entry in FitPlans.All)
        {
            List<RealWindow> windows = data[entry.Key];
            TerrainStyle style = StyleRegistry.FindNewest(entry.Key) ?? throw new InvalidOperationException(entry.Key);
            html.Append($"<h2>{entry.Value.DisplayName} (version {style.Version})</h2><div class=\"grid\">");
            for (int i = 0; i < 24; i++)
            {
                RealWindow window = windows[(i * 7919) % windows.Count];
                bool real = i % 6 == 0;
                List<Position> line = real ? window.Real : style.Generate(window.Guide, 0.5, 500 + i);
                string label = real ? "REAL: " + window.Source : "generated #" + i.ToString(CultureInfo.InvariantCulture);
                html.Append($"<div class=\"cell{(real ? " real" : "")}\">{Svg(line, window.Guide)}{label}</div>");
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
