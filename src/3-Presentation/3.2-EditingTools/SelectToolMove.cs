// SelectToolMove.cs
//
// WHAT: the part of the Select tool ("partial class") that changes the
// map: dragging the selection to move it (one TransformProvincesCommand,
// subset 1.5, one undo step), fitting the selection to its neighbours
// where it is, and merging it. While dragging, the outlines of the
// selection follow the cursor (only the top sheet is redrawn).
//
// WHY: step 10c merged the Move province tool into the Select tool (see
// SelectTool.cs for the rule that prevents accidental moves). With "Fit to
// neighbours" on (the default), thin gaps and overlaps against the
// provinces the selection lands next to are closed (ProvinceMover, 1.1).
// Distances are in screen pixels (ToolSettings), so the fit closes the
// gaps the user can see at the current zoom.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Moving, fitting and merging the selection (see the file header).</summary>
public sealed partial class SelectTool
{
    // While dragging, the outlines of at most this many provinces follow the
    // cursor; past that, only the box round the selection (drawing thousands
    // of outlines at every mouse move would make the drag stutter).
    private const int MostOutlinesWhileMoving = 300;

    private Position moveFrom;          // map units
    private Position moveOffset;        // map units
    private bool moving;

    /// <summary>True (the default): a moved selection is fitted to its new neighbours.</summary>
    public bool FitToNeighbours { get; set; } = true;

    /// <summary>True while the selection is being dragged.</summary>
    public bool IsMoving
    {
        get { return moving; }
    }

    /// <summary>
    /// Fits the selected provinces to their neighbours, where they are
    /// (closes thin gaps and overlaps), all together as one undo step.
    /// </summary>
    /// <returns>What happened (also sent as a status message).</returns>
    public CommandResult FitSelected()
    {
        CommandResult result;
        if (selected.Count == 0)
        {
            result = CommandResult.Refused("Fit provinces", "select a province first.");
        }
        else
        {
            double scale = view.Viewport.Scale;
            List<string> group = new List<string>(selected);
            ShapeTransform inPlace = ShapeTransform.Move(new Position(0, 0));
            result = RunSafely(() => new TransformProvincesCommand(group, inPlace, ToolSettings.FitPixels / scale,
                ToolSettings.SnapPixels / scale, BorderRestyler.For(editor), false), "Fit provinces");
        }

        StatusMessage?.Invoke(this, result.WasDone ? "Fitted to the neighbours." : "Not fitted: " + result.RefusalReason);
        return result;
    }

    private void StartMove()
    {
        moving = true;
        moveFrom = view.Viewport.ToMap(pressedAt);
        moveOffset = new Position(0, 0);
    }

    private void DragTo(Position screen)
    {
        Position now = view.Viewport.ToMap(screen);
        moveOffset = new Position(now.X - moveFrom.X, now.Y - moveFrom.Y);
    }

    private void StopMove()
    {
        moving = false;
        moveOffset = new Position(0, 0);
    }

    private void FinishMove(Position screen)
    {
        DragTo(screen);
        Position offset = moveOffset;
        StopMove();
        if (selectedCities.Count + selectedLines.Count + selectedRivers.Count > 0)
        {
            MoveEverything(offset);
            return;
        }

        if (selected.Count == 0)
        {
            return;
        }

        double scale = view.Viewport.Scale;
        double fit = FitToNeighbours ? ToolSettings.FitPixels / scale : 0;
        List<string> group = new List<string>(selected);
        CommandResult result = RunSafely(() => new TransformProvincesCommand(group, ShapeTransform.Move(offset), fit,
            ToolSettings.SnapPixels / scale, BorderRestyler.For(editor), false), "Move provinces");
        StatusMessage?.Invoke(this, result.WasDone
            ? (group.Count == 1 ? "Province moved." : group.Count + " provinces moved.")
            : "Not moved: " + result.RefusalReason);
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        PaintSelectionOutlines(context, viewport);
        PaintArea(context, viewport);
        if (moving)
        {
            PaintMovingOutlines(context, viewport);
            PaintMovingFeatures(context, viewport);
        }
    }

    /// <summary>
    /// Draws the selected provinces' outlines, 3 pixels wide (also used by
    /// the Scale and rotate tool, which works on this selection).
    /// </summary>
    /// <param name="context">Where to draw, in screen pixels.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    public void PaintSelectionOutlines(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);

