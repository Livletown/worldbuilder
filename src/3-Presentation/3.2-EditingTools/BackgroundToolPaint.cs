// BackgroundToolPaint.cs
//
// WHAT: the drawing part of the Move image tool ("partial class"): the
// dashed frame round the picture (turned with it), its four corner
// squares, its four smaller side squares and the round turning handle
// above it (0.43.0); and which handle a press is near.
//
// WHY A SEPARATE FILE: BackgroundTool.cs reads as "what a press, a drag
// and a release do"; the drawing would hide it.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Drawing of the Move image tool (see the file header).</summary>
public sealed partial class BackgroundTool
{
    /// <summary>How far above the picture's top (in pixels) the turning handle is.</summary>
    public const double TurnHandlePixels = 28.0;

    // The corner squares' half-size, and how near the cursor must be to grab one, in pixels.
    private const double HandlePixels = 5;
    private const double GrabPixels = 9;

    // The image is never made smaller than this many pixels across on screen.
    private const double SmallestPixels = 8;

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        BackgroundImage? image = editor.Background;
        if (image == null)
        {
            return;
        }

        BackgroundFrame frame = candidate ?? new BackgroundFrame(image.Area, image.AngleDegrees);
        IBrush blue = new SolidColorBrush(ToolSettings.SelectionColour);
        Pen dashed = new Pen(blue, 1.5, new DashStyle(new double[] { 4, 3 }, 0));
        Pen solid = new Pen(blue, 1.5);
        List<Position> corners = frame.Corners();
        for (int i = 0; i < corners.Count; i++)
        {
            Line(context, dashed, viewport.ToScreen(corners[i]), viewport.ToScreen(corners[(i + 1) % corners.Count]));
        }

        foreach (Position corner in corners)
        {
            Square(context, solid, viewport.ToScreen(corner), HandlePixels);
        }

        foreach (Position middle in frame.SideMiddles())
        {
            Square(context, solid, viewport.ToScreen(middle), HandlePixels * 0.75);
        }

        Position top = viewport.ToScreen(frame.SideMiddles()[0]);
        Position handle = TurnHandle(frame, viewport);
        Line(context, solid, top, handle);
        context.DrawEllipse(ToolSettings.HandleBrush, solid, new Point(handle.X, handle.Y), HandlePixels, HandlePixels);
    }

    // The round turning handle, in screen pixels: beyond the middle of the
    // picture's top, along the picture's own "up" (turned with it).
    private static Position TurnHandle(BackgroundFrame frame, Viewport viewport)
    {
        Position top = viewport.ToScreen(frame.SideMiddles()[0]);
        Position centre = viewport.ToScreen(frame.Centre);
        double length = SegmentMath.Distance(top, centre);
        if (length <= 0)
        {
            return new Position(top.X, top.Y - TurnHandlePixels);
        }

        double scale = TurnHandlePixels / length;
        return new Position(top.X + ((top.X - centre.X) * scale), top.Y + ((top.Y - centre.Y) * scale));
    }

    // The index of the map position within grabbing distance of a screen
    // position, or -1.
    private int Near(List<Position> places, Position screen)
    {
        for (int i = 0; i < places.Count; i++)
        {
            if (SegmentMath.Distance(view.Viewport.ToScreen(places[i]), screen) <= GrabPixels)
            {
                return i;
            }
        }

        return -1;
    }

    private static void Square(DrawingContext context, Pen pen, Position at, double half)
    {
        context.DrawRectangle(ToolSettings.HandleBrush, pen, new Rect(at.X - half, at.Y - half, 2 * half, 2 * half));
    }

    private static void Line(DrawingContext context, Pen pen, Position a, Position b)
    {
        context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
    }
}
