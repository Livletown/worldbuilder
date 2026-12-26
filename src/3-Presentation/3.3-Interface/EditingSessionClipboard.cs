// EditingSessionClipboard.cs (subset 3.3 Interface)
//
// WHAT: the part of EditingSession ("partial class") behind the selection
// shortcuts of step 10c:
//   - Ctrl+A: select every province, city, lone line and river;
//   - Ctrl+C: copy the selected provinces (their outlines, names and,
//     at paste time, their values);
//   - Ctrl+X: copy, then delete them (one undo step for the delete);
//   - Ctrl+V: paste the copies, centred on the cursor (or beside where
//     they were copied when the cursor is not over the map); the pasted
//     provinces become the selection, so they can be dragged at once.
//     Like a move, a paste fills only EMPTY space (sea, blank map, a hole
//     left by Ctrl+X): pasted over other provinces, it is refused;
//   - with the Cartography tool, the same shortcuts act on its drawings only
//     (CartographyToolClipboard.cs);
//   - Delete: delete everything selected: provinces (their area becomes
//     empty), cities, lone lines and rivers, in one undo step.
//
// WHY INSIDE THE APP, NOT THE SYSTEM CLIPBOARD: a province only means
// something in a map; keeping copies here is simpler and cannot leak map
// data into other programs. Each open map has its own session, so the
// copies are dropped when another map is opened (their values belong to
// the map they were copied from).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Copy, cut, paste, delete and select all (see the file header).</summary>
public sealed partial class EditingSession
{
    // How far (in screen pixels) a paste lands from the copied place when
    // the cursor is not over the map.
    private const double PasteShiftPixels = 30;

    private readonly List<CopiedProvince> copied = new List<CopiedProvince>();

    /// <summary>How many provinces are copied, ready to paste.</summary>
    public int CopiedCount
    {
        get { return copied.Count; }
    }

    /// <summary>Selects every province, city, lone line and river (Ctrl+A).</summary>
    public void SelectAll()
    {
        if (CurrentTool == ToolChoice.Cartography)
        {
            Cartographer.SelectAll();
            return;
        }

        Selection.SelectAll();
        StatusMessage?.Invoke(this, CountWords.Of(Selection.Selected.Count, "province") + ", "
            + CountWords.Of(Selection.SelectedCities.Count, "city") + ", "
            + CountWords.Of(Selection.SelectedLoneLines.Count, "lone line") + " and "
            + CountWords.Of(Selection.SelectedRivers.Count, "river") + " selected.");
    }

    /// <summary>Copies the selected provinces (Ctrl+C).</summary>
    /// <returns>How many were copied; 0 with the Cartography tool, whose drawings are copied instead.</returns>
    public int CopySelected()
    {
        if (CurrentTool == ToolChoice.Cartography)
        {
            Cartographer.KeepSelected();
            return 0;
        }

        if (Selection.Selected.Count == 0)
        {
            // Ctrl+C pressed by mistake must not lose what was copied before.
            StatusMessage?.Invoke(this, "Nothing copied: select provinces first.");
            return 0;
        }

        copied.Clear();
        int skipped = 0;
        foreach (string provinceId in Selection.Selected)
        {
            CopiedProvince? copy = CopiedProvince.From(Editor.Map, provinceId, Editor.FindRecipe);
            if (copy == null)
            {
                skipped++;
            }
            else
            {
                copied.Add(copy);
            }
        }

        string message = copied.Count == 0
            ? "Nothing copied: select provinces first."
            : copied.Count + " province" + (copied.Count == 1 ? "" : "s") + " copied.";
        if (skipped > 0 && copied.Count > 0)
        {
            message += " " + skipped + " no longer existed.";
        }

        StatusMessage?.Invoke(this, message);
        return copied.Count;
    }

    /// <summary>Copies, then deletes the selected provinces (Ctrl+X).</summary>
    public void CutSelected()
    {
        if (CurrentTool == ToolChoice.Cartography)
        {
            Cartographer.CutSelected();
            return;
        }

        if (CopySelected() == 0)
        {
            return;
        }

        // Only what was really copied is deleted (a province that no longer
        // exists cannot be copied).
        List<string> copiedIds = new List<string>();
        foreach (CopiedProvince copy in copied)
        {
            copiedIds.Add(copy.SourceId);
        }

        CommandResult result = RunSafely(() => new DeleteProvincesCommand(copiedIds), "Cut provinces");
        StatusMessage?.Invoke(this, result.WasDone
            ? copiedIds.Count + " province" + (copiedIds.Count == 1 ? "" : "s") + " cut: Ctrl+V pastes them where the cursor is."
            : "Not cut: " + result.RefusalReason);
    }

