// FamilyTreeWindowZoom.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilyTreeWindow class ("partial class"): the
// ZOOM of the family tree and of the house view.
//   - "−" and "+" zoom out and in, one step of ZoomSteps at a time; the
//     percentage between them shows the zoom now;
//   - "Fit" picks the largest step at which the whole tree fits the window;
//   - Ctrl (Cmd on a Mac) with the mouse wheel zooms too (one step per
//     notch; a touchpad's small movements are added up first).
// The zoom is kept when the tree is drawn again around someone else.
//
// WHY A LayoutTransformControl (not a RenderTransform): a layout transform
// also shrinks the room the canvas takes, so the scroll bars match the
// zoomed tree; a render transform would only shrink the picture and leave
// the scroll bars as wide as the unzoomed tree.
// WHY STEPS DOWN TO 10 %: the project owner asked to zoom out further, to
// see large families at once; at 10 % a box is about 16 pixels wide, the
// smallest at which the boxes and lines can still be told apart.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The zoom part of the family tree window (see the file header).</summary>
public sealed partial class FamilyTreeWindow
{
    /// <summary>The zoom steps, smallest first (1 = 100 %, boxes at their normal size).</summary>
    public static readonly double[] ZoomSteps = { 0.1, 0.15, 0.2, 0.3, 0.4, 0.5, 0.65, 0.8, 1, 1.25, 1.5, 2 };

