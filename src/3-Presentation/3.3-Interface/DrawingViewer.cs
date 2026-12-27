// DrawingViewer.cs (subset 3.3 Interface)
//
// WHAT: the frame in which a large drawing is looked at: the family tree, the
// dynasty tree, the pictures of "Generate people". This part is the ZOOM:
//   - the mouse wheel zooms round the mouse, as on the map (20 % per notch;
//     a touchpad's small movements zoom by small amounts);
//   - "−" and "+" zoom out and in, one step of ZoomSteps at a time; the
//     percentage between them shows the zoom now;
//   - "Fit" picks the largest step at which the whole drawing fits.
// DrawingViewerMove.cs moves the view.
// The zoom is kept when another drawing is shown.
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
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Shows a large drawing, with zoom and move (see the file header).</summary>
public sealed partial class DrawingViewer : UserControl
{
    private readonly ScrollViewer scroller = new ScrollViewer
    {
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
    };

    private readonly LayoutTransformControl zoomHolder = new LayoutTransformControl();
    private readonly TextBlock zoomText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Width = 42, TextAlignment = TextAlignment.Center };

    private (double Smallest, Point? Start)? wholeWanted;  // see ShowWhole

    /// <summary>Creates the frame, empty.</summary>
    public DrawingViewer()
    {
        MakeGround();  // DrawingViewerMove.cs
        ShowZoom();
        Content = scroller;
    }

    /// <summary>The size of the view, in pixels.</summary>
    public Size ViewSize
    {
        get { return scroller.Bounds.Size; }
    }

    /// <summary>The zoom steps, smallest first (1 = 100 %, boxes at their normal size).</summary>
    public static readonly double[] ZoomSteps = { 0.1, 0.15, 0.2, 0.3, 0.4, 0.5, 0.65, 0.8, 1, 1.25, 1.5, 2 };

    /// <summary>The zoom now: 1 is 100 %, 0.5 is half size.</summary>
    public double Zoom { get; private set; } = 1;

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

    /// <summary>Builds the "−  100 %  +  Fit" controls, to put in a bar; ask once.</summary>
    /// <returns>The controls.</returns>
    public StackPanel MakeZoomControls()
    {
        Button smaller = UiIcon.ButtonWith("ZoomOut", "Zoom out", 16);
        smaller.Click += (sender, e) => SetZoom(NextZoomStep(Zoom, false));
        Button larger = UiIcon.ButtonWith("ZoomIn", "Zoom in", 16);
        larger.Click += (sender, e) => SetZoom(NextZoomStep(Zoom, true));
        Button fit = UiIcon.ButtonWith("ZoomAll", "Show everything", 16);
        fit.Click += (sender, e) => FitZoom();

        StackPanel panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        panel.Children.Add(smaller);
        panel.Children.Add(zoomText);
        panel.Children.Add(larger);
        panel.Children.Add(fit);
        return panel;
    }

    /// <summary>Shows a drawing, at the zoom now.</summary>
    /// <param name="canvas">The drawing, with its width and height.</param>
    public void ShowDrawing(Canvas canvas)
    {
        zoomHolder.Child = canvas;
    }

    /// <summary>"Fit": the largest step at which the whole drawing fits the window.</summary>
    public void FitZoom()
    {
        if (zoomHolder.Child is not Canvas canvas)
        {
            return;
        }

        SetZoom(FittingZoomStep(canvas.Width, canvas.Height, scroller.Viewport.Width, scroller.Viewport.Height));
        ShowAt(new Point(canvas.Width / 2, canvas.Height / 2), MiddleOfView);
    }

    /// <summary>
    /// Shows a new drawing from its beginning: whole when that can be read, else
    /// at the smallest zoom that can, with one point as near the middle as leaves no side empty.
    /// </summary>
    /// <param name="smallest">The smallest zoom that can be read.</param>
    /// <param name="start">The point where the drawing begins, or null for its middle.</param>
    public void ShowWhole(double smallest, Point? start)
    {
        if (zoomHolder.Child is not Canvas canvas)
        {
            return;
        }

        if (scroller.Bounds.Width < 1)
        {
            wholeWanted = (smallest, start);  // not on the screen yet: done once its size is known (DrawingViewerMove.cs)
            return;
        }

        wholeWanted = null;
        double fitting = FittingZoomStep(canvas.Width, canvas.Height, scroller.Bounds.Width, scroller.Bounds.Height);
        SetZoom(Math.Max(smallest, fitting));
        Point first = start ?? new Point(canvas.Width / 2, canvas.Height / 2);
        ShowAt(first, new Point(
            PlaceAlong(first.X * Zoom, canvas.Width * Zoom, scroller.Bounds.Width),
            PlaceAlong(first.Y * Zoom, canvas.Height * Zoom, scroller.Bounds.Height)));
    }

    // Where a point of the drawing goes in the view, along one direction. A drawing that fits is in
    // the middle; else the point is in the middle, unless that would leave an empty side.
    private static double PlaceAlong(double point, double drawing, double view)
    {
        if (drawing <= view)
        {
            return ((view - drawing) / 2) + point;
        }

        return point - Math.Clamp(point - (view / 2), 0, drawing - view);
    }

    /// <summary>Sets the zoom, keeping the middle of the view where it is.</summary>
    /// <param name="zoom">The new zoom, for example 0.5 for half size.</param>
    public void SetZoom(double zoom)
    {
        SetZoom(zoom, MiddleOfView);
    }

    // Sets the zoom, keeping what is drawn at a place of the view under that place.
    private void SetZoom(double zoom, Point place)
    {
        Point drawn = DrawnAt(place);  // DrawingViewerMove.cs; read before the zoom changes
        Zoom = Math.Clamp(zoom, ZoomSteps[0], ZoomSteps[ZoomSteps.Length - 1]);
        ShowZoom();
        ShowAt(drawn, place);
    }

    // Applies the zoom to the drawing and writes it as a percentage.
    private void ShowZoom()
    {
        zoomHolder.LayoutTransform = new ScaleTransform(Zoom, Zoom);
        zoomText.Text = Math.Round(Zoom * 100) + " %";
    }

    // The wheel: zoom round the mouse, by the same amount as on the map.
    private void OnZoomWheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        SetZoom(Zoom * Math.Pow(MapView.ZoomPerNotch, e.Delta.Y), e.GetPosition(scroller));
    }
}
