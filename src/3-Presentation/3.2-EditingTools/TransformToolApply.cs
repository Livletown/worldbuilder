// TransformToolApply.cs
//
// WHAT: the part of the Scale and rotate tool ("partial class") that
// changes the map: a resize, stretch or turn once a drag ends, and the two
// mirrors of the tool bar (0.43.0, the project owner's request "mirror a
// selection"): left-right and upside down, round the centre of the box
// round the selection. Each is ONE TransformProvincesCommand (subset 1.5),
// so one Ctrl+Z takes it back.
//
// WHY A SEPARATE FILE: TransformTool.cs reads as "what a press, a drag and
// a release do"; this file is "what reaches the map". Keeping both under
// the 300-line limit (CLAUDE.md rule 5).
//
// A mirror keeps the provinces' size, so styled borders are never
// generated again for it (ShapeTransform.ChangesSize is false): the
// mirrored border is the old one seen in a mirror, details included.
// Known limit (as in PlacedRecipes.cs): a style that puts land on one side
// of its route (fjords) has the land on the OTHER side once mirrored, so a
// later resize with "Regenerate styles" may cut its inlets into the sea
// side. "Give the Draw tool's style" (Edit shape tool) makes it right.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>What the Scale and rotate tool does to the map (see the file header).</summary>
public sealed partial class TransformTool
{
    /// <summary>Resizes and turns the selection round its box's centre, keeping proportions, as one undo step.</summary>
    /// <param name="factor">The resize factor, above 0.</param>
    /// <param name="degrees">The turn, in degrees.</param>
    /// <returns>What happened (also sent as a status message).</returns>
    public CommandResult Apply(double factor, double degrees)
    {
        return Apply(factor, factor, degrees);
    }

    /// <summary>
    /// Stretches (each direction on its own) and turns the selection round its box's centre, as one undo step.
    /// Example: <c>tool.Apply(2, 1, 0)</c> makes the selection twice as wide, as high as before.
    /// </summary>
    /// <param name="factorX">The factor across, not 0 (negative mirrors left-right).</param>
    /// <param name="factorY">The factor down, not 0 (negative mirrors upside down).</param>
    /// <param name="degrees">The turn, in degrees.</param>
    /// <returns>What happened (also sent as a status message).</returns>
    public CommandResult Apply(double factorX, double factorY, double degrees)
    {
        BoundingBox? box = SelectionBox();
        if (box == null)
        {
            return Report(CommandResult.Refused("Resize provinces", "Select provinces first."));
        }

        Position middle = new Position((box.Value.MinX + box.Value.MaxX) / 2, (box.Value.MinY + box.Value.MaxY) / 2);
        return Run("Resize provinces", () => new ShapeTransform(new Position(0, 0), middle, factorX, factorY, degrees));
    }

    /// <summary>
    /// Mirrors the selected provinces round the centre of their box, as one undo step
    /// (named "Mirror provinces"). Example: <c>tool.Mirror(true)</c> swaps left and right.
    /// </summary>
    /// <param name="leftRight">True: left and right swap. False: top and bottom swap.</param>
    /// <returns>What happened (also sent as a status message).</returns>
    public CommandResult Mirror(bool leftRight)
    {
        BoundingBox? box = SelectionBox();
        if (box == null)
        {
            return Report(CommandResult.Refused("Mirror provinces", "Select provinces first (Select tool)."));
        }

        Position middle = new Position((box.Value.MinX + box.Value.MaxX) / 2, (box.Value.MinY + box.Value.MaxY) / 2);
        return Run("Mirror provinces", () => ShapeTransform.Mirror(middle, leftRight));
    }

    // Runs the command for the selected provinces with the transform
    // "makeTransform" gives (made inside the try, so an unusable number
    // is reported, not thrown at the window). "what" names the action in
    // a refusal.
    private CommandResult Run(string what, Func<ShapeTransform> makeTransform)
    {
        List<string> group = new List<string>(selection.Selected);
        if (group.Count == 0)
        {
            return Report(CommandResult.Refused(what, "Select provinces first."));
        }

        CommandResult result;
        double zoom = view.Viewport.Scale;
        try
        {
            ShapeTransform transform = makeTransform();
            // The restyler is always given, so the recipes follow the
            // provinces even when styles are not regenerated this time.
            BorderRestyler restyler = BorderRestyler.For(editor);
            double fit = FitToNeighbours ? ToolSettings.FitPixels / zoom : 0;
            result = editor.Execute(new TransformProvincesCommand(group, transform, fit, ToolSettings.SnapPixels / zoom,
                restyler, RegenerateStyles));
        }
        catch (Exception problem)
        {
            // A hidden fault must not close the app: the editor has put the map back.
            result = CommandResult.Refused(what, "internal error: " + problem.Message);
        }

        return Report(result);
    }

    // Sends the result to the status line and gives it back.
    private CommandResult Report(CommandResult result)
    {
        StatusMessage?.Invoke(this, result.WasDone ? result.CommandName + ": done." : "Not done: " + result.RefusalReason);
        return result;
    }
}
