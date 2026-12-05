// MapViewInput.cs
//
// WHAT: the second half of the MapView class ("partial class": one class
// written in two files): what the mouse and keyboard do.
//   - with an editing tool set: the left button goes to the tool, the right
//     or middle button drags the map;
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
    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Point here = e.GetPosition(this);
        Focus();

        // "Capture": keep receiving moves even if the cursor leaves the map while dragging.
        e.Pointer.Capture(this);
        e.Handled = true;
        bool leftButton = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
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
        if (dragFrom != null)
        {
            Viewport.Pan(here.X - dragFrom.Value.X, here.Y - dragFrom.Value.Y);
            dragFrom = here;
            RedrawMap();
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
        if (tool != null && toolButtonDown && e.InitialPressMouseButton == MouseButton.Left)
        {
            toolButtonDown = false;
            tool.Released(new Position(here.X, here.Y));
        }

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
        if (toolButtonDown)
        {
            toolButtonDown = false;
            tool?.Cancel();
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && tool != null)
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