        // Drawn through the viewport's transform, with a pen width divided
        // by the zoom, so they stay 3 pixels wide at every zoom.
        PaintCityOutlines(context, viewport);
        PaintLineOutlines(context, viewport);
        ProvinceShapes? shapes = view.Shapes;
        if (shapes == null)
        {
            return;
        }

        Pen pen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), SelectionPixels / viewport.Scale);
        int level = DetailLevels.LevelFor(viewport.Scale);
        Matrix toScreen = new Matrix(viewport.Scale, 0, 0, viewport.Scale, viewport.OffsetX, viewport.OffsetY);
        using (context.PushTransform(toScreen))
        {
            foreach (string provinceId in selected)
            {
                if (shapes.Has(provinceId))
                {
                    context.DrawGeometry(null, pen, shapes.GeometryAt(provinceId, level));
                }
            }
        }
    }

    // The rectangle or lasso being drawn: a thin dashed line.
    private void PaintArea(DrawingContext context, Viewport viewport)
    {
        if (area.Count < 2)
        {
            return;
        }

        Pen pen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 1) { DashStyle = DashStyle.Dash };
        for (int i = 0; i < area.Count; i++)
        {
            Position a = viewport.ToScreen(area[i]);
            Position b = viewport.ToScreen(area[(i + 1) % area.Count]);
            context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }
    }

    // The selection's outlines, shifted by the drag (or its box, for a big selection).
    private void PaintMovingOutlines(DrawingContext context, Viewport viewport)
    {
        ProvinceShapes? shapes = view.Shapes;
        if (shapes == null)
        {
            return;
        }

        Pen pen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 2);
        List<Position> allCorners = new List<Position>();
        foreach (string provinceId in selected)
        {
            if (!shapes.Has(provinceId))
            {
                continue;
            }

            foreach (IReadOnlyList<Position> outline in shapes.OutlinesOf(provinceId))
            {
                if (selected.Count > MostOutlinesWhileMoving)
                {
                    BoundingBox box = BoundingBox.Around(outline);
                    allCorners.Add(new Position(box.MinX, box.MinY));
                    allCorners.Add(new Position(box.MaxX, box.MaxY));
                    continue;
                }

                DrawShifted(context, viewport, pen, outline);
            }
        }

        if (allCorners.Count > 0)
        {
            BoundingBox whole = BoundingBox.Around(allCorners);
            DrawShifted(context, viewport, pen, AreaSelection.Rectangle(new Position(whole.MinX, whole.MinY),
                new Position(whole.MaxX, whole.MaxY)));
        }
    }

    private void DrawShifted(DrawingContext context, Viewport viewport, Pen pen, IReadOnlyList<Position> outline)
    {
        for (int i = 0; i < outline.Count; i++)
        {
            Position a = outline[i];
            Position b = outline[(i + 1) % outline.Count];
            Position sa = viewport.ToScreen(new Position(a.X + moveOffset.X, a.Y + moveOffset.Y));
            Position sb = viewport.ToScreen(new Position(b.X + moveOffset.X, b.Y + moveOffset.Y));
            context.DrawLine(pen, new Point(sa.X, sa.Y), new Point(sb.X, sb.Y));
        }
    }

    /// <summary>
    /// Merges the selected provinces into the first one selected, as one
    /// undoable command. Needs at least two selected provinces.
    /// </summary>
    /// <returns>What happened (also sent as a status message).</returns>
    public CommandResult MergeSelected()
    {
        CommandResult result;
        if (selected.Count < 2)
        {
            result = CommandResult.Refused("Merge provinces", "Select at least two provinces (Shift-click to add one).");
        }
        else
        {
            string kept = selected[0];
            List<string> absorbed = selected.GetRange(1, selected.Count - 1);
            result = RunSafely(() => new MergeProvincesCommand(kept, absorbed), "Merge provinces");
            if (result.WasDone)
            {
                selected.Clear();
                selected.Add(kept);
                SelectionWasChanged();
            }
        }

        StatusMessage?.Invoke(this, result.WasDone ? "Provinces merged." : "Not merged: " + result.RefusalReason);
        return result;
    }

    // Makes and runs a command. Both inside the "try": a strange zoom could
    // give a distance a command refuses (it throws), and a hidden fault in
    // the geometry must never close the app (the editor has already put
    // the map back as it was).
    private CommandResult RunSafely(Func<IMapCommand> make, string name)
    {
        try
        {
            return editor.Execute(make());
        }
        catch (Exception problem)
        {
            return CommandResult.Refused(name, "internal error: " + problem.Message);
        }
    }
}
