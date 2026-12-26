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
// Viewport. The picture is two stacked sheets (MapLayers.cs), so that
// moving the cursor redraws only the highlight.
//
// Editing tools (step 4, subset 3.2) plug in through the Tool property
// (IMapTool.cs): when a tool is set, the LEFT button goes to the tool and
// the right or middle button pans; without a tool, any button pans. The
// tool's marks (stroke, snap marker, selection) are drawn on the top sheet,
// so drawing a stroke never redraws the map itself. The mouse and keyboard
// handlers are in MapViewInput.cs (the second half of this class).

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>A control that draws a province map and handles pan, zoom and hover (see the file header).</summary>
public sealed partial class MapView : Control
{
    /// <summary>How much one wheel notch zooms (1.2 = 20 % per notch).</summary>
    public const double ZoomPerNotch = 1.2;

    /// <summary>The property behind <see cref="EmptyBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> EmptyBrushProperty = AvaloniaProperty.Register<MapView, IBrush?>(nameof(EmptyBrush));

    /// <summary>The property behind <see cref="NoValueBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> NoValueBrushProperty = AvaloniaProperty.Register<MapView, IBrush?>(nameof(NoValueBrush));

    private readonly MapPainter painter = new MapPainter();
    private ProvinceShapes? shapes;
    private ProvincePicker? picker;
    private IMapTool? tool;
    private IMapTool? rightButtonTool;
    private bool rightToolDown;  // the right button is held for rightButtonTool
    private bool spaceHeld;      // the Space bar is held: every button drags the map
    private readonly MapLayer mapLayer;
    private readonly HighlightLayer highlightLayer;
    private bool fittedOnce;
    private Point? dragFrom;
    private bool toolButtonDown;

    // The last cursor position over the view, to pick again after a drag,
    // a zoom or an edit (the province under a still cursor can change).
    private Point? lastCursor;

    /// <summary>Creates an empty map view.</summary>
    public MapView()
    {
        // ClipToBounds keeps the map inside its rectangle.
        ClipToBounds = true;
        Focusable = true;
        mapLayer = new MapLayer(this);
        highlightLayer = new HighlightLayer(this);
        VisualChildren.Add(mapLayer);
        VisualChildren.Add(highlightLayer);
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

    /// <summary>What the parts of the view without a province look like; the interface gives the theme's (null: a pale grey).</summary>
    public IBrush? EmptyBrush
    {
        get { return GetValue(EmptyBrushProperty); }
        set { SetValue(EmptyBrushProperty, value); }
    }

    /// <summary>The flat colour of provinces without a value; the interface gives the theme's (null: a light grey).</summary>
    public IBrush? NoValueBrush
    {
        get { return GetValue(NoValueBrushProperty); }
        set { SetValue(NoValueBrushProperty, value); }
    }

    /// <summary>The lines of the shown map that belong to no province (drawn in their own colour).</summary>
    public LoneLines Lone { get; } = new LoneLines();

    /// <summary>The rivers and cities drawn on top of the provinces (step 7b).</summary>
    public MapFeatures Features { get; private set; } = MapFeatures.Empty;

    /// <summary>The cursor's last position over the map in MAP units, or null when it is not over the map (step 10c: paste goes there).</summary>
    public Position? CursorOnMap
    {
        get { return lastCursor == null ? null : Viewport.ToMap(new Position(lastCursor.Value.X, lastCursor.Value.Y)); }
    }

    /// <summary>The province under the cursor, or null.</summary>
    public string? HoveredProvinceId { get; private set; }

    /// <summary>The editing tool that receives the left button, or null (then every button pans).</summary>
    public IMapTool? Tool
    {
        get { return tool; }
        set
        {
            tool?.Cancel();
            tool = value;
            toolButtonDown = false;
            RedrawOverlay();
        }
    }

    /// <summary>
    /// A second tool that receives the RIGHT button, or null (then the right
    /// button drags the map). Step 13: the eraser while a pen is in use, so
    /// a right-drag erases without changing tools.
    /// </summary>
    public IMapTool? RightButtonTool
    {
        get { return rightButtonTool; }
        set
        {
            rightButtonTool?.Cancel();
            rightButtonTool = value;
            rightToolDown = false;
            RedrawOverlay();
        }
    }

    /// <summary>True while the right button is held down for <see cref="RightButtonTool"/> (its marks are then drawn).</summary>
    public bool RightToolActive
    {
        get { return rightToolDown; }
    }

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
        Lone.Refresh(map);
        fittedOnce = false;
        SetHovered(null);
        FitIfSized();
        RedrawMap();
    }

