// ShapeToolEdits.cs
//
// WHAT: the changes the Edit shape tool makes ("partial class": one class
// written in several files): moving the selected nodes, adding a node on a
// segment, deleting the selected nodes. Each one becomes ONE
// ReshapeBordersCommand (subset 1.5), so one undo step.
//
// HOW A CHANGE BECOMES A COMMAND:
//   - a junction that moves goes to the command's "moved points";
//   - a line whose inner nodes change goes, whole, to the "exact lines"
//     (exact nodes) or to the "new routes" (route nodes: the style then
//     makes the border again);
//   - in route mode, the command also gets a restyler, so the styled
//     borders ending at a moved junction are made again too.
//
// WHY A SEPARATE FILE: ShapeTool.cs reads as "what a press, a drag and a
// release do"; this file says what each of them changes.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The changes of the Edit shape tool (see the file header).</summary>
public sealed partial class ShapeTool
{
    /// <summary>Moves every selected node by the same offset, as one undo step.</summary>
    /// <param name="offset">How far, in map units (X to the right, Y down).</param>
    /// <returns>What happened, or null when nothing was selected.</returns>
    public CommandResult? MoveSelected(Position offset)
    {
        if (nodes == null || selected.Count == 0 || (offset.X == 0 && offset.Y == 0))
        {
            return null;
        }

        Dictionary<string, Position> movedPoints = new Dictionary<string, Position>(StringComparer.Ordinal);
        Dictionary<string, List<Position>> changedLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        foreach (ShapeNode node in selected)
        {
            Position at = nodes.PositionOf(node)!.Value;
            Position to = new Position(at.X + offset.X, at.Y + offset.Y);
            if (node.PointId != null)
            {
                movedPoints[node.PointId] = to;
                continue;
            }

            ShapeLine line = nodes.LineOf(node.BorderId!)!;
            if (!changedLines.ContainsKey(line.BorderId))
            {
                changedLines.Add(line.BorderId, new List<Position>(line.Positions));
            }

            changedLines[line.BorderId][node.Index] = to;
        }

        // The selection is kept through this move (see OnMapChanged).
        movingSelection = true;
        try
        {
            return Run(movedPoints, changedLines, "Moved");
        }
        finally
        {
            movingSelection = false;
        }
    }

    /// <summary>Adds a node on a segment where a screen position is (what a double-click does).</summary>
    /// <param name="screen">The position, in pixels; it must be within <see cref="SegmentPixels"/> of a segment.</param>
    /// <returns>What happened, or null when no segment is there.</returns>
    public CommandResult? InsertNodeAt(Position screen)
    {
        if (nodes == null)
        {
            return null;
        }

        (ShapeLine Line, int Segment, Position Where)? segment = SegmentNear(screen);
        return segment == null ? null : InsertNode(segment.Value.Line, segment.Value.Segment, segment.Value.Where);
    }

    // A new node on segment "index" of a line (between its positions index
    // and index + 1); it becomes the only selected node.
    private CommandResult InsertNode(ShapeLine line, int index, Position where)
    {
        List<Position> positions = new List<Position>(line.Positions);
        positions.Insert(index + 1, where);
        Dictionary<string, List<Position>> changedLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal)
        {
            { line.BorderId, positions },
        };
        CommandResult result = Run(new Dictionary<string, Position>(StringComparer.Ordinal), changedLines, "Node added");
        selected.Clear();
        if (result.WasDone)
        {
            ShapeNode added = new ShapeNode(null, line.BorderId, index + 1);
            if (nodes != null && nodes.PositionOf(added) != null)
            {
                selected.Add(added);
            }
        }

