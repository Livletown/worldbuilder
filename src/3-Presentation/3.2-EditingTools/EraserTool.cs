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

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The eraser tool (see the file header).</summary>
public sealed partial class EraserTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;

    // Borders touched by the current drag, in the order they were met.
    private readonly List<string> marked = new List<string>();
    private string? underCursor;
    private bool erasing;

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
        if (Mode != EraserMode.Lines)
        {
            StartArea(screen);
            return;
        }

        marked.Clear();
        erasing = true;
        MarkUnder(screen);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (Mode != EraserMode.Lines)
        {
            if (buttonDown)
            {
                ExtendArea(screen);
            }

            return;
        }

        if (erasing && buttonDown)
        {
            MarkUnder(screen);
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
                + editor.Map.ProvinceCount.ToString("N0") + " provinces."
            : "Not erased: " + result.RefusalReason);
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        erasing = false;
        areaDrawing = false;
        area.Clear();
        marked.Clear();
        underCursor = null;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        PaintArea(context, viewport);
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
        underCursor = FindUnder(screen);
        if (underCursor != null && !marked.Contains(underCursor))
        {
            marked.Add(underCursor);
        }
    }

    private string? FindUnder(Position screen)
    {
        double distance = ToolSettings.SnapPixels / view.Viewport.Scale;
        return editor.Map.FindBorderNear(view.Viewport.ToMap(screen), distance);
    }
}
