// EditingSessionTinyProvinces.cs (subset 3.3 Interface)
//
// WHAT: another part of the EditingSession class ("partial class"): what the
// "Merge tiny provinces" window (TinyProvincesWindow.cs) does on the map:
// zoom to one province with some land round it, and merge the chosen ones
// (MergeTinyProvincesCommand, subset 1.5).
//
// WHY HERE: only the session holds the map view and the editor together.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Merging tiny provinces (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>
    /// Zooms to one province, with land round it: at least a quarter of the
    /// width of a typical province on each side, else a sliver would fill the
    /// view and nobody would know where it is.
    /// </summary>
    /// <param name="provinceId">The province; nothing happens when it no longer exists.</param>
    public void ShowProvince(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!Editor.Map.HasProvince(provinceId))
        {
            return;
        }

        BoundingBox box = BoundingBox.Around(Editor.Map.OutlinesOf(provinceId)[0]);
        double typicalWidth = Math.Sqrt(TinyProvinces.TypicalArea(Editor.Map));
        double margin = Math.Max(typicalWidth / 4, Math.Max(box.MaxX - box.MinX, box.MaxY - box.MinY) / 2);
        view.FitArea(box.Grow(margin));
    }

    /// <summary>Merges provinces with their neighbours, as one undo step, and says so in the status line.</summary>
    /// <param name="provinceIds">The provinces to merge away, at least one.</param>
    /// <returns>What happened, in words.</returns>
    public string MergeTinyProvinces(IReadOnlyList<string> provinceIds)
    {
        string message;
        try
        {
            MergeTinyProvincesCommand command = new MergeTinyProvincesCommand(provinceIds);
            CommandResult result = Editor.Execute(command);
            message = result.WasDone
                ? "Merged " + CountWords.Of(command.MergedCount, "province") + " into the neighbours."
                : "Not merged: " + result.RefusalReason;
            if (result.WasDone && command.AloneCount > 0)
            {
                message += " " + CountWords.Of(command.AloneCount, "province") + " stayed: no neighbour to join.";
            }
        }
        catch (Exception problem)
        {
            // A hidden fault in the geometry must never close the app; the
            // editor has already put the map back as it was.
            message = "Not merged: internal error: " + problem.Message;
        }

        StatusMessage?.Invoke(this, message);
        return message;
    }
}
