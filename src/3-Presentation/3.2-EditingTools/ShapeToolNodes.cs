// ShapeToolNodes.cs
//
// WHAT: adding and deleting nodes with the Edit shape tool ("partial
// class": one class written in several files), as in Inkscape's node tool:
//   - a double-click on a segment, or Ctrl+Alt+click: a node there;
//   - Insert (or the "Add nodes" button): a node in the middle of each
//     segment whose two ends are selected;
//   - Delete or Backspace (or the "Delete nodes" button), or Ctrl+Alt+click
//     on a node: the selected inner nodes go;
//   - BordersToRestyle: the borders that "Give the Draw tool's style"
//     (0.18.0, moved here from the Edit menu) acts on.
// Each change is one ReshapeBordersCommand, so one undo step (Run, in
// ShapeToolEdits.cs).
//
// WHY A SEPARATE FILE: ShapeToolEdits.cs stays under the 300-line limit.
// The buttons and keys were added in 0.18.0 because the project owner
// had not found the double-click and the Delete key.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Adding and deleting nodes, and the borders to restyle (see the file header).</summary>
public sealed partial class ShapeTool
{
    /// <summary>
    /// The borders "Give the Draw tool's style" acts on: those of the
    /// selected nodes (an inner node's border; every border shown that ends
    /// at a selected junction), or, when no node is selected, every border
    /// shown (the edited provinces' and lone lines'). Rivers are left out:
    /// they keep their own style.
    /// </summary>
    /// <returns>Border IDs, each once, in the order shown.</returns>
    public List<string> BordersToRestyle()
    {
        List<string> borders = new List<string>();
        if (nodes == null)
        {
            return borders;
        }

        HashSet<string> junctions = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> ofInnerNodes = new HashSet<string>(StringComparer.Ordinal);
        foreach (ShapeNode node in selected)
        {
            if (node.PointId != null)
            {
                junctions.Add(node.PointId);
            }
            else
            {
                ofInnerNodes.Add(node.BorderId!);
            }
        }

        foreach (ShapeLine line in nodes.Lines)
        {
            bool wanted = selected.Count == 0
                || ofInnerNodes.Contains(line.BorderId)
                || (line.StartPointId != null && junctions.Contains(line.StartPointId))
                || (line.EndPointId != null && junctions.Contains(line.EndPointId));
            if (!line.IsRiver && wanted)
            {
                borders.Add(line.BorderId);
            }
        }

        return borders;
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
    /// Adds a node in the middle of every segment whose two ends are both
    /// selected, as one undo step (the Insert key, or "Add nodes"; as
    /// Inkscape's "Insert new nodes into selected segments"). Clicking a
    /// segment selects its two ends, so: click a segment, then Insert.
    /// The new nodes become the selection, so pressing again halves again.
    /// </summary>
    /// <returns>What happened, or null when no segment had both ends selected.</returns>
    public CommandResult? InsertNodesInSelectedSegments()
    {
        if (nodes == null)
        {
            return null;
        }

        Dictionary<string, List<Position>> changedLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        List<ShapeNode> added = new List<ShapeNode>();
        foreach (ShapeLine line in nodes.Lines)
        {
            List<Position> positions = new List<Position>();
            for (int i = 0; i < line.Positions.Count; i++)
            {
                positions.Add(line.Positions[i]);
                bool bothEnds = i + 1 < line.Positions.Count
                    && selected.Contains(line.NodeAt(i)) && selected.Contains(line.NodeAt(i + 1));
                if (bothEnds)
                {
                    positions.Add(SegmentMath.PointAt(line.Positions[i], line.Positions[i + 1], 0.5));
                    added.Add(new ShapeNode(null, line.BorderId, positions.Count - 1));
                }
            }

            if (positions.Count != line.Positions.Count)
            {
                changedLines.Add(line.BorderId, positions);
            }
        }

        if (changedLines.Count == 0)
        {
            StatusMessage?.Invoke(this, "Select two neighbouring nodes first (clicking a segment selects its two ends), then add.");
            return null;
        }

        CommandResult result = Run(new Dictionary<string, Position>(StringComparer.Ordinal), changedLines, CountWords.Of(added.Count, "node") + " added");
        if (result.WasDone)
        {
            selected.Clear();
            foreach (ShapeNode node in added)
            {
                if (nodes != null && nodes.PositionOf(node) != null)
                {
                    selected.Add(node);
                }
            }

            view.RedrawOverlay();
        }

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
}
