// BackgroundTool.cs
//
// WHAT: the "Move image" tool (step 13, the project owner's wish): move
// and resize the background image that is traced over.
//   - Drag inside the image: it moves with the mouse.
//   - Drag one of its four corner squares: it grows or shrinks, the
//     opposite corner staying still. The image keeps its proportions, so
//     a traced map is never squashed.
//   - While dragging, only a frame is drawn; the image itself jumps to its
//     new place when the button is released (redrawing a large picture
//     under 5,000 provinces at every mouse move would be slow).
//
// WHY A TOOL: like Inkscape, where a picture is moved with the selection
// tool and resized with its corner handles. The map's provinces must not
// move by accident while the picture is placed, so it is a tool of its own.
//
// The new place goes through MapEditor.SetBackground: it is saved in the
// map file (the "background" field, which always held the image's place:
// no file format change). It is not a step of the map's undo history, like
// the rest of the background image (MapEditorBackground.cs explains why),
// but while this tool is in use, Ctrl+Z and Ctrl+Y take back and put back
// the image's moves (IUndoesOwnSteps; the project owner's request after
// 0.15.0). The tool keeps those places itself; they are forgotten when
// another picture is chosen.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Moves and resizes the background image (see the file header).</summary>
public sealed class BackgroundTool : IMapTool, IUndoesOwnSteps
{
    // The corner squares' half-size, and how near the cursor must be to grab one, in pixels.
    private const double HandlePixels = 5;
    private const double GrabPixels = 9;

    // The image is never made smaller than this many pixels across on screen.
    private const double SmallestPixels = 8;

    private readonly MapView view;
    private readonly MapEditor editor;

    private bool moving;
    private bool resizing;
    private Position grabbedAt;      // map position where a move started
    private Position fixedCorner;    // the corner that stays still while resizing
    private BoundingBox? candidate;  // the new place while dragging

    // Earlier places of the image (Ctrl+Z), the latest last, and places
    // taken back (Ctrl+Y). Each remembers the picture it belongs to.
    private readonly List<BackgroundImage> earlier = new List<BackgroundImage>();
    private readonly List<BackgroundImage> takenBack = new List<BackgroundImage>();

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The editor that holds the background image.</param>
    public BackgroundTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        BackgroundImage? image = editor.Background;
        if (image == null)
        {
            StatusMessage?.Invoke(this, "No background image: choose one first (Map > Background image...).");
            return;
        }

        int corner = CornerNear(image.Area, screen);
        Position where = view.Viewport.ToMap(screen);
        if (corner >= 0)
        {
            resizing = true;
            fixedCorner = Corners(image.Area)[(corner + 2) % 4];  // the opposite corner
        }
        else if (image.Area.Contains(where))
        {
            moving = true;
            grabbedAt = where;
        }
        else
        {
            StatusMessage?.Invoke(this, "Drag inside the image to move it, or a corner square to resize it.");
        }
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        BackgroundImage? image = editor.Background;
        if (image == null || !buttonDown || (!moving && !resizing))
        {
            return;
        }

        Position where = view.Viewport.ToMap(screen);
        candidate = moving ? Moved(image.Area, where) : Resized(image.Area, where);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        BackgroundImage? image = editor.Background;
        BoundingBox? place = candidate;
        Cancel();
        if (image == null || place == null || !BackgroundImage.IsValidArea(place.Value))
        {
            return;
        }

