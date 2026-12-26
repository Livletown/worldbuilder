// SelectToolArea.cs
//
// WHAT: the part of the Select tool ("partial class": one class written in
// several files) that turns a click or a dragged area into a selection:
// a click selects the province under it (a right click: its whole group
// or state, SelectToolClicks.cs); a rectangle
// or lasso selects the provinces inside it (AreaSelection.cs). Also here:
// clearing the selection, Ctrl+A and replacing the selection.
//
// WHY A SEPARATE FILE: SelectTool.cs reads as "what a press, a drag and a
// release become"; the details of each are here and in SelectToolMove.cs,
// so every file stays under 300 lines.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Clicks and areas of the Select tool (see the file header).</summary>
public sealed partial class SelectTool
{
    /// <summary>Clears the selection (the window calls this on Escape).</summary>
    public void ClearSelection()
    {
        if (HasSelection)
        {
            ClearAllLists();
            SelectionWasChanged();
        }
    }

    /// <summary>Selects every province, city, lone line and river of the map (Ctrl+A).</summary>
    public void SelectAll()
    {
        ClearAllLists();
        selectedLines.AddRange(editor.Map.FindLoneBorderIds());
        foreach (River river in editor.Features.Rivers)
        {
            selectedRivers.Add(river.Id);
        }

        foreach (Province province in editor.Map.Provinces)
        {
            selected.Add(province.Id);
        }

        foreach (City city in editor.Features.Cities)
        {
            selectedCities.Add(city.Id);
        }

        SelectionWasChanged();
    }

    /// <summary>Replaces the selection (for example with the provinces just pasted); no city, line or river stays selected.</summary>
    /// <param name="provinceIds">The provinces; those that do not exist are left out.</param>
    public void SelectOnly(IEnumerable<string> provinceIds)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        ClearAllLists();
        foreach (string provinceId in provinceIds)
        {
            if (editor.Map.HasProvince(provinceId) && !selected.Contains(provinceId))
            {
                selected.Add(provinceId);
            }
        }

        SelectionWasChanged();
    }

    // A click (no drag): the province under it is selected; with Shift it
    // is added, or taken out if already selected. A right click passes
    // the whole group or state (SelectToolClicks.cs) as "members".
    private void Click(string? under, bool extend, IReadOnlyList<string>? members = null)
    {
        if (!extend)
        {
            ClearAllLists();
        }

        if (under != null)
        {
            // The clicked province first, so it is the one kept by a merge.
            List<string> clicked = new List<string> { under };
            if (members != null)
            {
                foreach (string member in members)
                {
                    if (member != under)
                    {
                        clicked.Add(member);
                    }
                }
            }

            if (extend && (selected.Contains(under) || selectedCities.Contains(under)))
            {
                // A set for the check: a whole state can hold thousands of provinces.
                HashSet<string> taken = new HashSet<string>(clicked, StringComparer.Ordinal);
                selected.RemoveAll(taken.Contains);
                selectedCities.RemoveAll(taken.Contains);
            }
            else
            {
                AddAll(clicked);
            }
        }

        SelectionWasChanged();
    }

    private void ExtendArea(Position here)
    {
        if (Lasso)
        {
            // A new lasso position only once the cursor moved 2 pixels: fewer positions, same shape.
            Position last = view.Viewport.ToScreen(area[area.Count - 1]);
            if (SegmentMath.Distance(last, view.Viewport.ToScreen(here)) >= ToolSettings.StrokeStepPixels)
            {
                area.Add(here);
            }
        }
        else
        {
            Position corner = area[0];
            area.Clear();
            area.AddRange(AreaSelection.Rectangle(corner, here));
        }
    }

    private void SelectArea()
    {
        if (view.Shapes == null)
        {
            return;
        }

        if (!pressedWithShift)
        {
            ClearAllLists();
        }

        List<string> inside = AreaSelection.ProvincesInside(view.Shapes, area);
        List<string> cities = AreaSelection.CitiesInside(editor.Features, area);
        AddAll(inside);
        AddAll(cities);
        int lines = AddLinesInside();
        SelectionWasChanged();
        StatusMessage?.Invoke(this, inside.Count + " province" + (inside.Count == 1 ? "" : "s") + ", " + cities.Count
            + " cit" + (cities.Count == 1 ? "y" : "ies") + " and " + lines + " line" + (lines == 1 ? "" : "s")
            + " in the area; selected: " + CountWords.Of(selected.Count, "province") + ", " + CountWords.Of(selectedCities.Count, "city") + ", "
            + CountWords.Of(selectedLines.Count, "lone line") + ", " + CountWords.Of(selectedRivers.Count, "river") + ".");
    }

    // Adds provinces and cities (a whole group can hold both): each ID goes
    // to its own list.
    private void AddAll(IEnumerable<string> ids)
    {
        // A set for the check: a rectangle over the whole map can hold thousands.
        HashSet<string> already = new HashSet<string>(selected, StringComparer.Ordinal);
        already.UnionWith(selectedCities);
        foreach (string id in ids)
        {
            if (!already.Add(id))
            {
                continue;
            }

            if (editor.Features.FindCity(id) != null)
            {
                selectedCities.Add(id);
            }
            else
            {
                selected.Add(id);
            }
        }
    }
}
