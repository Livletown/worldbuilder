// ShapeTool.cs
//
// WHAT: the "Edit shape" tool (step 10e): edit provinces' borders node by
// node, like the node tool of the Inkscape drawing program.
//   - click a province: its borders show their nodes (Shift-click: edit
//     another province too). Square = junction (where borders meet),
//     small square = inner node;
//   - click a node to select it (Shift: add or take away); drag round
//     nodes to select them all (a rectangle);
//   - drag a selected node: every selected node moves with it;
//   - drag a segment (the line between two nodes): both its nodes move;
//   - double-click a segment: a new node there;
//   - Delete (or Backspace): delete the selected inner nodes (junctions
//     can only be moved: deleting one would change which borders meet);
//   - Escape: unselect the nodes.
// Each drag, new node or deletion is one "Edit shape" command
// (ReshapeBordersCommand, subset 1.5), so one undo step.
//
// ROUTE OR EXACT NODES (the project owner's choice, 5 December 2026: "both,
// with a Route/Nodes switch"): with "Edit routes" on, a styled border that
// still has its recipe shows its ROUTE (the rough guide its style made it
// from, dashed); moving those nodes makes the style generate the border
// again, keeping its look. Borders without a recipe, and every border with
// "Edit routes" off, show their EXACT nodes, which move as they are.
//
// WHY: shared borders are stored once (design decision 6), so moving a
// node of a border moves it for both provinces; no gap can open.
//
// The drawing is in ShapeToolPaint.cs, the commands in ShapeToolEdits.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Edits provinces' borders node by node (see the file header).</summary>
public sealed partial class ShapeTool : IMapTool
{
    /// <summary>How near (in pixels) a press must be to grab a node.</summary>
    public const double NodePixels = 6.0;

    /// <summary>How near (in pixels) a press must be to grab a segment.</summary>
    public const double SegmentPixels = 5.0;

    /// <summary>How far (in pixels) the cursor must go before a press becomes a drag.</summary>
    public const double DragPixels = 3.0;

    /// <summary>Two presses closer than this many milliseconds (and pixels: <see cref="DragPixels"/>) make a double-click.</summary>
    public const long DoubleClickMilliseconds = 500;

    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly List<string> provinceIds = new List<string>();
    private readonly HashSet<ShapeNode> selected = new HashSet<ShapeNode>();
    private bool editRoutes = true;
    private ShapeNodes? nodes;