        earlier.Add(image);
        takenBack.Clear();
        editor.SetBackground(new BackgroundImage(image.FileName, place.Value));
        StatusMessage?.Invoke(this, "Background image placed. Its place is saved with the map (Ctrl+Z takes it back).");
    }

    /// <inheritdoc/>
    public string? UndoOwnStep()
    {
        if (moving || resizing)
        {
            Cancel();
            return "the image move in progress";
        }

        return Swap(earlier, takenBack) ? "the image's last move" : null;
    }

    /// <inheritdoc/>
    public string? RedoOwnStep()
    {
        if (moving || resizing)
        {
            return null;
        }

        return Swap(takenBack, earlier) ? "the image's move" : null;
    }

    /// <inheritdoc/>
    public void ForgetRedo()
    {
        takenBack.Clear();
    }

    /// <summary>Forgets every move of the image (called when the image is removed or replaced, so that
    /// choosing the same file again does not bring back the old moves).</summary>
    public void ForgetMoves()
    {
        earlier.Clear();
        takenBack.Clear();
    }

    // Puts the image back at the latest place of "from", and remembers the
    // present place in "to". False when "from" holds no place of the
    // picture shown now (another picture was chosen meanwhile: both lists
    // are then forgotten).
    private bool Swap(List<BackgroundImage> from, List<BackgroundImage> to)
    {
        BackgroundImage? image = editor.Background;
        if (from.Count == 0 || image == null || from[from.Count - 1].FileName != image.FileName)
        {
            earlier.Clear();
            takenBack.Clear();
            return false;
        }

        BackgroundImage place = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        to.Add(image);
        editor.SetBackground(place);
        return true;
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        moving = false;
        resizing = false;
        candidate = null;
        view.RedrawOverlay();
    }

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

        BoundingBox box = candidate ?? image.Area;
        Position topLeft = viewport.ToScreen(new Position(box.MinX, box.MinY));
        Position bottomRight = viewport.ToScreen(new Position(box.MaxX, box.MaxY));
        Pen frame = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 1.5, new DashStyle(new double[] { 4, 3 }, 0));
        context.DrawRectangle(null, frame, new Rect(new Point(topLeft.X, topLeft.Y), new Point(bottomRight.X, bottomRight.Y)));
        Pen handleEdge = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 1.5);
        foreach (Position corner in Corners(box))
        {
            Position at = viewport.ToScreen(corner);
            context.DrawRectangle(Brushes.White, handleEdge,
                new Rect(at.X - HandlePixels, at.Y - HandlePixels, 2 * HandlePixels, 2 * HandlePixels));
        }
    }

    // The area moved by the mouse's way since the press.
    private BoundingBox Moved(BoundingBox area, Position where)
    {
        double dx = where.X - grabbedAt.X;
        double dy = where.Y - grabbedAt.Y;
        return new BoundingBox(area.MinX + dx, area.MinY + dy, area.MaxX + dx, area.MaxY + dy);
    }

    // The area resized so that the dragged corner follows the mouse, the
    // opposite corner stays still, and the proportions are kept (the
    // larger of the two scales wins, so the corner never lags behind).
    private BoundingBox Resized(BoundingBox area, Position where)
    {
        double width = area.MaxX - area.MinX;
        double height = area.MaxY - area.MinY;
        double scale = Math.Max(Math.Abs(where.X - fixedCorner.X) / width, Math.Abs(where.Y - fixedCorner.Y) / height);
        double smallest = SmallestPixels / view.Viewport.Scale / Math.Min(width, height);
        scale = Math.Max(scale, smallest);

        // The new box lies on the side of the fixed corner where the mouse is.
        double newWidth = width * scale;
        double newHeight = height * scale;
        double minX = where.X >= fixedCorner.X ? fixedCorner.X : fixedCorner.X - newWidth;
        double minY = where.Y >= fixedCorner.Y ? fixedCorner.Y : fixedCorner.Y - newHeight;
        return new BoundingBox(minX, minY, minX + newWidth, minY + newHeight);
    }

    // The corner within grabbing distance of a screen position (0 top-left,
    // then clockwise), or -1.
    private int CornerNear(BoundingBox area, Position screen)
    {
        Position[] corners = Corners(area);
        for (int i = 0; i < corners.Length; i++)
        {
            if (SegmentMath.Distance(view.Viewport.ToScreen(corners[i]), screen) <= GrabPixels)
            {
                return i;
            }
        }

        return -1;
    }

    // The four corners: top-left, top-right, bottom-right, bottom-left
    // (so corner i + 2 is always the opposite one).
    private static Position[] Corners(BoundingBox box)
    {
        return new[]
        {
            new Position(box.MinX, box.MinY),
            new Position(box.MaxX, box.MinY),
            new Position(box.MaxX, box.MaxY),
            new Position(box.MinX, box.MaxY),
        };
    }
}
