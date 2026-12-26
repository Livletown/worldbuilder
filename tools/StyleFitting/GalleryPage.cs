// GalleryPage.cs
//
// WHAT: writes the gallery page the project owner checks the fitted styles with: for
// each fitted style, three rows, one per coarseness of guide (12 pieces:
// the guide follows the big shape; 4 pieces; 1 piece: a straight line).
// Each row has 2 real borders (orange frame, labelled) and 6 borders the
// style generated from other real guides, drawn as small pictures with the
// guide in light grey. 5 styles x 18 = 90 generated borders.
//
// WHY: statistics say the borders are "on average" like real ones; only a
// person can say whether they look real. The project owner approves (or not) the
// fitted styles from this page before they are merged.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Tools.StyleFitting;

/// <summary>Builds the gallery page (see the file header).</summary>
public static class GalleryPage
{
    private const int Size = 210;

    // The page's only script: clicks cycle a border through real / wrong /
    // unmarked; "Copy my choices" writes the marks as text (and shows them,
    // in case copying is not allowed). Choices are kept in this browser.
    private const string Script = """
        <script>{
        const cells=[...document.querySelectorAll('.pick')];
        let saved={};try{saved=JSON.parse(localStorage.getItem('gallery-6b-3')||'{}')}catch(e){}
        const show=()=>{const n=cells.filter(c=>c.classList.contains('good')||c.classList.contains('bad')).length;document.getElementById('count').textContent=n+' marked'};
        cells.forEach(c=>{const v=saved[c.dataset.id];if(v)c.classList.add(v);
          c.addEventListener('click',()=>{const v=c.classList.contains('good')?'bad':c.classList.contains('bad')?'':'good';
            c.classList.remove('good','bad');if(v)c.classList.add(v);saved[c.dataset.id]=v;
            try{localStorage.setItem('gallery-6b-3',JSON.stringify(saved))}catch(e){}show()})});
        show();
        document.getElementById('copy').addEventListener('click',()=>{
          const pick=k=>cells.filter(c=>c.classList.contains(k)).map(c=>c.dataset.id);
          const text='Looks real:\n'+pick('good').join('\n')+'\n\nLooks wrong:\n'+pick('bad').join('\n');
          const out=document.getElementById('out');out.value=text;out.style.display='block';
          navigator.clipboard.writeText(text).then(()=>{document.getElementById('copy').textContent='Copied'}).catch(()=>{out.select()})});
        }</script>
        """;

