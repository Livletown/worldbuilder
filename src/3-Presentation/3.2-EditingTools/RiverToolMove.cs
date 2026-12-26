// RiverToolMove.cs
//
// WHAT: the part of the River tool ("partial class") that MOVES the
// selected river (December 2026). The selected river shows a small square
// handle halfway along it; dragging the handle moves the whole river, and
// its cut or water channel with it, as one undo step (MoveSelectionCommand,
// subset 1.5, the same command the Select tool uses).
//
// WHY A HANDLE, NOT A DRAG ON THE RIVER ITSELF: with the River tool a drag
// draws a river, and a tributary is drawn by starting ON another river.
// If a drag on a river moved it, a tributary could never be started from
// the river just drawn (which is the selected one). The handle is a small
// place of its own, so drawing and moving never get in each other's way
// (only a tributary started exactly on the handle, halfway along the
// selected river, moves it instead: click elsewhere first to unselect).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Moving the selected river with its handle (see the file header).</summary>
public sealed partial class RiverTool
{
    /// <summary>Half the size of the move handle's square, in pixels.</summary>
    public const double HandleHalfPixels = 6;

    private bool moving;            // the handle is being dragged
    private Position moveStart;     // where the drag started, map units
    private Position moveOffset;    // the drag so far, map units

    /// <summary>True while the selected river is being moved with its handle.</summary>
    public bool IsMoving
    {
        get { return moving; }
    }

    /// <summary>Where the selected river's move handle is (halfway along it), in map units; null when no river is selected.</summary>
    public Position? HandlePosition
    {
        get
        {
            River? river = selection.SelectedRiver;
            return river == null || river.Line.Count < 2 ? null : Halfway(river.Line);
        }
    }

    // True (and the move starts) when a press is on the selected river's handle.
    private bool TryStartMove(Position screen)
    {
        Position? handle = HandlePosition;
        if (handle == null)
        {
            return false;
        }

        Position at = view.Viewport.ToScreen(handle.Value);
        bool onHandle = Math.Abs(at.X - screen.X) <= HandleHalfPixels + 2 && Math.Abs(at.Y - screen.Y) <= HandleHalfPixels + 2;
        if (!onHandle)
        {
            return false;
        }

        moving = true;
        moveStart = view.Viewport.ToMap(screen);
        moveOffset = new Position(0, 0);
        return true;
    }

    // The drag goes on: the offset follows the cursor.
    private void DragMove(Position screen)
    {
        Position now = view.Viewport.ToMap(screen);
        moveOffset = new Position(now.X - moveStart.X, now.Y - moveStart.Y);
        view.RedrawOverlay();
    }

    // The drag ends: the river moves by the offset (if it moved at all).
    private void FinishMove(Position screen)
    {
        DragMove(screen);
        moving = false;
        string? id = selection.SelectedId;
        Position offset = moveOffset;
        moveOffset = new Position(0, 0);
        view.RedrawOverlay();
        // A drag under 2 pixels is a shaky click on the handle: nothing moves
        // (no "River moved" undo step for a jitter).
        double draggedPixels = Math.Sqrt((offset.X * offset.X) + (offset.Y * offset.Y)) * view.Viewport.Scale;
        if (id == null || selection.SelectedRiver == null || draggedPixels < 2)
        {
            return;
        }

        double scale = view.Viewport.Scale;
        CommandResult result;
        try
        {
            result = editor.Execute(new MoveSelectionCommand(Array.Empty<string>(), Array.Empty<string>(), new[] { id },
                Array.Empty<string>(), offset, 0, ToolSettings.SnapPixels / scale, BorderRestyler.For(editor)));
        }
        catch (Exception problem)
        {
            // A hidden fault must not close the app: the editor has put the map back.
            result = CommandResult.Refused("Move river", "internal error: " + problem.Message);
        }

        StatusMessage?.Invoke(this, result.WasDone ? "River moved (Ctrl+Z puts it back)." : "River not moved: " + result.RefusalReason);
    }

    // Draws the handle of the selected river, and the river where it is
    // being dragged to.
    private void PaintMove(DrawingContext context, Viewport viewport)
    {
        River? river = selection.SelectedRiver;
        Position? handle = HandlePosition;
        if (river == null || handle == null)
        {
            return;
        }

        Pen pen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 2);
        if (moving)
        {
            for (int i = 0; i + 1 < river.Line.Count; i++)
            {
                Position a = viewport.ToScreen(Shifted(river.Line[i]));
                Position b = viewport.ToScreen(Shifted(river.Line[i + 1]));
                context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
            }
        }

        Position at = viewport.ToScreen(Shifted(handle.Value));
        Rect square = new Rect(at.X - HandleHalfPixels, at.Y - HandleHalfPixels, 2 * HandleHalfPixels, 2 * HandleHalfPixels);
        context.DrawRectangle(ToolSettings.HandleBrush, pen, square);

        // A small cross with four arms says "move".
        context.DrawLine(pen, new Point(at.X - HandleHalfPixels + 2, at.Y), new Point(at.X + HandleHalfPixels - 2, at.Y));
        context.DrawLine(pen, new Point(at.X, at.Y - HandleHalfPixels + 2), new Point(at.X, at.Y + HandleHalfPixels - 2));
    }

    private Position Shifted(Position position)
    {
        return new Position(position.X + moveOffset.X, position.Y + moveOffset.Y);
    }

    /// <summary>The position halfway along a line (by length).</summary>
    /// <param name="line">The line, at least 1 position.</param>
    /// <returns>The point at half the line's length. Example: halfway along (0,0)-(10,0)-(10,10) is (10,0).</returns>
    public static Position Halfway(IReadOnlyList<Position> line)
    {
        ArgumentNullException.ThrowIfNull(line);
        double total = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            total += SegmentMath.Distance(line[i], line[i + 1]);
        }

        double left = total / 2;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            double piece = SegmentMath.Distance(line[i], line[i + 1]);
            if (piece > 0 && left <= piece)
            {
                return SegmentMath.PointAt(line[i], line[i + 1], left / piece);
            }

            left -= piece;
        }

        return line[line.Count - 1];
    }
}
