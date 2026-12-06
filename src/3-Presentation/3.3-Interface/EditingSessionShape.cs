// EditingSessionShape.cs (subset 3.3 Interface)
//
// WHAT: the part of EditingSession ("partial class") that starts the Edit
// shape tool (step 10e), the "Fit selected" button, and (0.17.2) "Give
// the Draw tool's style to the selected borders".
//
// WHY: when the Edit shape tool is picked, the provinces selected with the
// Select tool are the ones edited, as Inkscape's node tool edits the
// selected objects. A separate file keeps EditingSession.cs under the
// 300-line limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Edit shape tool's start and the Fit button (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>The Edit shape tool (step 10e).</summary>
    public ShapeTool ShapeEditor { get; }

    /// <summary>
    /// Fits each selected province to its neighbours, where it is (closes
    /// thin gaps and overlaps), as one undo step.
    /// </summary>
    public void FitSelected()
    {
        if (Selection.Selected.Count == 0)
        {
            StatusMessage?.Invoke(this, "Select a province first (Select tool), then press Fit selected.");
            return;
        }

        Selection.FitSelected();
    }

    /// <summary>
    /// Gives the Draw tool's style and roughness to every border of the
    /// selected provinces and to the selected lone lines, as one undo step
    /// (RestyleBordersCommand, subset 1.5): each gets a new route from its
    /// present line, a new line in that style, and a recipe. This gives a
    /// style back to borders that lost it (the project owner's island).
    /// </summary>
    /// <returns>What happened, or null when nothing was done (the status line says why).</returns>
    public CommandResult? RestyleSelected()
    {
        TerrainStyle? style = Pen.Style;
        List<string> borders = SelectedBorders();
        if (borders.Count == 0)
        {
            StatusMessage?.Invoke(this, "Select provinces or lone lines first (Select tool).");
            return null;
        }

        if (style == null)
        {
            StatusMessage?.Invoke(this, "Choose a style for the Draw tool first (not \"Exact\"): its style is the one given.");
            return null;
        }

        double touch = FineSnap.From(ToolSettings.SnapPixels / view.Viewport.Scale);
        BorderStyleChoice choice = new BorderStyleChoice(style, Math.Clamp(Pen.Roughness, 0, 1), Random.Shared.Next());
        RestyleBordersCommand command = new RestyleBordersCommand(borders, choice, touch);
        CommandResult result = Editor.Execute(command);
        StatusMessage?.Invoke(this, result.WasDone
            ? result.CommandName + ": " + borders.Count + " border(s) in " + style.DisplayName
                + (command.KeptLines > 0 ? " (" + command.KeptLines + " kept their line: the style would touch itself there)" : "")
                + " (Ctrl+Z to undo)."
            : "Not done: " + result.RefusalReason);
        return result;
    }

    // The borders of the selected provinces (each once), then the selected lone lines.
    private List<string> SelectedBorders()
    {
        List<string> borders = new List<string>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in Selection.Selected)
        {
            if (!Editor.Map.HasProvince(provinceId))
            {
                continue;
            }

            foreach (ProvinceRing ring in Editor.Map.GetProvince(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    if (seen.Add(step.BorderId))
                    {
                        borders.Add(step.BorderId);
                    }
                }
            }
        }

        foreach (string borderId in Selection.SelectedLoneLines)
        {
            if (Editor.Map.HasBorder(borderId) && seen.Add(borderId))
            {
                borders.Add(borderId);
            }
        }

        return borders;
    }

    // Puts the Edit shape tool in the view's hands, editing the selected
    // provinces (none: the user clicks one).
    private void StartShapeEditing()
    {
        view.Tool = ShapeEditor;
        ShapeEditor.Edit(Selection.Selected, Selection.SelectedLoneLines, Selection.SelectedRivers);
        int edited = ShapeEditor.EditedProvinces.Count + ShapeEditor.EditedLoneLines.Count + ShapeEditor.EditedRivers.Count;
        StatusMessage?.Invoke(this, edited == 0
            ? "Edit shape: click a province, a river or a lone line to show its nodes."
            : "Edit shape: drag nodes or segments; double-click a segment to add a node; Delete removes selected nodes.");
    }
}