    private Grab grab = Grab.None;
    private Position pressedScreen;
    private Position currentScreen;
    private bool dragging;
    private bool pressExtends;  // Shift (or Ctrl/Cmd) was held on the press
    private long lastPressTicks = long.MinValue;
    private Position lastPressScreen;

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The editor that receives the commands.</param>
    public ShapeTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
        editor.Changed += OnMapChanged;
    }

    // What the press in progress holds.
    private enum Grab
    {
        None,
        Nodes,  // the selected nodes (pressed on one, or on a segment)
        Box,    // empty space: a rectangle selection, or a click on a province
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>The provinces being edited.</summary>
    public IReadOnlyList<string> EditedProvinces
    {
        get { return provinceIds; }
    }

    /// <summary>The lines and nodes shown, or null when no province is edited.</summary>
    public ShapeNodes? Nodes
    {
        get { return nodes; }
    }

    /// <summary>The selected nodes.</summary>
    public IReadOnlyCollection<ShapeNode> SelectedNodes
    {
        get { return selected; }
    }

    /// <summary>
    /// True (the default): styled borders with a recipe show their route,
    /// and the style makes them again. False: every border shows its exact nodes.
    /// </summary>
    public bool EditRoutes
    {
        get
        {
            return editRoutes;
        }

        set
        {
            editRoutes = value;
            selected.Clear();
            Refresh();
        }
    }

    /// <summary>Starts editing some provinces (for example those chosen with the Select tool).</summary>
    /// <param name="ids">The provinces; may be empty.</param>
    public void Edit(IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        provinceIds.Clear();
        provinceIds.AddRange(ids);
        selected.Clear();
        Refresh();
    }

    /// <summary>Stops listening to the editor (call before throwing the tool away).</summary>
    public void Detach()
    {
        editor.Changed -= OnMapChanged;
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        long now = Environment.TickCount64;
        bool doubleClick = now - lastPressTicks <= DoubleClickMilliseconds
            && SegmentMath.Distance(screen, lastPressScreen) <= DragPixels;
        lastPressTicks = now;
        lastPressScreen = screen;
        pressedScreen = screen;
        currentScreen = screen;
        dragging = false;
        pressExtends = extend;
        grab = Grab.Box;
        if (nodes == null)
        {
            return;
        }

        ShapeNode? node = NodeNear(screen);
        if (node != null)
        {
            PressOnNode(node.Value, extend);
            return;
        }

        (ShapeLine Line, int Segment, Position Where)? segment = SegmentNear(screen);
        if (segment != null && doubleClick)
        {
            grab = Grab.None;
            InsertNode(segment.Value.Line, segment.Value.Segment, segment.Value.Where);
            return;
        }

        if (segment != null)
        {
            ShapeLine line = segment.Value.Line;
            if (!extend)
            {
                selected.Clear();
            }

            selected.Add(line.NodeAt(segment.Value.Segment));
            selected.Add(line.NodeAt(segment.Value.Segment + 1));
            grab = Grab.Nodes;
            view.RedrawOverlay();
        }
    }

    private void PressOnNode(ShapeNode node, bool extend)
    {
        if (extend)
        {
            // Shift: add or take away, and nothing moves on this press.
            if (!selected.Remove(node))
            {
                selected.Add(node);
            }

            grab = Grab.None;
        }
        else
        {
            if (!selected.Contains(node))
            {
                selected.Clear();
                selected.Add(node);
            }

            grab = Grab.Nodes;
        }

        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (!buttonDown || grab == Grab.None)
        {
            return;
        }

        currentScreen = screen;
        if (!dragging && SegmentMath.Distance(screen, pressedScreen) >= DragPixels)
        {
            dragging = true;
        }

        if (dragging)
        {
            view.RedrawOverlay();
        }
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        Grab was = grab;
        bool dragged = dragging;
        grab = Grab.None;
        dragging = false;
        currentScreen = screen;
        if (was == Grab.Nodes && dragged)
        {
            Position from = view.Viewport.ToMap(pressedScreen);
            Position to = view.Viewport.ToMap(screen);
            MoveSelected(new Position(to.X - from.X, to.Y - from.Y));
        }
        else if (was == Grab.Box && dragged)
        {
            SelectInRectangle(pressedScreen, screen, extendOnly: pressExtends);
        }
        else if (was == Grab.Box)
        {
            ClickOnMap(screen);
        }

        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        if (grab == Grab.None)
        {
            selected.Clear();
        }

        grab = Grab.None;
        dragging = false;
        view.RedrawOverlay();
    }

    /// <summary>Selects the nodes inside a rectangle drawn on screen.</summary>
    /// <param name="corner">One corner, in pixels.</param>
    /// <param name="opposite">The opposite corner, in pixels.</param>
    /// <param name="extendOnly">True: add to the selection; false: the rectangle's nodes replace it.</param>
    public void SelectInRectangle(Position corner, Position opposite, bool extendOnly)
    {
        if (nodes == null)
        {
            return;
        }

        if (!extendOnly)
        {
            selected.Clear();
        }

        double left = Math.Min(corner.X, opposite.X);
        double right = Math.Max(corner.X, opposite.X);
        double top = Math.Min(corner.Y, opposite.Y);
        double bottom = Math.Max(corner.Y, opposite.Y);
        foreach (KeyValuePair<ShapeNode, Position> entry in nodes.AllNodes())
        {
            Position at = view.Viewport.ToScreen(entry.Value);
            if (at.X >= left && at.X <= right && at.Y >= top && at.Y <= bottom)
            {
                selected.Add(entry.Key);
            }
        }

        StatusMessage?.Invoke(this, selected.Count + " node(s) selected. Drag one of them to move them all; Delete removes them.");
        view.RedrawOverlay();
    }

    // A click with no drag on the map, away from nodes and segments: start
    // editing the province there (with Shift: edit it too).
    private void ClickOnMap(Position screen)
    {
        string? provinceId = editor.Map.FindProvinceAt(view.Viewport.ToMap(screen));
        if (provinceId == null)
        {
            selected.Clear();
            return;
        }

        if (pressExtends)
        {
            AddProvince(provinceId);
        }
        else if (!provinceIds.Contains(provinceId))
        {
            provinceIds.Clear();
            provinceIds.Add(provinceId);
            selected.Clear();
            Refresh();
        }

        StatusMessage?.Invoke(this, "Editing " + DescribeProvinces() + ": drag nodes or segments; double-click a segment to add a node.");
    }

    /// <summary>Adds a province to those being edited (Shift-click in the app).</summary>
    /// <param name="provinceId">The province.</param>
    public void AddProvince(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!provinceIds.Contains(provinceId))
        {
            provinceIds.Add(provinceId);
            Refresh();
        }
    }

    private string DescribeProvinces()
    {
        if (provinceIds.Count == 1)
        {
            string name = editor.Map.HasProvince(provinceIds[0]) ? editor.Map.GetProvince(provinceIds[0]).Name : "";
            return name.Length > 0 ? "\"" + name + "\"" : "the province";
        }

        return provinceIds.Count + " provinces";
    }

    // The map changed (this tool's command, undo, another tool): the nodes
    // are read again. IDs never change in an edit of this tool, so the
    // selection is kept; nodes that no longer exist are dropped from it.
    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        provinceIds.RemoveAll(id => !editor.Map.HasProvince(id));
        Refresh();
    }

    private void Refresh()
    {
        nodes = provinceIds.Count == 0 ? null : ShapeNodes.Build(editor.Map, provinceIds, editor.FindRecipe, editRoutes);
        if (nodes == null)
        {
            selected.Clear();
        }
        else
        {
            selected.RemoveWhere(node => nodes.PositionOf(node) == null);
        }

        view.RedrawOverlay();
    }

    // The node nearest to a screen position, within NodePixels, or null.
    private ShapeNode? NodeNear(Position screen)
    {
        ShapeNode? best = null;
        double bestDistance = NodePixels;
        foreach (KeyValuePair<ShapeNode, Position> entry in nodes!.AllNodes())
        {
            double distance = SegmentMath.Distance(screen, view.Viewport.ToScreen(entry.Value));
            if (distance <= bestDistance)
            {
                best = entry.Key;
                bestDistance = distance;
            }
        }

        return best;
    }

    // The segment nearest to a screen position, within SegmentPixels, with
    // the place on it (map units), or null.
    private (ShapeLine Line, int Segment, Position Where)? SegmentNear(Position screen)
    {
        (ShapeLine Line, int Segment, Position Where)? best = null;
        double bestDistance = SegmentPixels;
        foreach (ShapeLine line in nodes!.Lines)
        {
            for (int i = 0; i + 1 < line.Positions.Count; i++)
            {
                Position a = view.Viewport.ToScreen(line.Positions[i]);
                Position b = view.Viewport.ToScreen(line.Positions[i + 1]);
                double distance = SegmentMath.DistanceToSegment(screen, a, b);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    Position mapA = line.Positions[i];
                    Position mapB = line.Positions[i + 1];
                    double t = SegmentMath.ClosestParameter(view.Viewport.ToMap(screen), mapA, mapB);
                    best = (line, i, SegmentMath.PointAt(mapA, mapB, t));
                }
            }
        }

        return best;
    }
}
