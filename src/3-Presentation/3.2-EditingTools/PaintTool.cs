// PaintTool.cs
//
// WHAT: the Paint tool (step 10c): "paint" one attribute value onto many
// provinces. Hold the left button and sweep over the map: every province
// the cursor passes over is marked; on release they all get the value, as
// ONE undo step (SetAttributeValueCommand, subset 1.5), at the date shown.
// Shift-click a province instead to pick up its value (an "eyedropper").
// The window chooses the attribute (the map mode shown) and the value.
//
// WHY: the project owner asked for a tool to paint an attribute on several
// provinces, like painting a culture or an owner in a strategy game's map
// editor. Painting the map mode that is shown lets the user see the
// colours change under the brush.
//
// Between two mouse positions, points every few pixels are checked too, so
// a quick sweep does not jump over small provinces.
//
// CITIES (step 10c): a sweep over a city's square paints the city
// (cities behave like provinces for attributes); at that point the
// province under the square is not painted, as a click there selects the
// city, not the province. Shift-click on a city picks up its value.
//
// BRUSH AND NUMBERS (after 0.18.0, the project owner's requests): with a
// brush size, every province under a circle round the cursor is marked;
// for a number attribute, the stroke can add or subtract a number instead
// of setting one (PaintToolBrush.cs).

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Paints one attribute value onto the provinces swept over (see the file header).</summary>
public sealed partial class PaintTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;

    // The provinces and cities swept over by the stroke in progress, in order.
    private readonly List<string> marked = new List<string>();
    private readonly HashSet<string> markedSet = new HashSet<string>(StringComparer.Ordinal);
    private bool painting;
    private Position lastScreen;

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The editor that receives the command.</param>
    public PaintTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised when Shift-click picked up a province's value (the window shows it as the paint value).</summary>
    public event EventHandler? ValuePicked;

    /// <summary>The attribute painted, or null (nothing to paint: plain province colours are shown).</summary>
    public string? AttributeId { get; set; }

    /// <summary>
    /// For a group family's map mode: the level shown (the value is then a
    /// group of that level, and painting puts the provinces in it with
    /// PlaceInGroupCommand, which keeps groups nested). Null otherwise.
    /// </summary>
    public string? GroupLevelId { get; set; }

    /// <summary>The value painted; null paints "no value" (an eraser for values).</summary>
    public AttributeValue? Value { get; set; }

    /// <summary>
    /// True once a value was really chosen (in the Paint row, or picked up
    /// with Shift-click). Until then the tool paints nothing: a forgotten
    /// choice must not erase values by painting "no value" (review of step 10c).
    /// </summary>
    public bool ValueChosen { get; set; }

    /// <summary>The provinces and cities marked by the stroke in progress.</summary>
    public IReadOnlyList<string> Marked
    {
        get { return marked; }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        if (extend)
        {
            PickValue(screen);
            return;
        }

        if (AttributeId == null)
        {
            StatusMessage?.Invoke(this, "Pick an attribute's map mode first: the Paint tool paints the map mode shown.");
            return;
        }

        if (!ValueChosen)
        {
            StatusMessage?.Invoke(this, "Choose the value to paint in the Paint row first (\"(none)\" removes values).");
            return;
        }

        painting = true;
        marked.Clear();
        markedSet.Clear();
        lastScreen = screen;
        MarkAt(screen);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        cursor = screen;
        if (!painting || !buttonDown)
        {
            if (BrushPixels > 0)
            {
                view.RedrawOverlay();  // the brush's circle follows the cursor
            }

            return;
        }

        // Points every 3 pixels between the last position and this one (with
        // a brush, every third of its radius: the circles then overlap).
        double distance = SegmentMath.Distance(lastScreen, screen);
        int steps = Math.Max(1, (int)Math.Ceiling(distance / Math.Max(3, BrushPixels / 3)));
        for (int k = 1; k <= steps; k++)
        {
            MarkAt(SegmentMath.PointAt(lastScreen, screen, (double)k / steps));
        }

        lastScreen = screen;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        if (!painting)
        {
            return;
        }

        painting = false;
        List<string> provinces = new List<string>(marked);
        marked.Clear();
        markedSet.Clear();
        view.RedrawOverlay();
        if (provinces.Count == 0 || AttributeId == null)
        {
            return;
        }

        CommandResult result;
        try
        {
            result = Execute(provinces);
        }
        catch (Exception problem)
        {
            result = CommandResult.Refused("Set value", "internal error: " + problem.Message);
        }

        int cities = provinces.FindAll(id => editor.Features.FindCity(id) != null).Count;
        string what = Value == null ? "Removed the value of "
            : (AddsNumber ? (NumberMode == PaintNumberMode.Add ? "Added to " : "Subtracted from ") : "Painted ");
        StatusMessage?.Invoke(this, result.WasDone
            ? what + CountWords.Of(provinces.Count - cities, "province") + " and " + CountWords.Of(cities, "city") + "."
            : "Not painted: " + result.RefusalReason);
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        painting = false;
        marked.Clear();
        markedSet.Clear();
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        PaintBrushOutline(context);
        ProvinceShapes? shapes = view.Shapes;
        if (shapes == null || marked.Count == 0)
        {
            return;
        }

        // The marked provinces get a see-through fill, so the user sees
        // what the stroke will paint before letting go.
        IBrush fill = new SolidColorBrush(ToolSettings.StrokeColour, 0.35);
        int level = DetailLevels.LevelFor(viewport.Scale);
        Avalonia.Matrix toScreen = new Avalonia.Matrix(viewport.Scale, 0, 0, viewport.Scale, viewport.OffsetX, viewport.OffsetY);
        using (context.PushTransform(toScreen))
        {
            foreach (string provinceId in marked)
            {
                if (shapes.Has(provinceId))
                {
                    context.DrawGeometry(fill, null, shapes.GeometryAt(provinceId, level));
                }
            }
        }

        // A marked city: a square in the stroke colour round it.
        Pen cityPen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 3);
        double half = FeaturePainter.CityHalfPixels + 3;
        foreach (string id in marked)
        {
            City? city = editor.Features.FindCity(id);
            if (city != null)
            {
                Position centre = viewport.ToScreen(city.Position);
                context.DrawRectangle(null, cityPen, new Avalonia.Rect(centre.X - half, centre.Y - half, 2 * half, 2 * half));
            }
        }
    }

    // The city whose square is under a screen position, or null.
    private string? CityAt(Position screen)
    {
        double reach = (FeaturePainter.CityHalfPixels + 2) / view.Viewport.Scale;
        return FeaturePicker.NearestCity(editor.Features, view.Viewport.ToMap(screen), reach);
    }

    private void MarkAt(Position screen)
    {
        if (BrushPixels > 0)
        {
            MarkCircle(screen);  // PaintToolBrush.cs
            return;
        }

        // On a city's square the city wins, as in the Select tool: painting
        // one city does not repaint the province under it.
        Mark(CityAt(screen) ?? editor.Map.FindProvinceAt(view.Viewport.ToMap(screen)));
    }

    // Adds a province or city to the stroke (once).
    private void Mark(string? id)
    {
        if (id != null && markedSet.Add(id))
        {
            marked.Add(id);
        }
    }

    private void PickValue(Position screen)
    {
        string? under = CityAt(screen) ?? editor.Map.FindProvinceAt(view.Viewport.ToMap(screen));
        if (under == null || AttributeId == null)
        {
            return;
        }

        if (GroupLevelId != null)
        {
            // A province holds its smallest group; the one wanted is the group of the level painted, round it.
            string? smallest = editor.Attributes.ValueOf(AttributeId, under)?.ChoiceId;
            ProvinceGroup? group = smallest == null ? null : editor.Attributes.Find(AttributeId)?.GroupAtLevel(smallest, GroupLevelId);
            Value = group == null ? null : AttributeValue.FromGroup(group.Id);
        }
        else
        {
            Value = editor.Attributes.ValueOf(AttributeId, under);
        }

        ValueChosen = true;
        ValuePicked?.Invoke(this, EventArgs.Empty);
        StatusMessage?.Invoke(this, Value == null ? "No value here: Paint now takes values away."
            : editor.Features.FindCity(under) != null ? "Value picked up from the city." : "Value picked up from the province.");
    }
}
