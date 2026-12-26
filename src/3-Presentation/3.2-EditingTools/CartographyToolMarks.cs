// CartographyToolMarks.cs
//
// WHAT: the part of the Cartography tool that shows what is selected, being
// moved or being erased.

using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The part of the tool that marks drawings.</summary>
public sealed partial class CartographyTool
{
    private void PaintMovedSelection(DrawingContext context, Viewport viewport)
    {
        if (moving && pressedAt != null)
        {
            foreach (Drawing drawing in Selected())
            {
                PaintOne(context, drawing.MovedBy(cursor.X - pressedAt.Value.X, cursor.Y - pressedAt.Value.Y), viewport);
            }
        }
    }

    // A box round each selected drawing, a red one round those being erased, and the dragged rectangle.
    private void PaintSelectionMarks(DrawingContext context, Viewport viewport)
    {
        Pen selectedPen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 1.5);
        Pen erasedPen = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 1.5);
        foreach (Drawing drawing in editor.Cartography.Drawings)
        {
            if (selectedIds.Contains(drawing.Id))
            {
                context.DrawRectangle(null, selectedPen, OnScreen(BoxOf(drawing), viewport), 3, 3);
            }
            else if (erased.Contains(drawing.Id))
            {
                context.DrawRectangle(null, erasedPen, OnScreen(BoxOf(drawing), viewport), 3, 3);
            }
        }

        if (Options.Action == CartographyAction.Select && pressedAt != null && !moving)
        {
            Pen dashed = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), 1, DashStyle.Dash);
            context.DrawRectangle(null, dashed, OnScreen(BoundingBox.OfSegment(pressedAt.Value, cursor), viewport));
        }
    }

    // A text's real box is known only to the painter, which has the font.
    private BoundingBox BoxOf(Drawing drawing)
    {
        return drawing is DrawnText text ? view.CartographyPainter.BoxOf(text) : drawing.Box;
    }

    private static Rect OnScreen(BoundingBox box, Viewport viewport)
    {
        Position corner = viewport.ToScreen(new Position(box.MinX, box.MinY));
        return new Rect(corner.X, corner.Y, (box.MaxX - box.MinX) * viewport.Scale, (box.MaxY - box.MinY) * viewport.Scale).Inflate(2);
    }
}
