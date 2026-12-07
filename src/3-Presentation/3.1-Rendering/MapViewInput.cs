// MapViewInput.cs
//
// WHAT: the second half of the MapView class ("partial class": one class
// written in two files): what the mouse and keyboard do.
//   - with an editing tool set: the left button goes to the tool, the right
//     or middle button drags the map;
//   - with a "right-button tool" set (step 13: the eraser while drawing),
//     the right button goes to that tool instead, and the middle button
//     still drags the map;
//   - holding the Space bar: any button drags the map, whatever the tool
//     (as in Inkscape; useful on a Mac trackpad, which has no middle button);
//   - a right CLICK (no move) goes to a tool that wants one
//     (IRightClickTool, 0.34.0: the Select tool selects a whole state or
//     group with it); a right DRAG still moves the map;
//   - without a tool: any button drags the map;
//   - mouse wheel (or two-finger scroll): zoom round the cursor;
//   - Escape: the tool stops what it was doing (for example a stroke);
//   - Enter and Backspace (step 10c): a tool that builds a line node by
//     node (INodeTool) finishes the line, or takes back the last node;
//   - mouse lost in the middle of a drag: the drag or stroke is dropped.
//
// WHY A SECOND FILE: MapView.cs keeps the map, the sheets and the fitting;
// this file keeps the input, so each stays short.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Mouse and keyboard handling of the map view (see the file header).</summary>
public sealed partial class MapView
{
    /// <summary>
    /// The keys (Shift, Ctrl, Alt...) held at the last mouse press on the
    /// map. A tool that needs more than "extend" reads it while handling
    /// the press (0.18.0: Ctrl+Alt+click in the Edit shape tool, as in Inkscape).
    /// </summary>
    public KeyModifiers LastPressModifiers { get; private set; }

    /// <summary>
    /// A right press becomes a drag of the map (not a right click) once the
    /// cursor is this far, in pixels, from where it was pressed. The same
    /// dead zone as the Select tool's (SelectTool.DragStartPixels), so a
    /// shaky hand still clicks.
    /// </summary>
    public const double RightClickPixels = 6.0;

    // Where the right button was pressed, while that press may still be a
    // click for an IRightClickTool; null once it moved too far (a drag).
    private Point? rightClickFrom;

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        LastPressModifiers = e.KeyModifiers;
        Point here = e.GetPosition(this);
        Focus();

        // "Capture": keep receiving moves even if the cursor leaves the map while dragging.
        e.Pointer.Capture(this);
        e.Handled = true;
        PointerPointProperties buttons = e.GetCurrentPoint(this).Properties;
        if (spaceHeld)
        {
            dragFrom = here;
            return;
        }

        if (rightButtonTool != null && buttons.IsRightButtonPressed)
        {
            rightToolDown = true;
            rightButtonTool.Pressed(new Position(here.X, here.Y), false);
            RedrawOverlay();
            return;
        }

        // A right press with a tool that wants right clicks: it may be a
        // click (decided on release) or a drag of the map (as before).
        rightClickFrom = tool is IRightClickTool && buttons.IsRightButtonPressed ? here : null;

        bool leftButton = buttons.IsLeftButtonPressed;
        if (tool != null && leftButton)
        {
            toolButtonDown = true;
            bool extend = (e.KeyModifiers & (KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Meta)) != 0;
            tool.Pressed(new Position(here.X, here.Y), extend);
            return;
        }

        dragFrom = here;
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point here = e.GetPosition(this);
        lastCursor = here;
        if (rightClickFrom != null)
        {
            if (Distance(rightClickFrom.Value, here) < RightClickPixels)
            {
                return;  // still maybe a click: the map does not move yet
            }

            // Moved too far: a drag of the map, not a click. dragFrom is still
            // the press position, so the map catches up in one step.
            rightClickFrom = null;
        }

        if (dragFrom != null)
        {
            Viewport.Pan(here.X - dragFrom.Value.X, here.Y - dragFrom.Value.Y);
            dragFrom = here;
            RedrawMap();
            return;
        }

        if (rightToolDown)
        {
            rightButtonTool?.Moved(new Position(here.X, here.Y), true);
            PickAgain();
            return;
        }

        tool?.Moved(new Position(here.X, here.Y), toolButtonDown);
        PickAgain();
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Point here = e.GetPosition(this);
        dragFrom = null;

        // The tool hears the release BEFORE the capture is let go: letting
        // go raises "capture lost" (below), which would cancel the stroke.
        if (rightToolDown && e.InitialPressMouseButton == MouseButton.Right)
        {
            rightToolDown = false;
            rightButtonTool?.Released(new Position(here.X, here.Y));
            RedrawOverlay();
        }

        if (tool != null && toolButtonDown && e.InitialPressMouseButton == MouseButton.Left)
        {
            toolButtonDown = false;
            tool.Released(new Position(here.X, here.Y));
        }

        if (rightClickFrom != null && e.InitialPressMouseButton == MouseButton.Right && tool is IRightClickTool rightClickTool)
        {
            // Unlike a left press, Ctrl does not "extend" here: Ctrl+right
            // click has its own meaning for the tool (the Select tool: the
            // previous map mode), so it is passed apart.
            KeyModifiers keys = e.KeyModifiers;
            bool extend = (keys & (KeyModifiers.Shift | KeyModifiers.Meta)) != 0;
            bool control = (keys & KeyModifiers.Control) != 0;
            rightClickTool.RightClicked(new Position(here.X, here.Y), extend, control);
        }

        rightClickFrom = null;
        e.Pointer.Capture(null);
        PickAgain();
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        // The window lost the mouse in the middle of a drag (another window
        // came to the front, a system dialog opened): the release will never
        // come. Stop dragging, and drop an unfinished stroke rather than
        // keep drawing with no button held.
        dragFrom = null;
        rightClickFrom = null;
        if (toolButtonDown)
        {
            toolButtonDown = false;
            tool?.Cancel();
        }

        if (rightToolDown)
        {
            rightToolDown = false;
            rightButtonTool?.Cancel();
            RedrawOverlay();
        }
    }

    // The distance between two points, in pixels.
    private static double Distance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Space)
        {
            // Handled: Space must not also press a focused button of the window.
            spaceHeld = true;
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && tool != null)
        {
            toolButtonDown = false;
            tool.Cancel();

            // Not marked as handled: the window may also react to Escape
            // (it clears the selection).
        }
        else if (tool is INodeTool nodeTool && nodeTool.HasNodes)
        {
            if (e.Key == Key.Enter)
            {
                nodeTool.FinishNodes();
                e.Handled = true;
            }
            else if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                // Handled: the window must not also delete a selected river or city.
                nodeTool.RemoveLastNode();
                e.Handled = true;
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key == Key.Space)
        {
            spaceHeld = false;
            e.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);

        // The Space bar's release may go to another control: forget it.
        spaceHeld = false;
    }

    /// <inheritdoc/>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (dragFrom == null)
        {
            lastCursor = null;
            SetHovered(null);
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        Point here = e.GetPosition(this);
        lastCursor = here;

        // Delta.Y is +1 per notch away from the user (zoom in), -1 towards.
        // Touchpads send fractions; Math.Pow turns any amount into a factor.
        double factor = Math.Pow(ZoomPerNotch, e.Delta.Y);
        if (factor > 0 && !double.IsInfinity(factor))
        {
            Viewport.ZoomAt(new Position(here.X, here.Y), factor);
            RedrawMap();
            PickAgain();
        }

        e.Handled = true;
    }
}