    /// <summary>Builds the page.</summary>
    /// <param name="data">The real windows by style.</param>
    /// <returns>The HTML text.</returns>
    public static string Build(Dictionary<string, List<RealWindow>> data)
    {
        StringBuilder html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Worldbuilder: fitted terrain styles</title>");
        html.Append("<style>body{font-family:system-ui,sans-serif;margin:24px;background:#f4f2ec;color:#222}h2{margin-top:36px}");
        html.Append(".grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(222px,1fr));gap:8px}.cell{background:#fff;border:1px solid #ccc;border-radius:4px;padding:4px;font-size:11px}");
        html.Append(".real{border:2px solid #b0602a}.row{grid-column:1/-1;font-weight:600;margin-top:6px}.pick{font:inherit;text-align:left;cursor:pointer;color:inherit}.pick:focus-visible{outline:3px solid #1d3557}.good{background:#dff3e2;border:3px solid #2e7d32}.bad{background:#fbe1e1;border:3px solid #c62828}.mark{display:block;font-weight:700;min-height:14px}.good .mark::before{content:\"Looks real\"}.bad .mark::before{content:\"Looks wrong\"}#bar{position:sticky;top:0;z-index:2;background:#f4f2ec;padding:10px 0;border-bottom:1px solid #ccc;display:flex;gap:12px;align-items:center;flex-wrap:wrap}#bar button{font:inherit;min-height:44px;padding:0 16px;border-radius:6px;border:1px solid #1d3557;background:#1d3557;color:#fff;cursor:pointer}#out{width:100%;min-height:60px;font:12px monospace;display:none}svg{display:block}</style></head><body>");
        html.Append("<h1>Fitted terrain styles: do they look real?</h1>");
        html.Append("<p><b>How to answer:</b> click a generated border once for <b>Looks real</b> (green), twice for <b>Looks wrong</b> (red), three times to clear it. Mark only those you have an opinion on. Then press <b>Copy my choices</b> and paste the text into the chat.</p>");
        html.Append("<div id=\"bar\"><span id=\"count\">0 marked</span><button type=\"button\" id=\"copy\">Copy my choices</button><textarea id=\"out\" readonly></textarea></div>");
        html.Append("<p><b>Third round</b> (after your questionnaire): political borders now have straight runs, fewer small zigzags and squarer bulges; mountain borders on straight guides wave less regularly; rocky coast and mountain use the squarer setting you preferred (your taste, not the data). For each style, three rows: guides that follow the big shape (12 pieces), rougher guides (4 pieces) and straight guides (1 piece), plus a fourth row with an even squarer variant, so you can compare. Each row has 2 real borders (orange frame, labelled) and 6 generated ones, drawn by the style from the guide (light grey) of another real border, at roughness 0.5.</p>");
        foreach (KeyValuePair<string, FitPlan> entry in FitPlans.All)
        {
            List<RealWindow> windows = entry.Value.WindowsFrom(data[entry.Key]);
            TerrainStyle style = StyleRegistry.FindNewest(entry.Key) ?? throw new InvalidOperationException(entry.Key);
            html.Append($"<h2>{entry.Value.DisplayName} (version {style.Version})</h2><div class=\"grid\">");
            // Rows: guides of 12, 4 and 1 pieces, then (styles with squareness)
            // a "squarer" variant on 4-piece guides, for the project owner to compare.
            FittedSettings settings = FittedStyles.SettingsOf(entry.Key)!;
            TerrainStyle squarer = new FittedStyle(entry.Key, style.Version, style.DisplayName, settings with { Squareness = (settings.Squareness * 3) + 2 });
            int[] rows = settings.Squareness > 0 ? new[] { 12, 4, 1, 4 } : new[] { 12, 4, 1 };
            for (int row = 0; row < rows.Length; row++)
            {
                bool variant = row == 3;
                html.Append(variant
                    ? "<div class=\"row\">Squarer variant (not fitted: squareness " + ((settings.Squareness * 3) + 2).ToString("0.0", CultureInfo.InvariantCulture) + " instead of " + settings.Squareness.ToString("0.0", CultureInfo.InvariantCulture) + "), guide of 4 pieces</div>"
                    : $"<div class=\"row\">Guide of {rows[row]} piece{(rows[row] == 1 ? "" : "s")}</div>");
                for (int i = 0; i < 8; i++)
                {
                    int n = (row * 8) + i;
                    RealWindow window = windows[(n * 7919) % windows.Count];
                    List<Position> guide = MomentFit.CoarserGuide(window.Guide, rows[row]);
                    bool real = i == 0 || i == 5;
                    List<Position> line = real ? window.Real : (variant ? squarer : style).Generate(guide, 0.5, 500 + n);
                    string label = real ? "REAL: " + window.Source : (variant ? "squarer #" : "generated #") + n.ToString(CultureInfo.InvariantCulture);
                    string id = entry.Key + (variant ? " squarer #" : " #") + n.ToString(CultureInfo.InvariantCulture) + " (" + rows[row].ToString(CultureInfo.InvariantCulture) + " pieces)";
                    html.Append(real
                        ? $"<div class=\"cell real\">{Svg(line, guide)}{label}</div>"
                        : $"<button type=\"button\" class=\"cell pick\" data-id=\"{id}\">{Svg(line, guide)}{label}<span class=\"mark\"></span></button>");
                }
            }

            html.Append("</div>");
        }

        html.Append(Script);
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
