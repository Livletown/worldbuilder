// ShapeToolPaint.cs
//
// WHAT: the drawing part of the Edit shape tool ("partial class"): the
// lines of the provinces being edited (a route dashed, an exact line
// solid), their nodes (a square for a junction, a smaller square for an
// inner node, filled blue when selected), and, while dragging, the lines
// as they will be, or the selection rectangle.
//
// WHY A SEPARATE FILE: ShapeTool.cs reads as "what a press, a drag and a
// release do"; the drawing would hide it.
//
// Speed: a big styled coast can have thousands of nodes. Past
// MostNodesDrawn, inner nodes that are not selected are left out (the
// lines are still drawn); zoom in to see and grab them.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Drawing of the Edit shape tool (see the file header).</summary>
public sealed partial class ShapeTool
{
    /// <summary>Past this many nodes on screen, unselected inner nodes are not drawn.</summary>
    public const int MostNodesDrawn = 4000;

    // The half size of the squares, in pixels.
    private const double JunctionHalf = 4.5;
    private const double InnerHalf = 3.0;

    private static readonly Color RouteColour = Color.FromRgb(0xE6, 0x7E, 0x22);

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (nodes == null)
        {
            return;
        }

        Position offset = DragOffset(viewport);
        IBrush blue = new SolidColorBrush(ToolSettings.SelectionColour);
        Pen exactPen = new Pen(blue, 1.5);
        Pen routePen = new Pen(new SolidColorBrush(RouteColour), 1.5) { DashStyle = DashStyle.Dash };
        foreach (ShapeLine line in nodes.Lines)
        {
            Pen pen = line.Kind == ShapeLineKind.Route ? routePen : exactPen;
            for (int i = 0; i + 1 < line.Positions.Count; i++)
            {
                Position a = viewport.ToScreen(Shifted(line, i, offset));
                Position b = viewport.ToScreen(Shifted(line, i + 1, offset));
                context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
            }
        }

        PaintNodes(context, viewport, offset, blue);
        if (grab == Grab.Box && dragging)
        {
            Pen dashed = new Pen(blue, 1) { DashStyle = DashStyle.Dash };
            double left = Math.Min(pressedScreen.X, currentScreen.X);
            double top = Math.Min(pressedScreen.Y, currentScreen.Y);
            Rect area = new Rect(left, top, Math.Abs(currentScreen.X - pressedScreen.X), Math.Abs(currentScreen.Y - pressedScreen.Y));
            context.DrawRectangle(null, dashed, area);
        }
    }

    private void PaintNodes(DrawingContext context, Viewport viewport, Position offset, IBrush blue)
    {
        Pen outline = new Pen(blue, 1);
        IReadOnlyList<KeyValuePair<ShapeNode, Position>> all = nodes!.AllNodes();
        bool many = all.Count > MostNodesDrawn;
        foreach (KeyValuePair<ShapeNode, Position> entry in all)
        {
            bool isSelected = selected.Contains(entry.Key);
            if (many && !isSelected && !entry.Key.IsJunction)
            {
                continue;
            }

            Position map = isSelected ? new Position(entry.Value.X + offset.X, entry.Value.Y + offset.Y) : entry.Value;
            Position at = viewport.ToScreen(map);
            double half = entry.Key.IsJunction ? JunctionHalf : InnerHalf;
            IBrush fill = isSelected ? blue : ToolSettings.HandleBrush;
            context.DrawRectangle(fill, outline, new Rect(at.X - half, at.Y - half, 2 * half, 2 * half));
        }
    }

    // How far the selected nodes are being dragged, in map units (0 when no drag).
    private Position DragOffset(Viewport viewport)
    {
        if (grab != Grab.Nodes || !dragging)
        {
            return new Position(0, 0);
        }

        Position from = viewport.ToMap(pressedScreen);
        Position to = viewport.ToMap(currentScreen);
        return new Position(to.X - from.X, to.Y - from.Y);
    }

    // Position i of a line, moved by the drag offset when its node is selected.
    private Position Shifted(ShapeLine line, int i, Position offset)
    {
        Position p = line.Positions[i];
        return selected.Contains(line.NodeAt(i)) ? new Position(p.X + offset.X, p.Y + offset.Y) : p;
    }
}
