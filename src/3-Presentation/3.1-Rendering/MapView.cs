// MapView.cs
//
// WHAT: the on-screen map: an Avalonia control that shows a ProvinceMap and
// lets the user move around it.
//   - drag with any mouse button: pan;
//   - mouse wheel (or two-finger scroll): zoom round the cursor;
//   - moving the cursor: the province under it is outlined, and
//     HoveredProvinceChanged tells the window (for its status text).
//
// WHY: design document, "Visualise": pan and zoom smoothly, fill provinces
// with a colour, hover. This file only handles input and keeps the pieces
// together; the drawing itself is MapPainter, the prepared shapes are
// ProvinceShapes, picking is ProvincePicker, pan and zoom arithmetic is
// Viewport. Drawing tools (step 4) will turn clicks into edits; for now no
// click changes the map.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using FantasyMap.Model.Geometry;

namespace FantasyMap.Presentation.Rendering;

/// <summary>A control that draws a province map and handles pan, zoom and hover (see the file header).</summary>
public sealed class MapView : Control
{
    /// <summary>How much one wheel notch zooms (1.2 = 20 % per notch).</summary>
    public const double ZoomPerNotch = 1.2;

    private readonly MapPainter painter = new MapPainter();
    private ProvinceShapes? shapes;
    private ProvincePicker? picker;
    private bool fittedOnce;
    private Point? dragFrom;

    /// <summary>Creates an empty map view.</summary>
    public MapView()
    {
        // The painter fills the whole rectangle with the background colour,
        // so every part of the control receives mouse events.
        // ClipToBounds keeps the map inside its rectangle.
        ClipToBounds = true;
        Focusable = true;
    }

    /// <summary>Raised when the province under the cursor changes; the argument is its ID or null.</summary>
    public event EventHandler<string?>? HoveredProvinceChanged;

    /// <summary>The current pan and zoom.</summary>
    public Viewport Viewport { get; } = new Viewport();

    /// <summary>The map shown, or null.</summary>
    public ProvinceMap? Map { get; private set; }

    /// <summary>The prepared provinces of the map shown, or null.</summary>
    public ProvinceShapes? Shapes
    {
        get { return shapes; }
    }

    /// <summary>The province under the cursor, or null.</summary>
    public string? HoveredProvinceId { get; private set; }

    /// <summary>The painter, to change the colouring (map mode) or read drawing counts.</summary>
    public MapPainter Painter
    {
        get { return painter; }
    }

    /// <summary>Shows a map: prepares all its provinces and fits it on screen.</summary>
    /// <param name="map">The map, or null to show nothing.</param>
    public void ShowMap(ProvinceMap? map)
    {
        Map = map;
        shapes = map == null ? null : new ProvinceShapes(map);
        picker = shapes == null ? null : new ProvincePicker(shapes);
        fittedOnce = false;
        SetHovered(null);
        FitIfSized();
        InvalidateVisual();
    }

    /// <summary>Redraws after an edit of the shown map, rebuilding only what changed.</summary>
    /// <param name="changes">The report returned by the edit.</param>
    public void ApplyChanges(ProvinceChanges changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (shapes == null)
        {
            return;
        }

        shapes.Update(changes);
        if (HoveredProvinceId != null && !shapes.Has(HoveredProvinceId))
        {
            SetHovered(null);
        }

        InvalidateVisual();
    }

    /// <summary>Zooms and pans so the whole map is visible.</summary>
    public void FitWholeMap()
    {
        BoundingBox? box = shapes?.MapBox();
        if (box != null && Bounds.Width > 0 && Bounds.Height > 0)
        {
            Viewport.FitTo(box.Value, Bounds.Width, Bounds.Height, 20);
            InvalidateVisual();
        }
    }

    /// <summary>Draws the map (called by Avalonia whenever the control needs repainting).</summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        painter.Paint(context, shapes, Viewport, Bounds.Size, HoveredProvinceId);
    }

    /// <inheritdoc/>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        FitIfSized();
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        dragFrom = e.GetPosition(this);

        // "Capture": keep receiving moves even if the cursor leaves the map while dragging.
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point here = e.GetPosition(this);
        if (dragFrom != null)
        {
            Viewport.Pan(here.X - dragFrom.Value.X, here.Y - dragFrom.Value.Y);
            dragFrom = here;
            InvalidateVisual();
            return;
        }

        string? under = picker?.FindAtScreen(new Position(here.X, here.Y), Viewport);
        SetHovered(under);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        dragFrom = null;
        e.Pointer.Capture(null);
    }

    /// <inheritdoc/>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (dragFrom == null)
        {
            SetHovered(null);
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        Point here = e.GetPosition(this);

        // Delta.Y is +1 per notch away from the user (zoom in), -1 towards.
        // Touchpads send fractions; Math.Pow turns any amount into a factor.
        double factor = Math.Pow(ZoomPerNotch, e.Delta.Y);
        if (factor > 0 && !double.IsInfinity(factor))
        {
            Viewport.ZoomAt(new Position(here.X, here.Y), factor);
            InvalidateVisual();
        }

        e.Handled = true;
    }

    private void FitIfSized()
    {
        if (!fittedOnce && shapes != null && Bounds.Width > 0 && Bounds.Height > 0)
        {
            fittedOnce = true;
            FitWholeMap();
        }
    }

    private void SetHovered(string? provinceId)
    {
        if (provinceId == HoveredProvinceId)
        {
            return;
        }

        HoveredProvinceId = provinceId;
        InvalidateVisual();
        HoveredProvinceChanged?.Invoke(this, provinceId);
    }
}