    private readonly LayoutTransformControl zoomHolder = new LayoutTransformControl();
    private readonly TextBlock zoomText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Width = 42, TextAlignment = TextAlignment.Center };

    /// <summary>The zoom now: 1 is 100 %, 0.5 is half size.</summary>
    public double Zoom { get; private set; } = 1;

    // The point of the drawing (at 100 %) the view is about to be centred
    // on, or null when no scroll is waiting. Needed because the scroll
    // happens a moment later (after the layout): a second zoom in between
    // must start from this point, not from the old scroll position.
    private Point? pendingCentre;

    // Mouse wheel movement not yet turned into a zoom step: a touchpad sends
    // many small movements, and one step is taken per whole notch (1).
    private double wheelSum;

    /// <summary>Gives the zoom step after <paramref name="current"/>, towards larger or smaller.</summary>
    /// <param name="current">The zoom now.</param>
    /// <param name="larger">True to zoom in, false to zoom out.</param>
    /// <returns>The next step, or the last step in that direction when there is no further one.
    /// Example: NextZoomStep(1, false) is 0.8; NextZoomStep(0.1, false) stays 0.1.</returns>
    public static double NextZoomStep(double current, bool larger)
    {
        // 1e-9: a tiny allowance, because a zoom such as 0.65 may be stored
        // as 0.6499999...; without it, a step could be found equal to itself.
        if (larger)
        {
            foreach (double step in ZoomSteps)
            {
                if (step > current + 1e-9)
                {
                    return step;
                }
            }

            return ZoomSteps[ZoomSteps.Length - 1];
        }

        for (int i = ZoomSteps.Length - 1; i >= 0; i--)
        {
            if (ZoomSteps[i] < current - 1e-9)
            {
                return ZoomSteps[i];
            }
        }

        return ZoomSteps[0];
    }

    /// <summary>Gives the largest zoom step at which a drawing fits the room shown.</summary>
    /// <param name="drawingWidth">The drawing's width at 100 %, in pixels.</param>
    /// <param name="drawingHeight">The drawing's height at 100 %, in pixels.</param>
    /// <param name="roomWidth">The width of the room shown, in pixels.</param>
    /// <param name="roomHeight">The height of the room shown, in pixels.</param>
    /// <returns>A step of ZoomSteps, at most 1 (Fit never enlarges) and at least the smallest step.
    /// Example: a 2000 x 500 drawing in a 1000 x 600 room gives 0.5.</returns>
    public static double FittingZoomStep(double drawingWidth, double drawingHeight, double roomWidth, double roomHeight)
    {
        double best = ZoomSteps[0];
        foreach (double step in ZoomSteps)
        {
            if (step <= 1 && drawingWidth * step <= roomWidth && drawingHeight * step <= roomHeight)
            {
                best = step;
            }
        }

        return best;
    }

    // Builds the "−  100 %  +  Fit" controls (added to the top bar by the constructor).
    private StackPanel MakeZoomControls()
    {
        Button smaller = new Button { Content = "−" };
        ToolTip.SetTip(smaller, "Zoom out (Ctrl + mouse wheel also zooms)");
        smaller.Click += (sender, e) => SetZoom(NextZoomStep(Zoom, false));
        Button larger = new Button { Content = "+" };
        ToolTip.SetTip(larger, "Zoom in (Ctrl + mouse wheel also zooms)");
        larger.Click += (sender, e) => SetZoom(NextZoomStep(Zoom, true));
        Button fit = new Button { Content = "Fit" };
        ToolTip.SetTip(fit, "Zoom so the whole tree fits the window");
        fit.Click += (sender, e) => FitZoom();

        // The wheel is caught before the scroller uses it to scroll ("tunnel").
        scroller.AddHandler(PointerWheelChangedEvent, OnZoomWheel, RoutingStrategies.Tunnel);
        scroller.Content = zoomHolder;
        ShowZoom();

        StackPanel panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        panel.Children.Add(smaller);
        panel.Children.Add(zoomText);
        panel.Children.Add(larger);
        panel.Children.Add(fit);
        return panel;
    }

    // Puts a newly drawn tree (or house view) in the window, at the zoom now.
    private void ShowDrawing(Canvas canvas)
    {
        zoomHolder.Child = canvas;
    }

    // "Fit": the largest step at which the whole drawing fits the window.
    private void FitZoom()
    {
        if (zoomHolder.Child is not Canvas canvas)
        {
            return;
        }

        SetZoom(FittingZoomStep(canvas.Width, canvas.Height, scroller.Viewport.Width, scroller.Viewport.Height));
    }

    /// <summary>Sets the zoom, keeping the middle of the view where it is.</summary>
    /// <param name="zoom">The new zoom, for example 0.5 for half size.</param>
    public void SetZoom(double zoom)
    {
        // The point of the tree (at 100 %) now in the middle of the view,
        // or the one a scroll still waiting is about to show.
        Point middle = pendingCentre ?? new Point(
            (scroller.Offset.X + scroller.Viewport.Width / 2) / Zoom,
            (scroller.Offset.Y + scroller.Viewport.Height / 2) / Zoom);
        Zoom = Math.Clamp(zoom, ZoomSteps[0], ZoomSteps[ZoomSteps.Length - 1]);
        ShowZoom();
        ScrollToCentre(middle);
    }

    // Applies the zoom to the drawing and writes it as a percentage.
    private void ShowZoom()
    {
        zoomHolder.LayoutTransform = new ScaleTransform(Zoom, Zoom);
        zoomText.Text = Math.Round(Zoom * 100) + " %";
    }

    // Ctrl (or Cmd) + wheel: one zoom step per notch; without Ctrl the wheel scrolls as usual.
    private void OnZoomWheel(object? sender, PointerWheelEventArgs e)
    {
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) == 0 || e.Delta.Y == 0)
        {
            return;
        }

        e.Handled = true;
        wheelSum += e.Delta.Y;
        while (Math.Abs(wheelSum) >= 1)
        {
            bool larger = wheelSum > 0;
            wheelSum += larger ? -1 : 1;
            SetZoom(NextZoomStep(Zoom, larger));
        }
    }

    // Once laid out, scroll so a point of the drawing (given at 100 %, such
    // as the box in the middle) is in the middle of the view.
    private void ScrollToCentre(Point centre)
    {
        pendingCentre = centre;
        Dispatcher.UIThread.Post(() =>
        {
            if (pendingCentre == centre)
            {
                pendingCentre = null;   // no later scroll is waiting
            }

            scroller.Offset = new Vector(
                Math.Max(0, centre.X * Zoom - scroller.Viewport.Width / 2),
                Math.Max(0, centre.Y * Zoom - scroller.Viewport.Height / 2));
        }, DispatcherPriority.Background);
    }
}
