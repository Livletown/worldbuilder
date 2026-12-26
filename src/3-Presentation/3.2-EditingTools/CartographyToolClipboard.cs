// CartographyToolClipboard.cs
//
// WHAT: Ctrl+A, C, X and V for the Cartography tool. The copies are kept by
// the tool, for the open map only, as those of provinces are
// (EditingSessionClipboard.cs).
// WHY: with this tool in hand, the shortcuts must never touch the provinces,
// whose selection is not even shown.

using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The part of the tool that copies and pastes.</summary>
public sealed partial class CartographyTool
{
    private readonly List<Drawing> copied = new List<Drawing>();

    /// <summary>Selects every drawing (Ctrl+A). Only the Select action keeps a selection; with another one, nothing happens.</summary>
    public void SelectAll()
    {
        if (Options.Action != CartographyAction.Select)
        {
            StatusMessage?.Invoke(this, "Choose Select first.");
            return;
        }

        List<string> ids = new List<string>();
        foreach (Drawing drawing in editor.Cartography.Drawings)
        {
            ids.Add(drawing.Id);
        }

        Select(ids);
    }

    /// <summary>Remembers the selected drawings for <see cref="Paste"/> (Ctrl+C).</summary>
    public void KeepSelected()
    {
        IReadOnlyList<Drawing> selected = Selected();
        if (selected.Count == 0)
        {
            StatusMessage?.Invoke(this, "Nothing copied: select drawings first.");
            return;
        }

        copied.Clear();
        copied.AddRange(selected);
        StatusMessage?.Invoke(this, "Copied.");
    }

    /// <summary>Remembers the selected drawings, then erases them (Ctrl+X).</summary>
    public void CutSelected()
    {
        KeepSelected();
        DeleteSelected();
    }

    /// <summary>Draws what was copied again, centred on the cursor (Ctrl+V), and selects it.</summary>
    /// <param name="centre">Where, in map units; null for a little beside the place it was copied from.</param>
    public void Paste(Position? centre)
    {
        if (copied.Count == 0)
        {
            StatusMessage?.Invoke(this, "Nothing to paste: copy drawings first.");
            return;
        }

        List<Position> corners = new List<Position>();
        foreach (Drawing drawing in copied)
        {
            corners.Add(new Position(drawing.Box.MinX, drawing.Box.MinY));
            corners.Add(new Position(drawing.Box.MaxX, drawing.Box.MaxY));
        }

        BoundingBox box = BoundingBox.Around(corners);
        double dx = centre == null ? Unit * 0.5 : centre.Value.X - ((box.MinX + box.MaxX) / 2);
        double dy = centre == null ? Unit * 0.5 : centre.Value.Y - ((box.MinY + box.MaxY) / 2);
        AddCopies(copied, dx, dy, "Paste drawings", "Pasted.");
    }

    /// <summary>Adds a copy of the selected drawings a little beside them, and selects the copies.</summary>
    public void CopySelected()
    {
        AddCopies(Selected(), Unit * 0.5, Unit * 0.5, "Copy drawings", "Copied.");
    }

    private void AddCopies(IReadOnlyList<Drawing> originals, double dx, double dy, string name, string done)
    {
        List<Drawing> copies = new List<Drawing>();
        List<string> ids = new List<string>();
        foreach (Drawing drawing in originals)
        {
            Drawing copy = drawing.MovedBy(dx, dy) with { Id = StableIds.NewDrawingId() };
            copies.Add(copy);
            ids.Add(copy.Id);
        }

        if (copies.Count > 0 && Change(name, copies, null, done) && Options.Action == CartographyAction.Select)
        {
            Select(ids);
        }
    }
}
