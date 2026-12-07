// BackgroundTool.cs
//
// WHAT: the "Move image" tool (step 13, the project owner's wish): move,
// resize, stretch and turn the background image that is traced over.
//   - Drag inside the image: it moves with the mouse.
//   - Drag one of its four corner squares: it grows or shrinks, the
//     opposite corner staying still. The image keeps its proportions, so
//     a traced map is never squashed by accident; with Shift held when
//     pressing, width and height follow the mouse each on its own (0.42.0).
//   - Drag one of the four side squares (0.42.0, the project owner's
//     request "resize not proportionally"): only the width (left and
//     right squares) or only the height (top and bottom) changes, the
//     opposite side staying still. (The Scale and rotate tool's side
//     squares stretch provinces round their centre instead, as its corners
//     always did: a picture is placed against a fixed edge, a selection
//     stays where it is.)
//   - Drag the round handle above the image (0.42.0, "rotate the
//     background image"): it turns round its centre; with Shift held when
//     pressing, by steps of 15 degrees (0 included, to straighten it).
//   - While dragging, only a frame is drawn; the image itself jumps to its
//     new place when the button is released (redrawing a large picture
//     under 5,000 provinces at every mouse move would be slow).
//
// A turned image is resized in ITS OWN directions (BackgroundFrame.cs):
// the side squares of a picture turned 30 degrees stretch it along its
// turned sides, as in Inkscape.
//
// WHY A TOOL: like Inkscape, where a picture is moved with the selection
// tool and resized with its corner handles. The map's provinces must not
// move by accident while the picture is placed, so it is a tool of its own.
//
// The new place goes through MapEditor.SetBackground, as one step of the
// map's undo history named "Move image" or "Turn image" (since the version
// after 0.18.0, when the background images joined the history:
// MapEditorBackground.cs). It is saved in the map file. Ctrl+Z during a
// drag drops the drag (IUndoesOwnSteps); otherwise Ctrl+Z takes back the
// last step of the history, whatever tool is in use.

using System;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Moves, resizes, stretches and turns the background image (see the file header).</summary>
public sealed partial class BackgroundTool : IMapTool, IUndoesOwnSteps
{
    /// <summary>With Shift on the round handle, the angle moves by steps of this many degrees.</summary>
    public const double AngleStepDegrees = 15.0;

    private readonly MapView view;
    private readonly MapEditor editor;

    private Drag drag = Drag.None;
    private bool shiftPressed;
    private int handle;                  // the corner (0 to 3) or side (0 top, 1 right, 2 bottom, 3 left) held
    private Position grabbedAt;          // map position where the drag started
    private BackgroundFrame? pressed;    // the image's frame when the drag started
    private BackgroundFrame? candidate;  // the new frame while dragging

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

    // What the drag in progress does.
    private enum Drag
    {
        None,
        Move,
        Corner,
        Side,
        Turn,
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

        BackgroundFrame frame = new BackgroundFrame(image.Area, image.AngleDegrees);
        Position where = view.Viewport.ToMap(screen);
        pressed = frame;
        grabbedAt = where;
        shiftPressed = extend;
        drag = Drag.None;
        int corner = Near(frame.Corners(), screen);
        int side = Near(frame.SideMiddles(), screen);
        if (SegmentMath.Distance(TurnHandle(frame, view.Viewport), screen) <= GrabPixels)
        {
            drag = Drag.Turn;
        }
        else if (corner >= 0)
        {
            drag = Drag.Corner;
            handle = corner;
        }
        else if (side >= 0)
        {
            drag = Drag.Side;
            handle = side;
        }
        else if (frame.Contains(where))
        {
            drag = Drag.Move;
        }
        else
        {
            StatusMessage?.Invoke(this, "Drag inside the image to move it, a corner square to resize it (Shift: free stretch), "
                + "a side square to stretch it one way, or the round handle to turn it (Shift: 15 degree steps).");
        }
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (!buttonDown || drag == Drag.None || pressed == null)
        {
            return;
        }

        Position where = view.Viewport.ToMap(screen);
        double smallest = SmallestPixels / view.Viewport.Scale;
        candidate = drag switch
        {
            Drag.Move => pressed.MovedBy(where.X - grabbedAt.X, where.Y - grabbedAt.Y),
            Drag.Corner => pressed.CornerDraggedTo(handle, where, !shiftPressed, smallest),
            Drag.Side => pressed.SideDraggedTo(handle, where, smallest),
            _ => pressed.TurnedTo(TurnAngle(where)),
        };
        StatusMessage?.Invoke(this, drag == Drag.Turn ? "Turn: " + candidate.AngleDegrees.ToString("0.#") + " degrees" : SizeText());
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        BackgroundImage? image = editor.Background;
        BackgroundFrame? place = candidate;
        bool turned = drag == Drag.Turn;
        Cancel();
        if (image == null || place == null || !BackgroundImage.IsValidArea(place.Area))
        {
            return;
        }

        editor.SetBackground(new BackgroundImage(image.FileName, place.Area, place.AngleDegrees), turned ? "Turn image" : "Move image");
        StatusMessage?.Invoke(this, "Background image placed. Its place is saved with the map (Ctrl+Z takes it back).");
    }

    /// <inheritdoc/>
    public string? UndoOwnStep()
    {
        if (drag != Drag.None)
        {
            Cancel();
            return "the image move in progress";
        }

        return null;  // the moves themselves are steps of the map's history
    }

    /// <inheritdoc/>
    public string? RedoOwnStep()
    {
        return null;
    }

    /// <inheritdoc/>
    public void ForgetRedo()
    {
        // Nothing: the tool keeps no steps of its own.
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        drag = Drag.None;
        pressed = null;
        candidate = null;
        view.RedrawOverlay();
    }

    // The image's angle for the mouse at "where": its angle when pressed,
    // plus how far the mouse has gone round the centre since. Rounded to a
    // tenth of a degree (only the rounded number reaches the map); with
    // Shift, to whole steps of 15 degrees.
    private double TurnAngle(Position where)
    {
        Position centre = pressed!.Centre;
        double before = Math.Atan2(grabbedAt.Y - centre.Y, grabbedAt.X - centre.X);
        double now = Math.Atan2(where.Y - centre.Y, where.X - centre.X);
        double degrees = Math.Round(pressed.AngleDegrees + ((now - before) * 180.0 / Math.PI), 1);
        if (shiftPressed)
        {
            degrees = Math.Round(degrees / AngleStepDegrees) * AngleStepDegrees;
        }

        return BackgroundImage.NormalAngle(degrees);
    }

    // "Width: 1600, height: 1000" for the frame being dragged, in map units.
    private string SizeText()
    {
        BoundingBox area = candidate!.Area;
        return "Width: " + (area.MaxX - area.MinX).ToString("0.#") + ", height: " + (area.MaxY - area.MinY).ToString("0.#");
    }
}
