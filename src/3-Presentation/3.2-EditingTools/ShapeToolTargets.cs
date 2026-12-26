// ShapeToolTargets.cs
//
// WHAT: the part of the Edit shape tool ("partial class") that chooses WHAT
// is edited: provinces, lone lines (borders with no province on either
// side) and rivers. Picked with the Select tool before, or by clicking
// with this tool (Shift-click: edit it too). A click within 5 pixels of a
// river or a lone line picks it before the province under it.
//
// WHY: the project owner asked for "editing rivers and lone edges" (after
// 0.15.0). A separate file keeps ShapeTool.cs under the 300-line limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>What the Edit shape tool edits (see the file header).</summary>
public sealed partial class ShapeTool
{
    /// <summary>Starts editing some provinces (for example those chosen with the Select tool).</summary>
    /// <param name="ids">The provinces; may be empty.</param>
    public void Edit(IEnumerable<string> ids)
    {
        Edit(ids, Array.Empty<string>(), Array.Empty<string>());
    }

    /// <summary>Starts editing some provinces, lone lines and rivers (for example those chosen with the Select tool).</summary>
    /// <param name="ids">The provinces; may be empty.</param>
    /// <param name="loneLineIds">The lone lines (border IDs); may be empty.</param>
    /// <param name="rivers">The river IDs; may be empty.</param>
    public void Edit(IEnumerable<string> ids, IEnumerable<string> loneLineIds, IEnumerable<string> rivers)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(loneLineIds);
        ArgumentNullException.ThrowIfNull(rivers);
        provinceIds.Clear();
        lineIds.Clear();
        riverIds.Clear();
        foreach (string id in ids)
        {
            if (provinceIds.Count == MostProvinces)
            {
                StatusMessage?.Invoke(this, "Only the first " + MostProvinces + " selected provinces are edited (more would be too slow).");
                break;
            }

            provinceIds.Add(id);
        }

        AddUpTo(lineIds, loneLineIds);
        AddUpTo(riverIds, rivers);
        selected.Clear();
        Refresh();
    }

    // Adds IDs to a list, up to MostProvinces in it (same reason: speed).
    private static void AddUpTo(List<string> list, IEnumerable<string> ids)
    {
        foreach (string id in ids)
        {
            if (list.Count < MostProvinces && !list.Contains(id))
            {
                list.Add(id);
            }
        }
    }

    /// <summary>Adds a province to those being edited (Shift-click in the app).</summary>
    /// <param name="provinceId">The province.</param>
    public void AddProvince(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!provinceIds.Contains(provinceId) && provinceIds.Count < MostProvinces)
        {
            provinceIds.Add(provinceId);
            Refresh();
        }
    }

    private string DescribeProvinces()
    {
        if (lineIds.Count + riverIds.Count > 0)
        {
            int count = provinceIds.Count + lineIds.Count + riverIds.Count;
            return count == 1 ? (riverIds.Count == 1 ? "the river" : "the lone line") : count + " lines and provinces";
        }

        if (provinceIds.Count == 1)
        {
            string name = editor.Map.HasProvince(provinceIds[0]) ? editor.Map.GetProvince(provinceIds[0]).Name : "";
            return name.Length > 0 ? "\"" + name + "\"" : "the province";
        }

        return CountWords.Of(provinceIds.Count, "province");
    }

    // A click with no drag on the map, away from nodes and segments: start
    // editing the river or lone line there, else the province there (with
    // Shift: edit it too).
    private void ClickOnMap(Position screen)
    {
        Position where = view.Viewport.ToMap(screen);
        double reach = SelectTool.LinePickPixels / view.Viewport.Scale;
        string? riverId = FeaturePicker.NearestRiver(editor.Features, where, reach);
        string? lineId = riverId == null ? FeaturePicker.NearestLoneLine(editor.Map, where, reach) : null;
        if (riverId != null || lineId != null)
        {
            if (!pressExtends)
            {
                provinceIds.Clear();
                lineIds.Clear();
                riverIds.Clear();
            }

            AddUpTo(riverId != null ? riverIds : lineIds, new[] { (riverId ?? lineId)! });
            selected.Clear();
            Refresh();
            StatusMessage?.Invoke(this, "Editing " + DescribeProvinces() + ": drag nodes or segments; double-click a segment (or Ctrl+Alt+click) adds a node; Delete removes selected nodes.");
            return;
        }

        string? provinceId = editor.Map.FindProvinceAt(where);
        if (provinceId == null)
        {
            selected.Clear();
            return;
        }

        if (pressExtends)
        {
            AddProvince(provinceId);
        }
        else if (!provinceIds.Contains(provinceId) || lineIds.Count + riverIds.Count > 0)
        {
            provinceIds.Clear();
            lineIds.Clear();
            riverIds.Clear();
            provinceIds.Add(provinceId);
            selected.Clear();
            Refresh();
        }

        StatusMessage?.Invoke(this, "Editing " + DescribeProvinces() + ": drag nodes or segments; double-click a segment (or Ctrl+Alt+click) adds a node; Delete removes selected nodes.");
    }
}