        view.RedrawOverlay();
        return result;
    }

    /// <summary>
    /// Deletes the selected inner nodes, as one undo step (Delete key).
    /// Junctions are kept: they can only be moved.
    /// </summary>
    /// <returns>What happened, or null when no inner node was selected.</returns>
    public CommandResult? DeleteSelectedNodes()
    {
        if (nodes == null)
        {
            return null;
        }

        Dictionary<string, List<Position>> changedLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        bool junctionKept = false;
        foreach (ShapeLine line in nodes.Lines)
        {
            List<Position> kept = new List<Position>();
            for (int i = 0; i < line.Positions.Count; i++)
            {
                if (!selected.Contains(line.NodeAt(i)) || line.NodeAt(i).IsJunction)
                {
                    kept.Add(line.Positions[i]);
                }
            }

            // A river keeps at least its 2 ends' worth of nodes.
            if (kept.Count != line.Positions.Count && kept.Count >= 2)
            {
                changedLines.Add(line.BorderId, kept);
            }
        }

        foreach (ShapeNode node in selected)
        {
            junctionKept = junctionKept || node.IsJunction;
        }

        if (changedLines.Count == 0)
        {
            StatusMessage?.Invoke(this, junctionKept
                ? "Junctions (where borders meet) cannot be deleted, only moved. Use the Eraser to remove a whole border."
                : "Select nodes first (click one, or drag round several).");
            return null;
        }

        CommandResult result = Run(new Dictionary<string, Position>(StringComparer.Ordinal), changedLines, "Deleted");
        if (result.WasDone)
        {
            selected.Clear();
            view.RedrawOverlay();
        }

        return result;
    }

    // Turns the changed lines into commands and runs them: one for the
    // borders (provinces and lone lines), one for the rivers. Both kinds
    // changed at once (rare) make two undo steps; if the river step is
    // refused, the border step is undone, so the edit is all or nothing.
    private CommandResult Run(Dictionary<string, Position> movedPoints, Dictionary<string, List<Position>> changedLines, string done)
    {
        Dictionary<string, List<Position>> exactLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        Dictionary<string, List<Position>> newRoutes = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        Dictionary<string, List<Position>> riverLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, List<Position>> entry in changedLines)
        {
            ShapeLine line = nodes!.LineOf(entry.Key)!;
            if (line.IsRiver)
            {
                riverLines.Add(entry.Key, entry.Value);
            }
            else if (line.Kind == ShapeLineKind.Route)
            {
                newRoutes.Add(entry.Key, entry.Value);
            }
            else
            {
                // The command takes the inner line only: the ends are the junctions.
                exactLines.Add(entry.Key, entry.Value.GetRange(1, entry.Value.Count - 2));
            }
        }

        double snap = ToolSettings.SnapPixels / view.Viewport.Scale;
        CommandResult? result = null;
        if (movedPoints.Count + exactLines.Count + newRoutes.Count > 0)
        {
            BorderRestyler? restyler = editRoutes ? BorderRestyler.For(editor) : null;
            result = RunSafely(() => new ReshapeBordersCommand(movedPoints, exactLines, newRoutes, restyler, FineSnap.From(snap)));
        }

        if (riverLines.Count > 0 && (result == null || result.WasDone))
        {
            bool bordersDone = result != null;
            Dictionary<string, RiverLine>? lines = RiverLines(riverLines, FineSnap.From(snap));
            result = lines == null
                ? CommandResult.Refused("Edit river", "the river's style would make it touch itself; try a smaller change.")
                : RunSafely(() => new RiverLinesCommand("Edit river", lines, snap));
            if (bordersDone && !result.WasDone)
            {
                editor.Undo();  // the borders' half of the edit goes too
            }
        }

        result ??= CommandResult.Refused("Edit shape", "nothing to change.");
        StatusMessage?.Invoke(this, result.WasDone ? done + "." : "Not done: " + result.RefusalReason);
        return result;
    }

    // Runs a command; a hidden fault must not close the app (the editor has
    // put the map back).
    private CommandResult RunSafely(Func<IMapCommand> makeMapCommand)
    {
        try
        {
            return editor.Execute(makeMapCommand());
        }
        catch (Exception problem)
        {
            return CommandResult.Refused("Edit shape", "internal error: " + problem.Message);
        }
    }

    private CommandResult RunSafely(Func<IFeatureCommand> makeFeatureCommand)
    {
        try
        {
            return editor.Execute(makeFeatureCommand());
        }
        catch (Exception problem)
        {
            return CommandResult.Refused("Edit river", "internal error: " + problem.Message);
        }
    }

    // The rivers' new lines: an exact line as it is; a route is turned into
    // a line by the river's style again (same seed), as for borders. Null
    // when a style would make a line touch itself.
    private Dictionary<string, RiverLine>? RiverLines(Dictionary<string, List<Position>> changed, double fineSnap)
    {
        Dictionary<string, RiverLine> result = new Dictionary<string, RiverLine>(StringComparer.Ordinal);
        BorderRestyler restyler = BorderRestyler.For(editor);
        foreach (KeyValuePair<string, List<Position>> entry in changed)
        {
            River river = editor.Features.FindRiver(entry.Key)!;
            if (nodes!.LineOf(entry.Key)!.Kind == ShapeLineKind.Exact || river.Recipe == null)
            {
                result.Add(entry.Key, new RiverLine(entry.Value, null));
                continue;
            }

            (List<Position> Line, Worldbuilder.Model.TerrainStyles.BorderRecipe Recipe)? made =
                restyler.FromGuide(river.Recipe, entry.Value, 2 * fineSnap);
            if (made == null)
            {
                return null;
            }

            result.Add(entry.Key, new RiverLine(made.Value.Line, made.Value.Recipe));
        }

        return result;
    }
}
