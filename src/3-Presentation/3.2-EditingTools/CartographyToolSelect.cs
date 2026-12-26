// CartographyToolSelect.cs
//
// WHAT: the part of the Cartography tool that selects, moves, changes and
// erases drawings.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The part of the tool that selects and erases.</summary>
public sealed partial class CartographyTool
{
    private readonly HashSet<string> selectedIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> erased = new HashSet<string>(StringComparer.Ordinal);
    private bool moving;
    private bool adding;

    /// <summary>The selected drawings, in the layer's order (those undone or erased since are left out).</summary>
    /// <returns>A new list.</returns>
    public IReadOnlyList<Drawing> Selected()
    {
        List<Drawing> found = new List<Drawing>();
        foreach (Drawing drawing in editor.Cartography.Drawings)
        {
            if (selectedIds.Contains(drawing.Id))
            {
                found.Add(drawing);
            }
        }

        return found;
    }

    /// <summary>Selects drawings instead of the present ones.</summary>
    /// <param name="ids">Their IDs.</param>
    public void Select(IEnumerable<string> ids)
    {
        HashSet<string> wanted = new HashSet<string>(ids, StringComparer.Ordinal);
        if (!selectedIds.SetEquals(wanted))
        {
            selectedIds.Clear();
            selectedIds.UnionWith(wanted);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            view.RedrawOverlay();
        }
    }

    /// <summary>Erases the selected drawings (Delete key).</summary>
    public void DeleteSelected()
    {
        if (selectedIds.Count > 0)
        {
            string[] ids = new string[selectedIds.Count];
            selectedIds.CopyTo(ids);
            Select(Array.Empty<string>());
            Change("Erase drawings", null, ids, "Erased.");
        }
    }

    /// <summary>Changes every selected drawing, as one undo step.</summary>
    /// <param name="name">The step's name, for example "Resize drawings".</param>
    /// <param name="change">Gives the changed drawing (the same one to leave it as it is).</param>
    public void ChangeSelected(string name, Func<Drawing, Drawing> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        List<Drawing> changed = new List<Drawing>();
        foreach (Drawing drawing in Selected())
        {
            Drawing after = change(drawing);
            if (!after.Equals(drawing))
            {
                changed.Add(after);
            }
        }

        if (changed.Count > 0)
        {
            Change(name, changed, null, name + ".");
        }
    }

    /// <summary>Adds a copy of the selected drawings a little beside them, and selects the copies.</summary>
    public void CopySelected()
    {
        List<Drawing> copies = new List<Drawing>();
        List<string> ids = new List<string>();
        foreach (Drawing drawing in Selected())
        {
            Drawing copy = drawing.MovedBy(Unit * 0.5, Unit * 0.5) with { Id = StableIds.NewDrawingId() };
            copies.Add(copy);
            ids.Add(copy.Id);
        }

        if (copies.Count > 0 && Change("Copy drawings", copies, null, "Copied."))
        {
            Select(ids);
        }
    }

    // The drawing under a place: the last drawn that covers it, texts first (they lie on top).
    private string? DrawingAt(Position where)
    {
        double near = ToolSettings.PickFeaturePixels / view.Viewport.Scale;
        string? best = null;
        double bestRank = double.MinValue;
        foreach (Drawing drawing in editor.Cartography.Drawings)
        {
            if (!Covers(drawing, where, near))
            {
                continue;
            }

            // What stands further south is in front; ornaments lie behind everything.
            double rank = drawing switch
            {
                DrawnText => double.MaxValue,
                DrawnSymbol { IsCentred: true } => double.MinValue / 2,
                DrawnSymbol symbol => symbol.Place.Y,
                _ => double.MinValue / 4,
            };
            if (rank >= bestRank)
            {
                best = drawing.Id;
                bestRank = rank;
            }
        }

        return best;
    }

