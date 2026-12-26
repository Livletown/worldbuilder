// PenToolNodes.cs
//
// WHAT: the second way of drawing with the pen (step 10c), "straight
// segments": instead of dragging a freehand stroke, the user clicks nodes,
// and straight segments join them (like the pen of the Inkscape drawing
// program). This is the "route": with a line style chosen, the style
// turns the route into a natural border exactly as it does a freehand
// stroke (DrawLineCommand); with no style (or the Rule style), the border
// stays straight.
//   - click: add a node (it snaps to a junction or border, like the
//     freehand pen's marker shows);
//   - click the first node again (with 3 nodes or more): close the shape
//     and draw it;
//   - click the last node again (or double-click, or Enter): draw the line;
//   - Backspace or Ctrl+Z: take back the last node; Ctrl+Y or
//     Ctrl+Shift+Z: put it back (IUndoesOwnSteps, the project owner's
//     request after 0.15.0); Escape: drop the route.
//
// WHY: the project owner asked for "exactly the same tool [as Draw] but
// which does straight lines (the route) with nodes BEFORE borders are
// generated". Nodes are deliberate, so the route is not simplified.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The pen's straight-segment mode (see the file header).</summary>
public sealed partial class PenTool
{
    // The nodes placed so far, in MAP units.
    private readonly List<Position> nodes = new List<Position>();
    // Nodes taken back (Ctrl+Z), the last one taken back at the end, so
    // Ctrl+Y can put them back. Emptied as soon as a new node is clicked,
    // as in any undo history.
    private readonly List<Position> takenBack = new List<Position>();
    private Position? cursor;  // map units, for the segment following the cursor
    private bool straightSegments;

    /// <summary>
    /// False (the default): drag a freehand stroke. True: click nodes joined
    /// by straight segments. Switching drops a route not yet drawn.
    /// </summary>
    public bool StraightSegments
    {
        get
        {
            return straightSegments;
        }

        set
        {
            straightSegments = value;
            nodes.Clear();
            takenBack.Clear();
            stroke.Clear();
            drawing = false;
            view.RedrawOverlay();
        }
    }

    /// <summary>The nodes placed so far, in map units.</summary>
    public IReadOnlyList<Position> Nodes
    {
        get { return nodes; }
    }

    /// <inheritdoc/>
    public bool HasNodes
    {
        get { return nodes.Count > 0; }
    }

    /// <inheritdoc/>
    public void FinishNodes()
    {
        if (nodes.Count < 2)
        {
            StatusMessage?.Invoke(this, "Click at least two nodes before finishing the line.");
            return;
        }

        List<Position> line = new List<Position>(nodes);
        nodes.Clear();
        takenBack.Clear();
        view.RedrawOverlay();
        Draw(line);
    }

    /// <inheritdoc/>
    public void RemoveLastNode()
    {
        if (nodes.Count > 0)
        {
            takenBack.Add(nodes[nodes.Count - 1]);
            nodes.RemoveAt(nodes.Count - 1);
            view.RedrawOverlay();
        }
    }

    /// <inheritdoc/>
    public string? UndoOwnStep()
    {
        if (drawing)
        {
            // Ctrl+Z with the mouse button still down: the stroke is dropped.
            drawing = false;
            stroke.Clear();
            view.RedrawOverlay();
            return "the line being drawn";
        }

        if (nodes.Count == 0)
        {
            return null;
        }

        RemoveLastNode();
        return "the last node (" + nodes.Count + " left)";
    }

    /// <inheritdoc/>
    public string? RedoOwnStep()
    {
        if (!straightSegments || takenBack.Count == 0)
        {
            return null;
        }

        nodes.Add(takenBack[takenBack.Count - 1]);
        takenBack.RemoveAt(takenBack.Count - 1);
        view.RedrawOverlay();
        return "a node (" + nodes.Count + " now)";
    }

    /// <inheritdoc/>
    public void ForgetRedo()
    {
        takenBack.Clear();
    }

    private void PressedWithNodes(Position screen)
    {
        UpdateSnap(screen);
        Position here = snap != null && snap.Value.Kind != SnapKind.None ? snap.Value.Where : view.Viewport.ToMap(screen);
        if (nodes.Count >= 3 && IsNear(screen, nodes[0]))
        {
            nodes.Add(nodes[0]);  // closed exactly: a new shape
            FinishNodes();
            return;
        }

        if (nodes.Count >= 1 && IsNear(screen, nodes[nodes.Count - 1]))
        {
            // The last node clicked again (also the second click of a double-click).
            FinishNodes();
            return;
        }

        nodes.Add(here);
        takenBack.Clear();
        view.RedrawOverlay();
        StatusMessage?.Invoke(this, nodes.Count == 1
            ? "Click the next node. Click the last node again (or press Enter) to finish; click the first one to close the shape."
            : nodes.Count + " nodes. Enter or the last node again: finish. Backspace: take back a node. Escape: drop.");
    }

    // True when a screen position is within the snap distance of a node.
    private bool IsNear(Position screen, Position node)
    {
        return SegmentMath.Distance(view.Viewport.ToScreen(node), screen) <= ToolSettings.SnapPixels;
    }

    // The route: segments between nodes, a lighter segment to the cursor,
    // and a small square on every node.
    private void PaintNodes(DrawingContext context, Viewport viewport, IBrush brush, Pen pen)
    {
        if (nodes.Count == 0)
        {
            return;
        }

        for (int i = 0; i + 1 < nodes.Count; i++)
        {
            Position a = viewport.ToScreen(nodes[i]);
            Position b = viewport.ToScreen(nodes[i + 1]);
            context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }

        if (cursor != null)
        {
            Position last = viewport.ToScreen(nodes[nodes.Count - 1]);
            Position next = viewport.ToScreen(cursor.Value);
            Pen light = new Pen(brush, 1) { DashStyle = DashStyle.Dash };
            context.DrawLine(light, new Point(last.X, last.Y), new Point(next.X, next.Y));
        }

        foreach (Position node in nodes)
        {
            Position at = viewport.ToScreen(node);
            context.DrawRectangle(ToolSettings.HandleBrush, pen, new Rect(at.X - 3, at.Y - 3, 6, 6));
        }
    }
}
