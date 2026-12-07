// TransformTool.cs
//
// WHAT: the "Scale and rotate" tool (step 10c). It works on the provinces
// selected with the Select tool. A dashed box surrounds them, with:
//   - a small square at each corner: drag it to resize the selection
//     round the box's centre (the same factor across and down); with
//     Shift held when pressing, width and height follow the mouse each on
//     its own (a free stretch, 0.43.0);
//   - a small square in the middle of each side (0.43.0, the project
//     owner's request "resize not proportionally"): drag it to stretch
//     the selection in one direction only (left and right squares: the
//     width; top and bottom ones: the height);
//   - a round handle above the box: drag it to turn the selection round
//     the centre; with Shift held when pressing, the angle goes by steps
//     of 15 degrees.
// While dragging, the outlines follow; on release, one
// TransformProvincesCommand (subset 1.5) does it, as one undo step.
// The Mirror buttons of the tool bar (TransformToolApply.cs) flip the
// selection left-right or upside down round the same centre.
//
// "Regenerate border styles" (on by default, the project owner's request):
// when resizing, borders that still have their style recipe are generated
// again at the new size (BorderRestyler.cs), so a coast three times
// bigger gets more bays, not three times bigger ones.
//
// WHY ANGLES ARE ROUNDED: the angle is worked out from the mouse with
// Math.Atan2 and rounded to a tenth of a degree. Only the rounded number
// reaches the map, where the turn itself uses PlainMath (CLAUDE.md rule 7).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Resizes and turns the selected provinces (see the file header).</summary>
public sealed partial class TransformTool : IMapTool
{
    /// <summary>The handles' half size, and how near (in pixels) a press must be to grab one.</summary>
    public const double HandlePixels = 6.0;

    /// <summary>How far above the box (in pixels) the turning handle is.</summary>
    public const double TurnHandlePixels = 28.0;

    /// <summary>With Shift, the angle moves by steps of this many degrees.</summary>
    public const double AngleStepDegrees = 15.0;

    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly SelectTool selection;

