// SelectToolArea.cs
//
// WHAT: the part of the Select tool ("partial class": one class written in
// several files) that turns a click or a dragged area into a selection:
// a click selects the province (or its whole group) under it; a rectangle
// or lasso selects the provinces inside it (AreaSelection.cs).
//
// WHY A SEPARATE FILE: SelectTool.cs reads as "what a press, a drag and a
// release become"; the details of each are here and in SelectToolMove.cs,
// so every file stays under 300 lines.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Clicks and areas of the Select tool (see the file header).</summary>
public sealed partial class SelectTool
{
    // A click (no drag): the province under it, or its whole group, is
    // selected; with Shift it is added, or taken out if already selected.
    private void Click(string? under, bool extend)
    {
        if (!extend)
        {
            selected.Clear();
            selectedCities.Clear();
        }

        if (under != null)
        {
            // The clicked province first, so it is the one kept by a merge.
            List<string> clicked = new List<string> { under };
            if (GroupOf != null)
            {
                foreach (string member in GroupOf(under))
                {
                    if (member != under)
                    {
                        clicked.Add(member);
                    }
                }
            }

            if (extend && selected.Contains(under))
            {
                selected.RemoveAll(clicked.Contains);
                selectedCities.RemoveAll(clicked.Contains);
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
            selected.Clear();
            selectedCities.Clear();
        }

        List<string> inside = AreaSelection.ProvincesInside(view.Shapes, area);
        List<string> cities = CitiesInside();
        AddAll(inside);
        AddAll(cities);
        SelectionWasChanged();
        StatusMessage?.Invoke(this, inside.Count + " province" + (inside.Count == 1 ? "" : "s") + " and " + cities.Count
            + " cit" + (cities.Count == 1 ? "y" : "ies") + " in the area; " + selected.Count + " provinces and "
            + selectedCities.Count + " cities selected.");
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
