// EraserTool.cs
//
// WHAT: the eraser (step 6b): the border under the cursor is shown in red;
// a click erases it; dragging erases every border the cursor passes over,
// all in ONE undo step (EraseBordersCommand, subset 1.5).
//
// What erasing does to provinces (BorderEraser.cs, 1.1): two provinces
// separated by an erased border become one, the larger keeping its ID and
// name; a province whose coast is erased disappears and leaves lone lines.
//
// WHY: the project owner asked for an eraser. Erasing whole borders (from junction to
// junction) and not pieces of them keeps the map's rules simple: every
// border still ends at junctions, and nothing is cut where the user did not
// draw. To erase only part of a border, draw a line across it first.
//
// RECTANGLE AND LASSO MODES (the project owner's choice): with Mode set to
// Rectangle or Lasso, a drag draws an area instead, and at release every
// province, city, lone line and river inside it is deleted, in one undo
// step (EraserToolArea.cs). This erases a whole corner of the map at once.
//
// BRUSH MODE (the project owner's request after 0.18.0): like the Borders
// mode, but every border that comes within a circle round the cursor
// (BrushPixels, in screen pixels) is erased, not only the one under it.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The eraser tool (see the file header).</summary>
public sealed partial class EraserTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;

    // Borders touched by the current drag, in the order they were met.
    private readonly List<string> marked = new List<string>();
    private readonly HashSet<string> markedSet = new HashSet<string>(StringComparer.Ordinal);  // the same IDs, to test fast
    private string? underCursor;
    private bool erasing;
    private Position lastScreen;  // the last position marked by the drag
    private Position? cursor;     // where the brush circle is drawn (null before any move)

    /// <summary>The brush's radius in screen pixels, for <see cref="EraserMode.Brush"/>.</summary>
    public double BrushPixels { get; set; } = 30;

    /// <summary>Creates an eraser for one map view and one editor.</summary>
    /// <param name="view">The view the eraser works in.</param>
    /// <param name="editor">The editor that receives the commands.</param>
    public EraserTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>The border under the cursor (shown in red), or null.</summary>
    public string? BorderUnderCursor
    {
        get { return underCursor; }
    }

    /// <summary>The borders marked by the drag in progress.</summary>
    public IReadOnlyList<string> Marked
    {
        get { return marked; }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        if (Mode == EraserMode.Rectangle || Mode == EraserMode.Lasso)
        {
            StartArea(screen);
            return;
        }

        marked.Clear();
        markedSet.Clear();
        erasing = true;
        lastScreen = screen;
        MarkUnder(screen);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        cursor = screen;
        if (Mode == EraserMode.Rectangle || Mode == EraserMode.Lasso)
        {
            if (buttonDown)
            {
                ExtendArea(screen);
            }

            return;
        }

        if (erasing && buttonDown)
        {
            // Points between the last position and this one, so that a quick
            // sweep with the brush leaves no gap (every third of its radius).
            double distance = SegmentMath.Distance(lastScreen, screen);
            int steps = Mode == EraserMode.Brush ? Math.Max(1, (int)Math.Ceiling(distance / Math.Max(3, BrushPixels / 3))) : 1;
            for (int k = 1; k <= steps; k++)
            {
                MarkUnder(SegmentMath.PointAt(lastScreen, screen, (double)k / steps));
            }
        }
        else
        {
            underCursor = FindUnder(screen);
        }

        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        if (areaDrawing)
        {
            FinishArea(screen);
            return;
        }

        if (!erasing)
        {
            return;
        }

        erasing = false;
        List<string> toErase = new List<string>(marked);
        marked.Clear();
        markedSet.Clear();
        view.RedrawOverlay();
        if (toErase.Count == 0)
        {
            return;  // a click beside every border
        }

        CommandResult result;
        try
        {
            result = editor.Execute(new EraseBordersCommand(toErase));
        }
        catch (Exception problem)
        {
            // As for the pen: report, never close the app; the map is unchanged.
            StatusMessage?.Invoke(this, "Not erased, because of an internal error: " + problem.Message);
            return;
        }

        underCursor = FindUnder(screen);
        StatusMessage?.Invoke(this, result.WasDone
            ? (toErase.Count == 1 ? "Border erased. " : toErase.Count + " borders erased. ")
                + CountWords.Of(editor.Map.ProvinceCount, "province") + "."
            : "Not erased: " + result.RefusalReason);
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        erasing = false;
        areaDrawing = false;
        area.Clear();
        marked.Clear();
        markedSet.Clear();
        underCursor = null;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        PaintArea(context, viewport);
        if (Mode == EraserMode.Brush && cursor != null)
        {
            BrushCircle.DrawOutline(context, cursor.Value, BrushPixels);
        }

        Pen pen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 3);
        List<string> shown = new List<string>(marked);
        if (underCursor != null && !shown.Contains(underCursor))
        {
            shown.Add(underCursor);
        }

        foreach (string borderId in shown)
        {
            if (!editor.Map.HasBorder(borderId))
            {
                continue;
            }

            List<Position> line = editor.Map.FullLine(editor.Map.GetBorder(borderId));
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Position a = viewport.ToScreen(line[i]);
                Position b = viewport.ToScreen(line[i + 1]);
                context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
            }
        }
    }

    private void MarkUnder(Position screen)
    {
        lastScreen = screen;
        if (Mode == EraserMode.Brush)
        {
            underCursor = null;
            foreach (string borderId in editor.Map.FindBordersNear(view.Viewport.ToMap(screen), BrushPixels / view.Viewport.Scale))
            {
                if (markedSet.Add(borderId))
                {
                    marked.Add(borderId);
                }
            }

            return;
        }

        underCursor = FindUnder(screen);
        if (underCursor != null && markedSet.Add(underCursor))
        {
            marked.Add(underCursor);
        }
    }

    private string? FindUnder(Position screen)
    {
        if (Mode == EraserMode.Brush)
        {
            return null;  // the circle shows what will be erased
        }

        double distance = ToolSettings.SnapPixels / view.Viewport.Scale;
        return editor.Map.FindBorderNear(view.Viewport.ToMap(screen), distance);
    }
}
