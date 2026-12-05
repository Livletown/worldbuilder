// SelectToolMoveFeatures.cs
//
// WHAT: the part of the Select tool ("partial class") that moves cities,
// rivers and lone lines (after 0.15.0, the project owner's request
// "moving cities, rivers, lone lines"). When the selection holds any of
// them, a drag moves the whole selection (provinces included) with one
// MoveSelectionCommand (subset 1.5): one undo step. While dragging, the
// lines and the city squares follow the cursor, like the province outlines.
//
// WHY A SEPARATE FILE: SelectToolMove.cs stays under the 300-line limit.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Moving cities, rivers and lone lines with the selection (see the file header).</summary>
public sealed partial class SelectTool
{
    // The half-size, in pixels, of a moving city's square.
    private const double MovingCityHalf = 4;

    // Moves everything selected by an offset (map units), as one undo step.
    private void MoveEverything(Position offset)
    {
        double scale = view.Viewport.Scale;
        double fit = FitToNeighbours ? ToolSettings.FitPixels / scale : 0;
        List<string> provinces = new List<string>(selected);
        List<string> lines = new List<string>(selectedLines);
        List<string> rivers = new List<string>(selectedRivers);
        List<string> cities = new List<string>(selectedCities);
        CommandResult result;
        try
        {
            result = editor.Execute(new MoveSelectionCommand(provinces, lines, rivers, cities, offset, fit,
                ToolSettings.SnapPixels / scale, BorderRestyler.For(editor)));
        }
        catch (Exception problem)
        {
            // A hidden fault must not close the app: the editor has put the map back.
            result = CommandResult.Refused("Move selection", "internal error: " + problem.Message);
        }

        // Moved lone lines are drawn again, so they get new border IDs: the
        // selection follows them (each moved line is lone again).
        if (result.WasDone && lines.Count > 0 && result.Changes != null)
        {
            ReselectMovedLines(result.Changes);
        }

        StatusMessage?.Invoke(this, result.WasDone ? "Selection moved." : "Not moved: " + result.RefusalReason);
    }

    // Selects the lone lines that the move made: borders added by the step
    // that are lone (no province on either side).
    private void ReselectMovedLines(ProvinceChanges changes)
    {
        HashSet<string> lone = new HashSet<string>(editor.Map.FindLoneBorderIds(), StringComparer.Ordinal);
        selectedLines.RemoveAll(id => !editor.Map.HasBorder(id));
        foreach (string id in changes.Borders.AddedBorderIds)
        {
            if (lone.Contains(id) && !selectedLines.Contains(id))
            {
                selectedLines.Add(id);
            }
        }

        SelectionWasChanged();
    }

    // The selected rivers, lone lines and cities, shifted by the drag.
    private void PaintMovingFeatures(DrawingContext context, Viewport viewport)
    {
        Pen pen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 2);
        foreach (string id in selectedLines)
        {
            if (editor.Map.HasBorder(id))
            {
                DrawShiftedLine(context, viewport, pen, editor.Map.FullLine(editor.Map.GetBorder(id)));
            }
        }

        foreach (string id in selectedRivers)
        {
            River? river = editor.Features.FindRiver(id);
            if (river != null)
            {
                DrawShiftedLine(context, viewport, pen, river.Line);
            }
        }

        foreach (string id in selectedCities)
        {
            City? city = editor.Features.FindCity(id);
            if (city != null)
            {
                Position at = viewport.ToScreen(new Position(city.Position.X + moveOffset.X, city.Position.Y + moveOffset.Y));
                context.DrawRectangle(null, pen, new Rect(at.X - MovingCityHalf, at.Y - MovingCityHalf, 2 * MovingCityHalf, 2 * MovingCityHalf));
            }
        }
    }

    // An open line (not joined back to its start), shifted by the drag.
    private void DrawShiftedLine(DrawingContext context, Viewport viewport, Pen pen, IReadOnlyList<Position> line)
    {
        for (int i = 0; i + 1 < line.Count; i++)
        {
            Position sa = viewport.ToScreen(new Position(line[i].X + moveOffset.X, line[i].Y + moveOffset.Y));
            Position sb = viewport.ToScreen(new Position(line[i + 1].X + moveOffset.X, line[i + 1].Y + moveOffset.Y));
            context.DrawLine(pen, new Point(sa.X, sa.Y), new Point(sb.X, sb.Y));
        }
    }
}
