// VisualPage.cs
//
// WHAT: draws a set of example situations (before and after adding a line)
// into one web page, so a person can SEE what the border graph does:
// artifacts/visual-tests/border-graph.html (open it in any browser).
//
// WHY: the design document asks for "a visual test page" in step 2a. Numbers
// in a test ("4 borders, 5 points") are hard to picture; a drawing makes a
// wrong junction or a missing cut obvious at a glance. The page is made by
// a normal test (VisualPageTests.cs), so it is rebuilt by every test run.
//
// How to read the page: grey dashed = the line as drawn by the user;
// coloured lines = the resulting borders (one colour per border); black
// dots = junction points, with their degree (number of border ends) beside.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

/// <summary>One example: lines drawn one after the other, with a title and an explanation.</summary>
internal sealed record VisualCase(string Title, string Explanation, double SnapDistance, double[][] Lines);

internal static class VisualPage
{
    private static readonly string[] Colours =
    {
        "#1f77b4", "#d62728", "#2ca02c", "#9467bd", "#ff7f0e", "#17becf", "#8c564b", "#e377c2", "#7f7f7f", "#bcbd22",
    };

    /// <summary>Draws every case and writes the page. Returns the page's path.</summary>
    public static string Write(IReadOnlyList<VisualCase> cases)
    {
        StringBuilder html = new StringBuilder();
        html.Append("<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\"><title>Worldbuilder: border graph visual tests</title>\n");
        html.Append("<style>body{font-family:sans-serif;margin:24px;background:#fafafa}.case{display:inline-block;vertical-align:top;width:300px;margin:0 16px 24px 0}");
        html.Append("svg{background:#fff;border:1px solid #ccc}p{font-size:13px;color:#333}</style></head><body>\n");
        html.Append("<h1>Border graph: visual tests (step 2a)</h1>\n");
        html.Append("<p>Grey dashed: the lines as drawn. Coloured: the resulting borders, one colour each. ");
        html.Append("Black dots: junction points, with the number of border ends meeting there.</p>\n");
        foreach (VisualCase visualCase in cases)
        {
            AppendCase(html, visualCase);
        }

        html.Append("</body></html>\n");
        string folder = Path.Combine(RepositoryFolder(), "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "border-graph.html");
        File.WriteAllText(path, html.ToString());
        return path;
    }

    private static void AppendCase(StringBuilder html, VisualCase visualCase)
    {
        BorderGraph graph = new BorderGraph();
        List<Position> everything = new List<Position>();
        foreach (double[] xy in visualCase.Lines)
        {
            Position[] line = Shapes.Line(xy);
            everything.AddRange(line);
            graph.AddLine(line, visualCase.SnapDistance);
        }

        GraphChecks.AssertClean(graph, visualCase.SnapDistance);
        BoundingBox box = BoundingBox.Around(everything).Grow(1.5);
        double scale = 280 / Math.Max(box.MaxX - box.MinX, box.MaxY - box.MinY);

        html.Append("<div class=\"case\"><h3>").Append(visualCase.Title).Append("</h3>\n");
        html.Append("<svg width=\"300\" height=\"300\" viewBox=\"-10 -10 300 300\">\n");
        foreach (double[] xy in visualCase.Lines)
        {
            AppendPolyline(html, Shapes.Line(xy), box, scale, "stroke:#bbb;stroke-width:6;stroke-dasharray:6 4;fill:none");
        }

        int colour = 0;
        foreach (Border border in graph.Borders)
        {
            string style = "stroke:" + Colours[colour % Colours.Length] + ";stroke-width:2.5;fill:none";
            AppendPolyline(html, graph.FullLine(border), box, scale, style);
            colour++;
        }

        foreach (MapPoint point in graph.Points)
        {
            string x = Number((point.Position.X - box.MinX) * scale);
            string y = Number((point.Position.Y - box.MinY) * scale);
            html.Append($"<circle cx=\"{x}\" cy=\"{y}\" r=\"4\" fill=\"#000\"/>");
            html.Append($"<text x=\"{x}\" y=\"{y}\" dx=\"6\" dy=\"-6\" font-size=\"12\">{graph.DegreeOf(point.Id)}</text>\n");
        }

        html.Append("</svg>\n<p>").Append(visualCase.Explanation).Append("<br><b>Result:</b> ");
        html.Append($"{graph.BorderCount} borders, {graph.PointCount} junctions.</p></div>\n");
    }

    private static void AppendPolyline(StringBuilder html, IReadOnlyList<Position> line, BoundingBox box, double scale, string style)
    {
        html.Append("<polyline style=\"").Append(style).Append("\" points=\"");
        foreach (Position p in line)
        {
            html.Append(Number((p.X - box.MinX) * scale)).Append(',').Append(Number((p.Y - box.MinY) * scale)).Append(' ');
        }

        html.Append("\"/>\n");
    }

    // Invariant culture: a dot as decimal separator on every computer.
    internal static string Number(double value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    // The repository's top folder: the first folder above the tests that holds global.json.
    internal static string RepositoryFolder()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "global.json")))
        {
            folder = folder.Parent;
        }

        if (folder == null)
        {
            throw new InvalidOperationException("Could not find the repository folder (no global.json above the tests).");
        }

        return folder.FullName;
    }
}
