// CityTool.cs
//
// WHAT: the City tool (step 7b):
//   - a click on an empty place adds a city there (named "City 1",
//     "City 2"...; rename it in the side panel) and selects it;
//   - a click on a city selects it;
//   - dragging a city moves it (one undo step, on release).
//
// WHY: the project owner's wish (5 December 2026): cities are squares on the map, for
// now. The map changes only through city commands (subset 1.5).

using System;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Adds, selects and moves cities (see the file header).</summary>
public sealed class CityTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly FeatureSelection selection;

    // While the button is down: the city being dragged (or null), where
    // the press happened, and where the cursor is now (map units).
    private string? draggedId;
    private Position? pressedAt;
    private Position cursor;

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The map's editor.</param>
    /// <param name="selection">The selected river or city, shared with the River tool and the panel.</param>
    public CityTool(MapView view, MapEditor editor, FeatureSelection selection)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(selection);
        this.view = view;
        this.editor = editor;
        this.selection = selection;
    }

    /// <summary>A message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        Position where = view.Viewport.ToMap(screen);
        double pick = ToolSettings.PickFeaturePixels / view.Viewport.Scale;
        draggedId = FeaturePicker.NearestCity(editor.Features, where, pick);
        pressedAt = where;
        cursor = where;
        if (draggedId != null)
        {
            selection.Select(draggedId);
        }

        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (buttonDown && draggedId != null)
        {
            cursor = view.Viewport.ToMap(screen);
            view.RedrawOverlay();
        }
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        if (pressedAt == null)
        {
            return;
        }

        Position start = pressedAt.Value;
        Position end = view.Viewport.ToMap(screen);
        pressedAt = null;
        string? dragged = draggedId;
        draggedId = null;
        view.RedrawOverlay();
        bool moved = SegmentMath.Distance(view.Viewport.ToScreen(start), screen) >= 3;
        if (dragged != null)
        {
            // The city may be gone (Delete or Ctrl+Z while the button was down).
            City? city = editor.Features.FindCity(dragged);
            if (moved && city == null)
            {
                StatusMessage?.Invoke(this, "Not moved: this city no longer exists.");
            }
            else if (moved && city != null)
            {
                Position target = new Position(city.Position.X + end.X - start.X, city.Position.Y + end.Y - start.Y);
                Report(editor.Execute(new MoveCityCommand(dragged, target)), "City moved.");
            }

            return;
        }

        string id = StableIds.NewCityId();
        City added = new City(id, "City " + (editor.Features.Cities.Count + 1), end);
        CommandResult result = editor.Execute(new AddCityCommand(added));
        if (result.WasDone)
        {
            selection.Select(id);
        }

        Report(result, added.Name + " added. Rename it in the panel on the right; drag it to move it.");
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        pressedAt = null;
        draggedId = null;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        FeaturePainter.DrawSelected(context, editor.Features, selection.SelectedId, viewport, ToolSettings.SelectionColour);
        if (draggedId != null && pressedAt != null)
        {
            // Where the dragged city would go.
            City? city = editor.Features.FindCity(draggedId);
            if (city != null)
            {
                Position target = new Position(city.Position.X + cursor.X - pressedAt.Value.X, city.Position.Y + cursor.Y - pressedAt.Value.Y);
                Position at = viewport.ToScreen(target);
                double half = FeaturePainter.CityHalfPixels;
                Pen pen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 2);
                context.DrawRectangle(null, pen, new Rect(at.X - half, at.Y - half, 2 * half, 2 * half));
            }
        }
    }

    private void Report(CommandResult result, string doneMessage)
    {
        StatusMessage?.Invoke(this, result.WasDone ? doneMessage : "Not done: " + result.RefusalReason);
    }
}
