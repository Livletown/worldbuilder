// SelectToolLines.cs
//
// WHAT: the part of the Select tool ("partial class") that selects LINES:
// lone lines (borders with no province on either side, drawn in orange)
// and rivers. A click near one selects it (Shift-click adds it or takes it
// out), a rectangle or lasso selects those entirely inside it, Ctrl+A
// selects them all, and the selected ones are drawn thick in the selection
// colour. The Delete key then erases them with everything else selected
// (DeleteSelectionCommand, subset 1.5), as one undo step.
//
// WHY: before this, lone lines could not be selected at all, so the only
// way to remove a mess of them was to sweep the Eraser over each one. The
// project owner asked for an easier way to erase many provinces and lone
// lines, "and don't forget cities and rivers".
//
// The lines are kept in their own lists, like the cities: moving, merging,
// copying and the attribute panel still work on provinces (and cities) only.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Lone line and river selection of the Select tool (see the file header).</summary>
public sealed partial class SelectTool
{
    /// <summary>
    /// How near (in pixels) a click must be to a lone line or a river to
    /// pick it. Smaller than the pen's snap, because a river lies on top of
    /// provinces: a click a little beside it must still pick the province.
    /// </summary>
    public const double LinePickPixels = 5.0;

    // Selected lone line (border) IDs and river IDs, in the order they were picked.
    private readonly List<string> selectedLines = new List<string>();
    private readonly List<string> selectedRivers = new List<string>();

    /// <summary>The selected lone lines (border IDs), in the order they were picked.</summary>
    public IReadOnlyList<string> SelectedLoneLines
    {
        get { return selectedLines; }
    }

    /// <summary>The selected river IDs, in the order they were picked.</summary>
    public IReadOnlyList<string> SelectedRivers
    {
        get { return selectedRivers; }
    }

    /// <summary>True when anything at all is selected: provinces, cities, lone lines or rivers.</summary>
    public bool HasSelection
    {
        get { return selected.Count + selectedCities.Count + selectedLines.Count + selectedRivers.Count > 0; }
    }

    /// <summary>The river near a screen position (within <see cref="LinePickPixels"/>), or null.</summary>
    /// <param name="screen">The position, in screen pixels.</param>
    /// <returns>The river's ID, or null.</returns>
    public string? RiverAt(Position screen)
    {
        double reach = LinePickPixels / view.Viewport.Scale;
        return FeaturePicker.NearestRiver(editor.Features, view.Viewport.ToMap(screen), reach);
    }

    /// <summary>The lone line near a screen position (within <see cref="LinePickPixels"/>), or null.</summary>
    /// <param name="screen">The position, in screen pixels.</param>
    /// <returns>The border's ID, or null.</returns>
    public string? LoneLineAt(Position screen)
    {
        // Only lone lines are looked at (usually few), so a province's
        // border right beside one never gets in the way.
        Position where = view.Viewport.ToMap(screen);
        double bestDistance = LinePickPixels / view.Viewport.Scale;
        string? best = null;
        foreach (string borderId in editor.Map.FindLoneBorderIds())
        {
            double away = SegmentMath.DistanceToLine(where, editor.Map.FullLine(editor.Map.GetBorder(borderId)));
            if (away <= bestDistance)
            {
                bestDistance = away;
                best = borderId;
            }
        }

        return best;
    }

    // A click on a lone line or a river: it alone is selected; with Shift it
    // is added, or taken out if already selected.
    private void ClickLine(List<string> list, string id, bool extend)
    {
        if (!extend)
        {
            ClearAllLists();
        }

        if (extend && list.Contains(id))
        {
            list.Remove(id);
        }
        else if (!list.Contains(id))
        {
            list.Add(id);
        }

        SelectionWasChanged();
    }

    // Adds the lone lines and rivers inside the dragged area; returns how many.
    private int AddLinesInside()
    {
        int count = 0;
        foreach (string borderId in AreaSelection.LoneLinesInside(editor.Map, area))
        {
            if (!selectedLines.Contains(borderId))
            {
                selectedLines.Add(borderId);
            }

            count++;
        }

        foreach (string riverId in AreaSelection.RiversInside(editor.Features, area))
        {
            if (!selectedRivers.Contains(riverId))
            {
                selectedRivers.Add(riverId);
            }

            count++;
        }

        return count;
    }

    // Empties all four lists (provinces, cities, lone lines, rivers).
    private void ClearAllLists()
    {
        selected.Clear();
        selectedCities.Clear();
        selectedLines.Clear();
        selectedRivers.Clear();
    }

    // After a change of the map: lines that are gone, or are no longer lone
    // (a province now uses them), leave the selection. True if any left.
    private bool ForgetChangedLines()
    {
        if (selectedLines.Count == 0)
        {
            return false;
        }

        HashSet<string> lone = new HashSet<string>(editor.Map.FindLoneBorderIds(), StringComparer.Ordinal);
        return selectedLines.RemoveAll(id => !lone.Contains(id)) > 0;
    }

    // After a change of the rivers and cities: deleted rivers leave the selection.
    private bool ForgetDeletedRivers()
    {
        return selectedRivers.RemoveAll(id => editor.Features.FindRiver(id) == null) > 0;
    }

    // The selected lone lines and rivers, drawn thick in the selection colour.
    private void PaintLineOutlines(DrawingContext context, Viewport viewport)
    {
        Pen pen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), SelectionPixels + 1);
        foreach (string borderId in selectedLines)
        {
            if (editor.Map.HasBorder(borderId))
            {
                PaintLine(context, viewport, pen, editor.Map.FullLine(editor.Map.GetBorder(borderId)));
            }
        }

        foreach (string riverId in selectedRivers)
        {
            River? river = editor.Features.FindRiver(riverId);
            if (river != null)
            {
                PaintLine(context, viewport, pen, river.Line);
            }
        }
    }

    private static void PaintLine(DrawingContext context, Viewport viewport, Pen pen, IReadOnlyList<Position> line)
    {
        for (int i = 0; i + 1 < line.Count; i++)
        {
            Position a = viewport.ToScreen(line[i]);
            Position b = viewport.ToScreen(line[i + 1]);
            context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }
    }
}
