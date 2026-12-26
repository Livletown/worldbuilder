// TransformToolPaint.cs
//
// WHAT: the drawing part of the Scale and rotate tool ("partial class"):
// the dashed box round the selection, its four corner squares, its four
// side squares (stretch one way, 0.43.0) and the round turning handle
// above it, and, while a handle is dragged, the
// selection's outlines resized and turned as they will be.
//
// WHY A SEPARATE FILE: TransformTool.cs reads as "what a press, a drag and
// a release do"; the drawing would hide it.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Drawing of the Scale and rotate tool (see the file header).</summary>
public sealed partial class TransformTool
{
    // While dragging, the outlines of at most this many provinces are
    // previewed; past that, only the turned box (as in SelectToolMove.cs).
    private const int MostOutlinesInPreview = 300;

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        BoundingBox? box = SelectionBox();
        if (box == null)
        {
            return;
        }

        selection.PaintSelectionOutlines(context, viewport);
        IBrush blue = new SolidColorBrush(ToolSettings.SelectionColour);
        Pen dashed = new Pen(blue, 1) { DashStyle = DashStyle.Dash };
        Pen solid = new Pen(blue, 1.5);
        List<Position> corners = Corners(box.Value);
        for (int i = 0; i < corners.Count; i++)
        {
            DrawSegment(context, dashed, viewport.ToScreen(corners[i]), viewport.ToScreen(corners[(i + 1) % corners.Count]));
        }

        foreach (Position corner in corners)
        {
            Position at = viewport.ToScreen(corner);
            context.DrawRectangle(ToolSettings.HandleBrush, solid, new Rect(at.X - HandlePixels, at.Y - HandlePixels, 2 * HandlePixels, 2 * HandlePixels));
        }

        // The side squares are a little smaller, so they read as "one way only".
        double side = HandlePixels * 0.75;
        foreach (Position middle in Sides(box.Value))
        {
            Position at = viewport.ToScreen(middle);
            context.DrawRectangle(ToolSettings.HandleBrush, solid, new Rect(at.X - side, at.Y - side, 2 * side, 2 * side));
        }

        Position handle = TurnHandle(box.Value, viewport);
        Position topMiddle = viewport.ToScreen(new Position((box.Value.MinX + box.Value.MaxX) / 2, box.Value.MinY));
        DrawSegment(context, solid, topMiddle, handle);
        context.DrawEllipse(ToolSettings.HandleBrush, solid, new Point(handle.X, handle.Y), HandlePixels, HandlePixels);

        if (grab != Grab.None)
        {
            PaintPreview(context, viewport, corners);
        }
    }

    // The four corners of a box, going round from the top left.
    private static List<Position> Corners(BoundingBox box)
    {
        return AreaSelection.Rectangle(new Position(box.MinX, box.MinY), new Position(box.MaxX, box.MaxY));
    }

    // The middles of the box's four sides: top, right, bottom, left (the
    // order TransformTool.Pressed relies on).
    private static List<Position> Sides(BoundingBox box)
    {
        double middleX = (box.MinX + box.MaxX) / 2;
        double middleY = (box.MinY + box.MaxY) / 2;
        return new List<Position>
        {
            new Position(middleX, box.MinY),
            new Position(box.MaxX, middleY),
            new Position(middleX, box.MaxY),
            new Position(box.MinX, middleY),
        };
    }

    // The turning handle, in screen pixels: above the middle of the box's top.
    private static Position TurnHandle(BoundingBox box, Viewport viewport)
    {
        Position topMiddle = viewport.ToScreen(new Position((box.MinX + box.MaxX) / 2, box.MinY));
        return new Position(topMiddle.X, topMiddle.Y - TurnHandlePixels);
    }

    private void PaintPreview(DrawingContext context, Viewport viewport, List<Position> boxCorners)
    {
        ProvinceShapes? shapes = view.Shapes;
        if (shapes == null)
        {
            return;
        }

        ShapeTransform preview = new ShapeTransform(new Position(0, 0), centre, scaleX, scaleY, angle);
        Pen pen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 2);
        if (selection.Selected.Count > MostOutlinesInPreview)
        {
            DrawOutline(context, viewport, pen, boxCorners, preview);
            return;
        }

        foreach (string provinceId in selection.Selected)
        {
            if (shapes.Has(provinceId))
            {
                foreach (IReadOnlyList<Position> outline in shapes.OutlinesOf(provinceId))
                {
                    DrawOutline(context, viewport, pen, outline, preview);
                }
            }
        }
    }

    private static void DrawOutline(DrawingContext context, Viewport viewport, Pen pen, IReadOnlyList<Position> outline, ShapeTransform preview)
    {
        for (int i = 0; i < outline.Count; i++)
        {
            Position a = viewport.ToScreen(preview.Apply(outline[i]));
            Position b = viewport.ToScreen(preview.Apply(outline[(i + 1) % outline.Count]));
            DrawSegment(context, pen, a, b);
        }
    }

    private static void DrawSegment(DrawingContext context, Pen pen, Position a, Position b)
    {
        context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
    }
}