    private Grab grab = Grab.None;
    private bool stepAngles;
    private Position pressedMap;   // map units
    private Position centre;       // map units, the box's centre when pressed
    private bool stretchAcross;    // the drag changes the width
    private bool stretchDown;      // the drag changes the height
    private bool keepProportions;  // a corner without Shift: the same factor both ways
    private double scaleX = 1;
    private double scaleY = 1;
    private double angle;          // degrees

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The editor that receives the command.</param>
    /// <param name="selection">The Select tool, whose selection this tool changes.</param>
    public TransformTool(MapView view, MapEditor editor, SelectTool selection)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(selection);
        this.view = view;
        this.editor = editor;
        this.selection = selection;
    }

    // Which handle is held: a corner square, a side square, or the round one.
    private enum Grab
    {
        None,
        Corner,
        Side,
        Turn,
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>True (the default): resizing generates styled borders again at the new size.</summary>
    public bool RegenerateStyles { get; set; } = true;

    /// <summary>True (the default): the result is fitted to its neighbours (closes thin gaps).</summary>
    public bool FitToNeighbours { get; set; } = true;

    /// <summary>The resize factor across of the drag in progress (1 when none); the same as down when proportions are kept.</summary>
    public double CurrentScale
    {
        get { return scaleX; }
    }

    /// <summary>The resize factor down of the drag in progress (1 when none).</summary>
    public double CurrentScaleY
    {
        get { return scaleY; }
    }

    /// <summary>The turn of the drag in progress, in degrees (0 when none).</summary>
    public double CurrentAngle
    {
        get { return angle; }
    }

    /// <summary>The box round the selection, in map units, or null when nothing is selected.</summary>
    /// <returns>The box.</returns>
    public BoundingBox? SelectionBox()
    {
        ProvinceShapes? shapes = view.Shapes;
        List<Position> corners = new List<Position>();
        if (shapes == null)
        {
            return null;
        }

        foreach (string provinceId in selection.Selected)
        {
            if (shapes.Has(provinceId))
            {
                foreach (IReadOnlyList<Position> outline in shapes.OutlinesOf(provinceId))
                {
                    corners.AddRange(outline);
                }
            }
        }

        return corners.Count == 0 ? null : BoundingBox.Around(corners);
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        grab = Grab.None;
        BoundingBox? box = SelectionBox();
        if (box == null)
        {
            StatusMessage?.Invoke(this, "Select provinces first (Select tool), then resize or turn them here.");
            return;
        }

        centre = new Position((box.Value.MinX + box.Value.MaxX) / 2, (box.Value.MinY + box.Value.MaxY) / 2);
        pressedMap = view.Viewport.ToMap(screen);
        stepAngles = extend;
        scaleX = 1;
        scaleY = 1;
        angle = 0;
        if (SegmentMath.Distance(screen, TurnHandle(box.Value, view.Viewport)) <= HandlePixels * 1.5)
        {
            grab = Grab.Turn;
            return;
        }

        foreach (Position corner in Corners(box.Value))
        {
            if (SegmentMath.Distance(screen, view.Viewport.ToScreen(corner)) <= HandlePixels * 1.5)
            {
                grab = Grab.Corner;
                pressedMap = corner;
                stretchAcross = true;
                stretchDown = true;
                keepProportions = !extend;
                return;
            }
        }

        // The side squares: index 0 top, 1 right, 2 bottom, 3 left (Sides).
        List<Position> sides = Sides(box.Value);
        for (int i = 0; i < sides.Count; i++)
        {
            if (SegmentMath.Distance(screen, view.Viewport.ToScreen(sides[i])) <= HandlePixels * 1.5)
            {
                grab = Grab.Side;
                pressedMap = sides[i];
                stretchAcross = i == 1 || i == 3;
                stretchDown = i == 0 || i == 2;
                keepProportions = false;
                return;
            }
        }

        StatusMessage?.Invoke(this, "Drag a corner square to resize (Shift: free stretch), a side square to stretch one way, "
            + "or the round handle above to turn (Shift: 15 degree steps).");
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (!buttonDown || grab == Grab.None)
        {
            return;
        }

        Position here = view.Viewport.ToMap(screen);
        if (grab == Grab.Corner && keepProportions)
        {
            double from = SegmentMath.Distance(centre, pressedMap);
            double to = SegmentMath.Distance(centre, here);
            scaleX = Factor(from, to);
            scaleY = scaleX;
        }
        else if (grab == Grab.Corner || grab == Grab.Side)
        {
            // Each direction on its own: how much farther from the centre
            // the mouse is than the grabbed square was, across and down.
            // A direction the square does not change stays at 1.
            scaleX = stretchAcross ? Factor(Math.Abs(pressedMap.X - centre.X), Math.Abs(here.X - centre.X)) : 1;
            scaleY = stretchDown ? Factor(Math.Abs(pressedMap.Y - centre.Y), Math.Abs(here.Y - centre.Y)) : 1;
        }
        else
        {
            double before = Math.Atan2(pressedMap.Y - centre.Y, pressedMap.X - centre.X);
            double now = Math.Atan2(here.Y - centre.Y, here.X - centre.X);
            double degrees = (now - before) * 180.0 / Math.PI;
            // Brought into -180 to 180, so a small turn the other way reads
            // "-100 degrees", not "260 degrees".
            if (degrees > 180)
            {
                degrees -= 360;
            }
            else if (degrees <= -180)
            {
                degrees += 360;
            }

            degrees = Math.Round(degrees, 1);
            if (stepAngles)
            {
                degrees = Math.Round(degrees / AngleStepDegrees) * AngleStepDegrees;
            }

            angle = degrees;
        }

        StatusMessage?.Invoke(this, grab == Grab.Turn ? "Turn: " + angle.ToString("0.#") + " degrees" : SizeText());
        view.RedrawOverlay();
    }

    // A size factor from two distances to the centre: rounded to 1/1000,
    // never 0 (the selection cannot vanish into a line or a point), and 1
    // when the grabbed square was on the centre itself.
    private static double Factor(double from, double to)
    {
        return from <= 0 ? 1 : Math.Max(0.001, Math.Round(to / from, 3));
    }

    // "Size: 150 %" when proportions are kept, else "Width: 150 %, height: 100 %".
    private string SizeText()
    {
        if (scaleX == scaleY)
        {
            return "Size: " + (scaleX * 100).ToString("0.#") + " %";
        }

        return "Width: " + (scaleX * 100).ToString("0.#") + " %, height: " + (scaleY * 100).ToString("0.#") + " %";
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        Grab was = grab;
        grab = Grab.None;
        double usedX = scaleX;
        double usedY = scaleY;
        double usedAngle = angle;
        scaleX = 1;
        scaleY = 1;
        angle = 0;
        view.RedrawOverlay();
        if (was == Grab.None || (usedX == 1 && usedY == 1 && usedAngle == 0))
        {
            return;
        }

        Apply(usedX, usedY, usedAngle);
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        grab = Grab.None;
        scaleX = 1;
        scaleY = 1;
        angle = 0;
        view.RedrawOverlay();
    }
}
