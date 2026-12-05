// MoveProvinceTool.cs
//
// WHAT: the "Move province" tool (step 6b): press on a province, drag, and
// release; the province moves by the distance dragged (MoveProvinceCommand,
// subset 1.5). While dragging, its outline follows the cursor. With "Fit to
// neighbours" on (the default), thin gaps and overlaps against the
// provinces it lands next to are closed. FitProvince does only the fitting,
// in place, for the "Fit selected" button.
//
// WHY: Alban asked to move provinces and fit them to their neighbours'
// borders. The rules of the move (it never takes land from neighbours; it
// keeps its ID and name) are in ProvinceMover.cs (1.1).
//
// The fit distance is in screen pixels (ToolSettings.FitPixels), like the
// snap distance, so fitting closes the gaps the user can see at the
// current zoom, whatever the zoom.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The province-moving tool (see the file header).</summary>
public sealed class MoveProvinceTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;
    private string? grabbed;
    private Position grabbedAt;  // in map units
    private Position offset;     // in map units

    /// <summary>Creates the tool for one map view and one editor.</summary>
    /// <param name="view">The view the tool works in.</param>
    /// <param name="editor">The editor that receives the commands.</param>
    public MoveProvinceTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>True (the default): a moved province is fitted to its new neighbours.</summary>
    public bool FitToNeighbours { get; set; } = true;

    /// <summary>The province being dragged, or null.</summary>
    public string? Grabbed
    {
        get { return grabbed; }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        grabbedAt = view.Viewport.ToMap(screen);
        grabbed = editor.Map.FindProvinceAt(grabbedAt);
        offset = new Position(0, 0);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (grabbed == null || !buttonDown)
        {
            return;
        }

        Position now = view.Viewport.ToMap(screen);
        offset = new Position(now.X - grabbedAt.X, now.Y - grabbedAt.Y);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        if (grabbed == null)
        {
            return;
        }

        string provinceId = grabbed;
        Position now = view.Viewport.ToMap(screen);
        Position moveBy = new Position(now.X - grabbedAt.X, now.Y - grabbedAt.Y);
        grabbed = null;
        view.RedrawOverlay();

        // A move of less than a pixel is a click, not a move.
        if (Math.Sqrt(moveBy.X * moveBy.X + moveBy.Y * moveBy.Y) * view.Viewport.Scale < 1)
        {
            return;
        }

        Run(provinceId, moveBy, FitToNeighbours);
    }

    /// <summary>Fits a province to its neighbours where it is (closes thin gaps and overlaps), as one undo step.</summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>What happened (also sent as a status message).</returns>
    public CommandResult FitProvince(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        return Run(provinceId, new Position(0, 0), true);
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        grabbed = null;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (grabbed == null || view.Shapes == null || !view.Shapes.Has(grabbed))
        {
            return;
        }

        Pen pen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 2);
        foreach (IReadOnlyList<Position> outline in view.Shapes.OutlinesOf(grabbed))
        {
            for (int i = 0; i < outline.Count; i++)
            {
                Position a = outline[i];
                Position b = outline[(i + 1) % outline.Count];
                Position sa = viewport.ToScreen(new Position(a.X + offset.X, a.Y + offset.Y));
                Position sb = viewport.ToScreen(new Position(b.X + offset.X, b.Y + offset.Y));
                context.DrawLine(pen, new Point(sa.X, sa.Y), new Point(sb.X, sb.Y));
            }
        }
    }

    private CommandResult Run(string provinceId, Position moveBy, bool fit)
    {
        double scale = view.Viewport.Scale;
        double fitDistance = fit ? ToolSettings.FitPixels / scale : 0;
        CommandResult result;
        try
        {
            // Made inside the "try": a strange zoom could give a distance
            // the command refuses (it throws), and that must not close the app.
            MoveProvinceCommand command = new MoveProvinceCommand(provinceId, moveBy, fitDistance, ToolSettings.SnapPixels / scale);
            result = editor.Execute(command);
        }
        catch (Exception problem)
        {
            result = CommandResult.Refused("Move province", "internal error: " + problem.Message);
        }

        StatusMessage?.Invoke(this, result.WasDone
            ? (moveBy.X == 0 && moveBy.Y == 0 ? "Province fitted to its neighbours." : "Province moved.")
            : "Not done: " + result.RefusalReason);
        return result;
    }
}