    /// <summary>
    /// Deletes everything selected (Delete key), as one undo step:
    /// provinces, cities, lone lines and rivers (DeleteSelectionCommand, 1.5).
    /// </summary>
    /// <param name="provincesOnly">True (Scale and rotate tool): only the selected provinces, which that tool shows.</param>
    /// <returns>What happened, or null when nothing was selected.</returns>
    public CommandResult? DeleteSelected(bool provincesOnly = false)
    {
        bool others = Selection.SelectedCities.Count + Selection.SelectedLoneLines.Count + Selection.SelectedRivers.Count > 0;
        if (Selection.Selected.Count == 0 && (provincesOnly || !others))
        {
            StatusMessage?.Invoke(this, "Nothing to delete: select provinces, cities, lone lines or rivers first.");
            return null;
        }

        // Provinces only: the older, more precise name stays in the History.
        if (provincesOnly || !others)
        {
            CommandResult provinces = RunSafely(() => new DeleteProvincesCommand(Selection.Selected), "Delete provinces");
            StatusMessage?.Invoke(this, provinces.WasDone ? provinces.CommandName + ": done (Ctrl+Z brings them back)." : "Not deleted: " + provinces.RefusalReason);
            return provinces;
        }

        DeleteSelectionCommand command = new DeleteSelectionCommand(Selection.Selected, Selection.SelectedLoneLines,
            Selection.SelectedRivers, Selection.SelectedCities);
        CommandResult result = RunSafely(command);
        string message = result.WasDone ? result.CommandName + ": done (Ctrl+Z brings it all back)." : "Not deleted: " + result.RefusalReason;
        if (result.WasDone && command.KeptShape != null)
        {
            message += " " + command.KeptShape;
        }

        StatusMessage?.Invoke(this, message);
        return result;
    }

    /// <summary>Pastes the copied provinces, centred on the cursor (Ctrl+V).</summary>
    /// <param name="centreAt">Where to centre them, in map units; null for the cursor (or, when the cursor
    /// is not over the map, a little beside where they were copied).</param>
    /// <returns>What happened, or null when nothing was copied (or with the Cartography tool).</returns>
    public CommandResult? Paste(Position? centreAt = null)
    {
        if (CurrentTool == ToolChoice.Cartography)
        {
            Cartographer.Paste(centreAt ?? view.CursorOnMap);
            return null;
        }

        if (copied.Count == 0)
        {
            StatusMessage?.Invoke(this, "Nothing to paste: copy provinces first (Ctrl+C).");
            return null;
        }

        List<Position> all = new List<Position>();
        foreach (CopiedProvince copy in copied)
        {
            all.AddRange(copy.Outline);
        }

        BoundingBox box = BoundingBox.Around(all);
        Position middle = new Position((box.MinX + box.MaxX) / 2, (box.MinY + box.MaxY) / 2);
        double scale = view.Viewport.Scale;
        Position? cursor = centreAt ?? view.CursorOnMap;
        Position offset = cursor == null
            ? new Position(PasteShiftPixels / scale, PasteShiftPixels / scale)
            : new Position(cursor.Value.X - middle.X, cursor.Value.Y - middle.Y);
        PasteProvincesCommand? command = null;
        CommandResult result = RunSafely(() =>
        {
            double fit = Selection.FitToNeighbours ? ToolSettings.FitPixels / scale : 0;
            command = new PasteProvincesCommand(copied, offset, fit, ToolSettings.SnapPixels / scale);
            return command;
        }, "Paste provinces");
        if (result.WasDone && command != null)
        {
            Selection.SelectOnly(command.PastedIds);
        }

        StatusMessage?.Invoke(this, result.WasDone ? result.CommandName + ": done. Drag them to place them." : "Not pasted: " + result.RefusalReason);
        return result;
    }

    // Makes and runs a command; a hidden fault never closes the app (the
    // editor has already put the map back as it was).
    private CommandResult RunSafely(Func<IMapCommand> make, string name)
    {
        try
        {
            return Editor.Execute(make());
        }
        catch (Exception problem)
        {
            return CommandResult.Refused(name, "internal error: " + problem.Message);
        }
    }

    // The same for a feature command (rivers and cities, which may also
    // change shapes): MapEditor has two Execute methods, one per kind.
    private CommandResult RunSafely(IFeatureCommand command)
    {
        try
        {
            return Editor.Execute(command);
        }
        catch (Exception problem)
        {
            return CommandResult.Refused(command.Name, "internal error: " + problem.Message);
        }
    }
}
