// CartographyToolSelect.cs
//
// WHAT: the part of the Cartography tool that selects, moves, changes and
// erases drawings.

using System;
using System.Collections.Generic;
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
            return view.CartographyPainter.Covers(text, where, near);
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

    private Position MiddleOf(Drawing drawing)
    {
        BoundingBox box = BoxOf(drawing);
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
}
