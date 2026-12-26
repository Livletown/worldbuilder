// EraserToolArea.cs
//
// WHAT: the Rectangle and Lasso modes of the eraser ("partial class": one
// class written in several files). A drag draws a rectangle (or a free
// lasso shape); at release, everything inside it is deleted in ONE undo
// step: provinces (one position well inside them is in the area), cities
// (their position is in the area), lone lines and rivers (ALL their points
// are in the area). The rules are the Select tool's, so a rectangle erases
// exactly what the same rectangle would select (AreaSelection.cs).
//
// WHY: the project owner asked for an easier way to erase many provinces
// and lone lines at once, and chose to have both this and a Select tool
// that picks lone lines. The Select tool shows what will go before Delete;
// this mode is the one-gesture shortcut. Ctrl+Z brings everything back.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>How the eraser works.</summary>
public enum EraserMode
{
    /// <summary>Click or drag over borders: each border touched is erased (the eraser of step 6b).</summary>
    Lines,

    /// <summary>Drag a rectangle: everything inside it is deleted.</summary>
    Rectangle,

    /// <summary>Drag a free shape: everything inside it is deleted.</summary>
    Lasso,

    /// <summary>Click or drag: every border within a circle round the cursor is erased (after 0.18.0).</summary>
    Brush,
}

/// <summary>The Rectangle and Lasso modes of the eraser (see the file header).</summary>
public sealed partial class EraserTool
{
    // The rectangle's corners or the lasso, in map units, while dragging.
    private readonly List<Position> area = new List<Position>();
    private bool areaDrawing;
    private EraserMode mode = EraserMode.Lines;

    /// <summary>Lines (the default), Rectangle or Lasso. Changing it drops a drag in progress.</summary>
    public EraserMode Mode
    {
        get { return mode; }
        set
        {
            if (value == mode)
            {
                return;
            }

            Cancel();
            mode = value;
        }
    }

    /// <summary>The area being dragged (map units): empty when none.</summary>
    public IReadOnlyList<Position> Area
    {
        get { return area; }
    }

    private void StartArea(Position screen)
    {
        area.Clear();
        area.Add(view.Viewport.ToMap(screen));
        areaDrawing = true;
        underCursor = null;
        view.RedrawOverlay();
    }

    private void ExtendArea(Position screen)
    {
        if (!areaDrawing)
        {
            return;
        }

        Position here = view.Viewport.ToMap(screen);
        if (mode == EraserMode.Lasso)
        {
            // A new lasso position only once the cursor moved 2 pixels: fewer positions, same shape.
            Position last = view.Viewport.ToScreen(area[area.Count - 1]);
            if (SegmentMath.Distance(last, screen) >= ToolSettings.StrokeStepPixels)
            {
                area.Add(here);
            }
        }
        else
        {
            Position corner = area[0];
            area.Clear();
            area.AddRange(AreaSelection.Rectangle(corner, here));
        }

        view.RedrawOverlay();
    }

    private void FinishArea(Position screen)
    {
        ExtendArea(screen);
        areaDrawing = false;
        List<Position> shape = new List<Position>(area);
        area.Clear();
        view.RedrawOverlay();
        // A click, not a drag (a rectangle of no width or height, or a lasso
        // of fewer than 3 positions): nothing to erase, and nothing to say.
        BoundingBox box = BoundingBox.Around(shape);
        if (shape.Count < 3 || box.MaxX <= box.MinX || box.MaxY <= box.MinY || view.Shapes == null)
        {
            return;
        }

        List<string> provinces = AreaSelection.ProvincesInside(view.Shapes, shape);
        List<string> lines = AreaSelection.LoneLinesInside(editor.Map, shape);
        List<string> rivers = AreaSelection.RiversInside(editor.Features, shape);
        List<string> cities = AreaSelection.CitiesInside(editor.Features, shape);
        int total = provinces.Count + lines.Count + rivers.Count + cities.Count;
        if (total == 0)
        {
            StatusMessage?.Invoke(this, "Nothing inside the area to erase (a line counts only when it is entirely inside).");
            return;
        }

        DeleteSelectionCommand command = new DeleteSelectionCommand(provinces, lines, rivers, cities);
        CommandResult result;
        try
        {
            result = editor.Execute(command);
        }
        catch (Exception problem)
        {
            // As for the pen (and EditingSession.RunSafely, which this
            // subset cannot use): report, never close the app; the map is unchanged.
            StatusMessage?.Invoke(this, "Not erased, because of an internal error: " + problem.Message);
            return;
        }

        string message = result.WasDone
            ? "Erased " + CountWords.Of(provinces.Count, "province") + ", " + CountWords.Of(cities.Count, "city") + ", " + CountWords.Of(lines.Count, "lone line") + " and "
                + CountWords.Of(rivers.Count, "river") + " (Ctrl+Z brings them back)."
            : "Not erased: " + result.RefusalReason;
        if (result.WasDone && command.KeptShape != null)
        {
            message += " " + command.KeptShape;
        }

        StatusMessage?.Invoke(this, message);
    }

    // The rectangle or lasso being drawn: a thin dashed line in the eraser's red.
    private void PaintArea(DrawingContext context, Viewport viewport)
    {
        if (area.Count < 2)
        {
            return;
        }

        Pen pen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 1) { DashStyle = DashStyle.Dash };
        for (int i = 0; i < area.Count; i++)
        {
            Position a = viewport.ToScreen(area[i]);
            Position b = viewport.ToScreen(area[(i + 1) % area.Count]);
            context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }
    }
}
