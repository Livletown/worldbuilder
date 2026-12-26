// CartographyToolPen.cs
//
// WHAT: the free pen of the Cartography tool: draws exactly where the hand
// goes, in the chosen colour, as an open line or as a filled shape.
//
// WHY APART FROM "LINE": a road or a wall is a kind of thing, which the app
// draws in its own way along the hand's line. The pen adds nothing: it is
// for everything the app has no symbol for.

using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The part of the tool that draws with the pen.</summary>
public sealed partial class CartographyTool
{
    // The pen's line through the points drawn so far.
    private DrawnLine PenLine(string id, IReadOnlyList<Position> points)
    {
        return new DrawnLine(id, LineKind.Pen.Id, points, Unit * Options.Size, ExtraFields.None)
        {
            Colour = Options.PenColourId,

            // Two points hold no surface.
            Filled = Options.PenFilled && points.Count >= 3,
        };
    }

    private void FinishPen()
    {
        if (stroke.Count == 1)
        {
            // A click without a movement makes a dot: a line far shorter than it is wide.
            double little = 0.001 * Unit;
            stroke.Add(new Position(stroke[0].X + little, stroke[0].Y));
        }

        // Every point is kept, unlike a road's (FinishLine): with fewer, the
        // curve drawn through them would bulge between two far corners.
        List<Position> points = new List<Position>(stroke);
        stroke.Clear();
        Change("Draw with the pen", new Drawing[] { PenLine(StableIds.NewDrawingId(), points) }, null, "Drawn.");
    }

    // The road or the pen's line being drawn.
    private void PaintStroke(DrawingContext context, Viewport viewport)
    {
        if (pressedAt == null || stroke.Count < 2)
        {
            return;
        }

        if (Options.Action == CartographyAction.Line)
        {
            PaintOne(context, new DrawnLine("", Options.LineKindId, stroke.ToArray(), Unit * Options.Size, ExtraFields.None), viewport);
        }
        else if (Options.Action == CartographyAction.Pen)
        {
            PaintOne(context, PenLine("", stroke.ToArray()), viewport);
        }
    }
}
