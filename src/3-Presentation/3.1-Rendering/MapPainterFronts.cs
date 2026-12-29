// MapPainterFronts.cs
//
// WHAT: another part of the MapPainter class ("partial class"): draws the
// fronts and arrows of the Conquests view over the map, under the names of
// states. What is drawn is decided in FrontDrawing.cs.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Fronts and arrows (see the file header).</summary>
public sealed partial class MapPainter
{
    /// <summary>The Conquests view whose fronts are drawn, or null (the default) for none.</summary>
    public ConquestView? Conquests { get; set; }

    /// <summary>Draws the fronts and arrows of the Conquests view, if it is shown.</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    public void PaintFronts(DrawingContext context, Viewport viewport, Size size)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (Conquests == null)
        {
            return;
        }

        using (context.PushClip(new Rect(size)))
        {
            foreach (FrontMark mark in FrontDrawing.MarksOf(Conquests, viewport))
            {
                PaintMark(context, mark);
            }
        }
    }

    private void PaintMark(DrawingContext context, FrontMark mark)
    {
        if (mark.Points.Count < 2)
        {
            return;
        }

        StreamGeometry shape = new StreamGeometry();
        using (StreamGeometryContext draw = shape.Open())
        {
            draw.BeginFigure(new Point(mark.Points[0].X, mark.Points[0].Y), mark.Fill != null);
            for (int i = 1; i < mark.Points.Count; i++)
            {
                draw.LineTo(new Point(mark.Points[i].X, mark.Points[i].Y));
            }

            draw.EndFigure(mark.Closed);
        }

        // Dashes end flat: round ends would fill the gaps between them.
        DashStyle? dashes = mark.Dashed ? new DashStyle(FrontDrawing.Dashes, 0) : null;
        Pen pen = new Pen(BrushOf(mark.Stroke), mark.Width, dashes, mark.Dashed ? PenLineCap.Flat : PenLineCap.Round, PenLineJoin.Round);
        context.DrawGeometry(mark.Fill == null ? null : BrushOf(mark.Fill.Value), pen, shape);
    }
}
