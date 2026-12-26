// EditingSessionShape.cs (subset 3.3 Interface)
//
// WHAT: the part of EditingSession ("partial class") that starts the Edit
// shape tool (step 10e), the "Fit selected" button, and (0.17.2) "Give
// the Draw tool's style to the selected borders" (since 0.18.0 a button of
// the Edit shape tool, the project owner's wish, instead of an Edit menu
// item: it acts on the borders of the selected nodes, or on every border
// the tool shows).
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
using Worldbuilder.Presentation.Look;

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
    /// Mirrors the selected provinces round the centre of the box round
    /// them (0.43.0), as one undo step: the Mirror buttons of the Select
    /// and Scale and rotate tools.
    /// </summary>
    /// <param name="leftRight">True: left and right swap. False: top and bottom swap.</param>
    public void MirrorSelected(bool leftRight)
    {
        if (Selection.Selected.Count == 0)
        {
            StatusMessage?.Invoke(this, "Select provinces first (Select tool), then press Mirror.");
            return;
        }

        Transformer.Mirror(leftRight);
    }

    /// <summary>
    /// Gives the Draw tool's style and roughness to the borders the Edit
    /// shape tool points at (ShapeTool.BordersToRestyle: those of the
    /// selected nodes, or every border shown), as one undo step
    /// (RestyleBordersCommand, subset 1.5): each gets a new route from its
    /// present line, a new line in that style, and a recipe. This gives a
    /// style back to borders that lost it (the project owner's island).
    /// </summary>
    /// <returns>What happened, or null when nothing was done (the status line says why).</returns>
    public CommandResult? RestyleShapeBorders()
    {
        TerrainStyle? style = Pen.Style;
        List<string> borders = ShapeEditor.BordersToRestyle();
        if (borders.Count == 0)
        {
            StatusMessage?.Invoke(this, "Click a province or a lone line first, to show its borders.");
            return null;
        }

        if (style == null)
        {
            StatusMessage?.Invoke(this, "Pick the Draw tool and choose a line style first (not \"As drawn\"): the border takes that style.");
            return null;
        }

        double touch = FineSnap.From(ToolSettings.SnapPixels / view.Viewport.Scale);
        BorderStyleChoice choice = new BorderStyleChoice(style, Math.Clamp(Pen.Roughness, 0, 1), Random.Shared.Next());
        RestyleBordersCommand command = new RestyleBordersCommand(borders, choice, touch);
        CommandResult result = Editor.Execute(command);
        StatusMessage?.Invoke(this, result.WasDone
            ? result.CommandName + ": " + CountWords.Of(borders.Count, "border") + " in " + style.DisplayName
                + (command.KeptLines > 0 ? " (" + command.KeptLines + " kept their line: the style would touch itself there)" : "")
                + " (Ctrl+Z to undo)."
            : "Not done: " + result.RefusalReason);
        return result;
    }

    /// <summary>
    /// "Freeze routes" (after 0.18.0, the project owner's request): the
    /// styled borders get a route that is exactly their line now
    /// (FreezeRoutesCommand, subset 1.5). In the Edit shape tool, the borders
    /// "Give the Draw tool's style" would act on; elsewhere, every border of
    /// the selected provinces.
    /// </summary>
    /// <returns>What happened, or null when there was nothing to freeze (the status line says why).</returns>
    public CommandResult? FreezeRoutes()
    {
        List<string> borders = view.Tool == ShapeEditor ? ShapeEditor.BordersToRestyle() : BordersOfSelection();
        if (borders.Count == 0)
        {
            StatusMessage?.Invoke(this, "Select provinces first (or show borders in Reshape).");
            return null;
        }

        FreezeRoutesCommand command = new FreezeRoutesCommand(borders, Editor.FindRecipe);
        CommandResult result = Editor.Execute(command);
        StatusMessage?.Invoke(this, result.WasDone
            ? "Reset the sketch of " + CountWords.Of(command.FrozenCount, "border") + ": each sketch is now exactly its line (Ctrl+Z to undo)."
            : "Not done: " + result.RefusalReason);
        return result;
    }

    // Every border of the selected provinces, each once.
    private List<string> BordersOfSelection()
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
            ? "Reshape: click a province, a river or a lone line to show its nodes."
            : "Reshape: drag nodes or segments; double-click a segment (or Ctrl+Alt+click) adds a node; Insert halves the selected segments; Delete removes selected nodes.");
    }
}
