// SplitToolPaint.cs
//
// WHAT: another part of the SplitTool class: how the preview is drawn on
// top of the map. The province to split gets a blue outline; the new
// borders are drawn as they will look (styles applied), in dark red; each
// pinned centre is a small circle: filled purple when its province has its
// own border style, larger when selected.
//
// WHY A SEPARATE FILE: SplitTool.cs keeps what the tool does; this file
// keeps what it shows, so both stay short.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Drawing of the Split tool's preview (see SplitTool.cs).</summary>
public sealed partial class SplitTool
{
    // The colour of pins whose province has its own border style (the prototype's purple).
    private static readonly Color OwnStyleColour = Color.FromRgb(0x7B, 0x3F, 0xB5);

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (ProvinceId == null || !editor.Map.HasProvince(ProvinceId))
        {
            return;
        }

        Pen outline = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 3);
        foreach (IReadOnlyList<Position> ring in editor.Map.OutlinesOf(ProvinceId))
        {
            DrawLine(context, viewport, outline, ring, true);
        }

        Pen border = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 1.5);
        foreach (List<Position> line in previewLines)
        {
            DrawLine(context, viewport, border, line, false);
        }

        for (int i = 0; i < pins.Count; i++)
        {
            Position at = viewport.ToScreen(pins[i].Where);
            IBrush fill = new SolidColorBrush(pins[i].OwnStyle != null ? OwnStyleColour : Colors.White);
            double radius = i == SelectedPin ? 7 : 5;
            context.DrawEllipse(fill, new Pen(Brushes.Black, 1.5), new Point(at.X, at.Y), radius, radius);
        }
    }

    private static void DrawLine(DrawingContext context, Viewport viewport, Pen pen, IReadOnlyList<Position> line, bool closed)
    {
        int count = closed ? line.Count : line.Count - 1;
        for (int i = 0; i < count; i++)
        {
            Position a = viewport.ToScreen(line[i]);
            Position b = viewport.ToScreen(line[(i + 1) % line.Count]);
            context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }
    }
}
