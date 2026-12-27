// DrawingViewerMove.cs (subset 3.3 Interface)
//
// WHAT: another part of the DrawingViewer class ("partial class"):
// MOVING THE VIEW over a drawing, as over the map:
//   - drag with the wheel button (or the right button) from anywhere;
//   - drag with the left button from an empty place;
//   - the scroll bars.
//
// HOW: the drawing lies on a "ground" with an empty border as wide as the
// window on each side. So any person can be brought anywhere in the view,
// even in a small tree: the wheel can then zoom exactly round the mouse,
// and a person clicked keeps their place when the tree grows.
//
// Two kinds of places are used: "drawn" is a point of the drawing at 100 %,
// "place" a point of the view, in pixels from its upper left corner.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The part of the viewer that moves the view (see the file header).</summary>
public sealed partial class DrawingViewer
{
    // Transparent and not empty: a border without background would not feel the mouse.
    private readonly Border ground = new Border { Background = Brushes.Transparent };

    // The point about to be shown, and where, or null when no scroll is
    // waiting. Needed because the scroll happens a moment later (after the
    // layout): a zoom or a move in between must start from it, not from the
    // old scroll position.
    private (Point Drawn, Point Place)? pending;

    // Where the mouse was at its last move of a drag, or null without a drag.
    private Point? draggedFrom;

    /// <summary>The middle of the view: a place to show a point at.</summary>
    public Point MiddleOfView
    {
        get { return new Point(scroller.Bounds.Width / 2, scroller.Bounds.Height / 2); }
    }

    // Puts the ground in the scroller and listens to the mouse.
    private void MakeGround()
    {
        ground.Child = zoomHolder;
        scroller.Content = ground;

        // "Tunnel": the wheel before the scroller scrolls with it, and the
        // wheel button before a box sees it.
        ground.AddHandler(PointerWheelChangedEvent, OnZoomWheel, RoutingStrategies.Tunnel);
        ground.AddHandler(PointerPressedEvent, OnGroundPressedFirst, RoutingStrategies.Tunnel);
        ground.PointerPressed += OnGroundPressed;
        ground.PointerMoved += OnGroundMoved;
        ground.PointerReleased += (sender, e) => EndDrag(e.Pointer);
        ground.PointerCaptureLost += (sender, e) => EndDrag(null);
        scroller.SizeChanged += (sender, e) =>
        {
            // The middle stays in the middle when the window changes size.
            Point oldMiddle = new Point(e.PreviousSize.Width / 2, e.PreviousSize.Height / 2);
            Point drawn = DrawnAt(oldMiddle);
            ground.Padding = new Thickness(e.NewSize.Width, e.NewSize.Height);
            ShowAt(drawn, MiddleOfView);
            if (wholeWanted != null)
            {
                ShowWhole(wholeWanted.Value.Smallest, wholeWanted.Value.Start);
            }
        };
    }

    // The wheel button and the right button move the view from anywhere.
    private void OnGroundPressedFirst(object? sender, PointerPressedEventArgs e)
    {
        if (e.Properties.IsMiddleButtonPressed || e.Properties.IsRightButtonPressed)
        {
            StartDrag(e);
        }
    }

    // The left button only from an empty place: a box or a button takes the press for itself.
    private void OnGroundPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Properties.IsLeftButtonPressed)
        {
            StartDrag(e);
        }
    }

    private void StartDrag(PointerPressedEventArgs e)
    {
        e.Handled = true;
        e.Pointer.Capture(ground);
        draggedFrom = e.GetPosition(scroller);
        ground.Cursor = new Cursor(StandardCursorType.SizeAll);
    }

    private void OnGroundMoved(object? sender, PointerEventArgs e)
    {
        if (draggedFrom == null)
        {
            return;
        }

        Point now = e.GetPosition(scroller);
        ShowAt(DrawnAt(draggedFrom.Value), now);  // what was under the mouse stays under it
        draggedFrom = now;
    }

    private void EndDrag(IPointer? pointer)
    {
        if (draggedFrom == null)
        {
            return;
        }

        draggedFrom = null;
        ground.Cursor = null;
        pointer?.Capture(null);
    }

    // The point of the drawing (at 100 %) shown at a place of the view, or
    // about to be, when a scroll is waiting.
    private Point DrawnAt(Point place)
    {
        if (pending != null)
        {
            return pending.Value.Drawn + ((place - pending.Value.Place) / Zoom);
        }

        return new Point(
            (scroller.Offset.X + place.X - ground.Padding.Left) / Zoom,
            (scroller.Offset.Y + place.Y - ground.Padding.Top) / Zoom);
    }

    /// <summary>The place of the view where a point of the drawing is shown, or about to be.</summary>
    /// <param name="drawn">The point, in pixels of the drawing at 100 %.</param>
    /// <returns>The place, in pixels from the upper left corner of the view.</returns>
    public Point PlaceOf(Point drawn)
    {
        return new Point(0, 0) + ((drawn - DrawnAt(new Point(0, 0))) * Zoom);
    }

    /// <summary>Scrolls, once laid out, so that a point of the drawing is at a place of the view.</summary>
    /// <param name="drawn">The point, in pixels of the drawing at 100 %.</param>
    /// <param name="place">The place, for example <see cref="MiddleOfView"/>.</param>
    public void ShowAt(Point drawn, Point place)
    {
        bool waiting = pending != null;
        pending = (drawn, place);
        if (waiting)
        {
            return;  // the scroll already waiting will use the new point
        }

        // Background: after the layout, which gives the scroller its new size.
        Dispatcher.UIThread.Post(() =>
        {
            (Point toShow, Point where) = pending!.Value;
            pending = null;
            scroller.Offset = new Vector(
                Math.Max(0, (toShow.X * Zoom) + ground.Padding.Left - where.X),
                Math.Max(0, (toShow.Y * Zoom) + ground.Padding.Top - where.Y));
        }, DispatcherPriority.Background);
    }
}