    /// <summary>Shows other rivers and cities (after a change, an undo or a new map) and redraws the map.</summary>
    /// <param name="features">The rivers and cities.</param>
    public void ShowFeatures(MapFeatures features)
    {
        ArgumentNullException.ThrowIfNull(features);
        Features = features;
        RedrawMap();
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
        Lone.Refresh(Map);
        RedrawMap();
        PickAgain();
    }

    /// <summary>Zooms and pans so the whole map is visible.</summary>
    public void FitWholeMap()
    {
        BoundingBox? box = shapes?.MapBox();
        if (box != null && Bounds.Width > 0 && Bounds.Height > 0)
        {
            Viewport.FitTo(box.Value, Bounds.Width, Bounds.Height, 20);
            RedrawMap();
            PickAgain();
        }
    }

    /// <summary>
    /// Draws a see-through rectangle under the two sheets. It shows nothing,
    /// but it makes every part of the view receive mouse events (Avalonia
    /// only sends them where something was drawn).
    /// </summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
    }

    /// <summary>Redraws only the top sheet: the highlight and the tool's marks (cheap).</summary>
    public void RedrawOverlay()
    {
        highlightLayer.InvalidateVisual();
    }

    /// <summary>Zooms and pans so that a part of the map fills the view (for example an empty map's drawing area).</summary>
    /// <param name="box">The part of the map, in map units.</param>
    public void FitArea(BoundingBox box)
    {
        if (Bounds.Width > 0 && Bounds.Height > 0)
        {
            fittedOnce = true;
            Viewport.FitTo(box, Bounds.Width, Bounds.Height, 20);
            RedrawMap();
            PickAgain();
        }
    }

    /// <summary>Redraws the map sheet and the highlight (after a pan, a zoom or an edit).</summary>
    public void RedrawMap()
    {
        mapLayer.InvalidateVisual();
        highlightLayer.InvalidateVisual();
    }

    /// <summary>Paints again when the theme changes the empty parts.</summary>
    /// <param name="change">The property that changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == EmptyBrushProperty || change.Property == NoValueBrushProperty)
        {
            painter.EmptyBrush = EmptyBrush;
            painter.NoValueColour = (NoValueBrush as ISolidColorBrush)?.Color;
            RedrawMap();
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        mapLayer.Measure(availableSize);
        highlightLayer.Measure(availableSize);
        return default;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        // Both sheets cover the whole view.
        Rect all = new Rect(finalSize);
        mapLayer.Arrange(all);
        highlightLayer.Arrange(all);
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        FitIfSized();
    }

    private void FitIfSized()
    {
        if (!fittedOnce && shapes != null && Bounds.Width > 0 && Bounds.Height > 0)
        {
            fittedOnce = true;
            FitWholeMap();
        }
    }

    // Finds the province under the last cursor position again.
    private void PickAgain()
    {
        string? under = null;
        if (picker != null && lastCursor != null)
        {
            under = picker.FindAtScreen(new Position(lastCursor.Value.X, lastCursor.Value.Y), Viewport);
        }

        SetHovered(under);
    }

    private void SetHovered(string? provinceId)
    {
        if (provinceId == HoveredProvinceId)
        {
            return;
        }

        // Only the thin top sheet is redrawn: the map sheet stays as it is.
        HoveredProvinceId = provinceId;
        highlightLayer.InvalidateVisual();
        HoveredProvinceChanged?.Invoke(this, provinceId);
    }
}
