// ShapeToolMouse.cs
//
// WHAT: the mouse part of the Edit shape tool ("partial class": one class
// written in several files): what a press, a drag and a release do, the
// rectangle selection of nodes, and a click that picks a province. The
// gestures themselves are listed in ShapeTool.cs.
//
// WHY A SEPARATE FILE: ShapeTool.cs stays under the 300-line limit.

using System;
using System.Collections.Generic;
using Avalonia.Input;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The mouse handling of the Edit shape tool (see the file header).</summary>
public sealed partial class ShapeTool
{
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

        // Ctrl+Alt+click (as in Inkscape): on a node deletes it, on a segment
        // adds one. On a Mac, Cmd+Option works too (Cmd is "Meta" here).
        KeyModifiers keys = view.LastPressModifiers;
        bool addOrDelete = (keys & (KeyModifiers.Control | KeyModifiers.Meta)) != 0 && (keys & KeyModifiers.Alt) != 0;
        ShapeNode? node = NodeNear(screen);
        if (node != null && addOrDelete)
        {
            grab = Grab.None;
            if (node.Value.IsJunction)
            {
                // Cannot be deleted: the selection stays as it was.
                StatusMessage?.Invoke(this, "Junctions (where borders meet) cannot be deleted, only moved.");
                return;
            }

            selected.Clear();
            selected.Add(node.Value);
            DeleteSelectedNodes();
            return;
        }

        if (node != null)
        {
            PressOnNode(node.Value, extend);
            return;
        }

        (ShapeLine Line, int Segment, Position Where)? segment = SegmentNear(screen);
        if (segment != null && (doubleClick || addOrDelete))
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
    /// <remarks>Ctrl+Z while a drag still goes on (the mouse button down) drops that drag: the nodes go back to
    /// where they were. Otherwise each finished drag is a map command, which the map's undo takes back.</remarks>
    public string? UndoOwnStep()
    {
        if (grab == Grab.None)
        {
            return null;
        }

        grab = Grab.None;
        dragging = false;
        view.RedrawOverlay();
        return "the drag in progress";
    }

    /// <inheritdoc/>
    public string? RedoOwnStep()
    {
        return null;
    }

    /// <inheritdoc/>
    public void ForgetRedo()
    {
        // Nothing to forget: this tool never puts an own step back.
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

        StatusMessage?.Invoke(this, CountWords.Of(selected.Count, "node") + " selected. Drag one of them to move them all; Delete removes them.");
        view.RedrawOverlay();
    }
}
