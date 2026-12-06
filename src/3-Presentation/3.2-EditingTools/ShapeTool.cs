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
//   - double-click a segment (or Ctrl+Alt+click it): a new node there;
//   - Insert (or "Add nodes"): a node in the middle of each segment whose
//     two ends are selected (0.18.0, ShapeToolNodes.cs);
//   - Delete, Backspace, "Delete nodes" or Ctrl+Alt+click on a node:
//     delete the selected inner nodes (junctions
//     can only be moved: deleting one would change which borders meet);
//   - Escape: unselect the nodes.
//   - a click on a lone line (a border with no province) or a river edits
//     it (Shift-click: edits it too); lines chosen with the Select tool
//     are edited when this tool is picked. A river's two ends are ordinary
//     nodes: they can be moved and deleted (2 nodes always stay). After
//     0.15.0, the project owner's request "editing rivers and lone edges".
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
// The mouse is handled in ShapeToolMouse.cs, the drawing in
// ShapeToolPaint.cs, the commands in ShapeToolEdits.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Edits provinces' borders node by node (see the file header).</summary>
public sealed partial class ShapeTool : IMapTool, IUndoesOwnSteps
{
    /// <summary>How near (in pixels) a press must be to grab a node.</summary>
    public const double NodePixels = 6.0;

    /// <summary>How near (in pixels) a press must be to grab a segment.</summary>
    public const double SegmentPixels = 5.0;

    /// <summary>How far (in pixels) the cursor must go before a press becomes a drag.</summary>
    public const double DragPixels = 3.0;

    /// <summary>
    /// At most this many provinces are edited at once: a whole map selected
    /// (Ctrl+A) would show about a million nodes and freeze the screen.
    /// </summary>
    public const int MostProvinces = 50;

    /// <summary>Two presses closer than this many milliseconds (and pixels: <see cref="DragPixels"/>) make a double-click.</summary>
    public const long DoubleClickMilliseconds = 500;

    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly List<string> provinceIds = new List<string>();
    private readonly List<string> lineIds = new List<string>();   // lone lines (border IDs) being edited
    private readonly List<string> riverIds = new List<string>();  // rivers being edited
    private readonly HashSet<ShapeNode> selected = new HashSet<ShapeNode>();
    private bool editRoutes = true;
    private ShapeNodes? nodes;

    private Grab grab = Grab.None;
    private Position pressedScreen;
    private Position currentScreen;
    private bool dragging;
    private bool movingSelection;  // true while this tool's own move runs (see OnMapChanged)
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

    /// <summary>The lone lines (border IDs) being edited.</summary>
    public IReadOnlyList<string> EditedLoneLines
    {
        get { return lineIds; }
    }

    /// <summary>The rivers being edited.</summary>
    public IReadOnlyList<string> EditedRivers
    {
        get { return riverIds; }
    }

    /// <summary>The lines and nodes shown, or null when nothing is edited.</summary>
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

    /// <summary>Stops listening to the editor (call before throwing the tool away).</summary>
    public void Detach()
    {
        editor.Changed -= OnMapChanged;
    }

    // The map changed (this tool's command, undo, another tool): the nodes
    // are read again. Junctions keep their IDs, so they stay selected. An
    // inner node is known by its border and its number along the line;
    // after a change that adds or removes nodes on a line (a node dropped on
    // its neighbour, an undone insertion), that number can mean another
    // node. So inner nodes stay selected only after this tool's own move,
    // and only on lines that kept their number of nodes.
    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        ShapeNodes? before = nodes;
        provinceIds.RemoveAll(id => !editor.Map.HasProvince(id));
        lineIds.RemoveAll(id => !editor.Map.HasBorder(id));
        riverIds.RemoveAll(id => editor.Features.FindRiver(id) == null);
        Refresh();
        selected.RemoveWhere(node => !node.IsJunction && !(movingSelection && SameNodeCount(before, node.BorderId!)));
    }

    // True when the line of a border has as many positions now as before.
    private bool SameNodeCount(ShapeNodes? before, string borderId)
    {
        ShapeLine? old = before?.LineOf(borderId);
        ShapeLine? now = nodes?.LineOf(borderId);
        return old != null && now != null && old.Positions.Count == now.Positions.Count;
    }

    private void Refresh()
    {
        List<River> rivers = new List<River>();
        foreach (string riverId in riverIds)
        {
            River? river = editor.Features.FindRiver(riverId);
            if (river != null)
            {
                rivers.Add(river);
            }
        }

        nodes = provinceIds.Count + lineIds.Count + rivers.Count == 0
            ? null
            : ShapeNodes.Build(editor.Map, provinceIds, lineIds, rivers, editor.FindRecipe, editRoutes);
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