    private bool Covers(Drawing drawing, Position where, double near)
    {
        if (drawing is DrawnText text)
        {
            // Turned back, the text is a plain box. A bent text is taken as if it were straight, with more height.
            double angle = -text.Angle * Math.PI / 180;
            double dx = where.X - text.Place.X;
            double dy = where.Y - text.Place.Y;
            double x = (dx * Math.Cos(angle)) - (dy * Math.Sin(angle));
            double y = (dx * Math.Sin(angle)) + (dy * Math.Cos(angle));
            Size size = view.CartographyPainter.SizeOf(text);
            return Math.Abs(x) <= (size.Width / 2) + near && Math.Abs(y) <= (size.Height * (0.5 + Math.Abs(text.Bend))) + near;
        }

        if (!drawing.Box.Grow(near).Contains(where))
        {
            return false;
        }

        if (drawing is not DrawnLine line)
        {
            return true;
        }

        for (int i = 0; i + 1 < line.Points.Count; i++)
        {
            if (LineSimplifier.SquaredDistanceToSegment(where, line.Points[i], line.Points[i + 1]) <= near * near)
            {
                return true;
            }
        }

        return false;
    }

    private void PressSelect(Position where, bool extend)
    {
        adding = extend;
        string? under = DrawingAt(where);
        moving = under != null && !extend;
        if (under == null)
        {
            return;
        }

        if (extend)
        {
            HashSet<string> ids = new HashSet<string>(selectedIds, StringComparer.Ordinal);
            if (!ids.Remove(under))
            {
                ids.Add(under);
            }

            Select(ids);
        }
        else if (!selectedIds.Contains(under))
        {
            Select(new[] { under });
        }
    }

    private void ReleaseSelect(Position start, Position end, bool dragged)
    {
        if (moving)
        {
            moving = false;
            if (dragged)
            {
                ChangeSelected("Move drawings", drawing => drawing.MovedBy(end.X - start.X, end.Y - start.Y));
            }

            return;
        }

        if (!dragged)
        {
            if (!adding)
            {
                Select(Array.Empty<string>());
            }

            return;
        }

        BoundingBox box = BoundingBox.OfSegment(start, end);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        if (adding)
        {
            ids.UnionWith(selectedIds);
        }

        foreach (Drawing drawing in editor.Cartography.Drawings)
        {
            if (box.Contains(MiddleOf(drawing)))
            {
                ids.Add(drawing.Id);
            }
        }

        Select(ids);
    }

    private static Position MiddleOf(Drawing drawing)
    {
        BoundingBox box = drawing.Box;
        return new Position((box.MinX + box.MaxX) / 2, (box.MinY + box.MaxY) / 2);
    }

    private void EraseAt(Position where)
    {
        double radius = Options.BrushPixels / view.Viewport.Scale;
        foreach (Drawing drawing in editor.Cartography.Drawings)
        {
            if (SegmentMath.Distance(MiddleOf(drawing), where) <= radius || Covers(drawing, where, 0))
            {
                erased.Add(drawing.Id);
            }
        }
    }

    private void FinishErasing()
    {
        if (erased.Count > 0)
        {
            Change("Erase drawings", null, erased, erased.Count == 1 ? "Erased." : erased.Count + " drawings erased.");
            erased.Clear();
        }
    }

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
        if (drawing is DrawnText { Angle: 0, Bend: 0 } text)
        {
            Size size = view.CartographyPainter.SizeOf(text);
            return new BoundingBox(text.Place.X - (size.Width / 2), text.Place.Y - (size.Height / 2), text.Place.X + (size.Width / 2), text.Place.Y + (size.Height / 2));
        }

        return drawing.Box;
    }

    private static Rect OnScreen(BoundingBox box, Viewport viewport)
    {
        Position corner = viewport.ToScreen(new Position(box.MinX, box.MinY));
        return new Rect(corner.X, corner.Y, (box.MaxX - box.MinX) * viewport.Scale, (box.MaxY - box.MinY) * viewport.Scale).Inflate(2);
    }
}
