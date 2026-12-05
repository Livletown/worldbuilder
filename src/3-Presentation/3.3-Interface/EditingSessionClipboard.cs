// EditingSessionClipboard.cs (subset 3.3 Interface)
//
// WHAT: the part of EditingSession ("partial class") behind the selection
// shortcuts of step 10c:
//   - Ctrl+A: select every province;
//   - Ctrl+C: copy the selected provinces (their outlines, names and,
//     at paste time, their values);
//   - Ctrl+X: copy, then delete them (one undo step for the delete);
//   - Ctrl+V: paste the copies, centred on the cursor (or beside where
//     they were copied when the cursor is not over the map); the pasted
//     provinces become the selection, so they can be dragged at once.
//     Like a move, a paste fills only EMPTY space (sea, blank map, a hole
//     left by Ctrl+X): pasted over other provinces, it is refused;
//   - Delete: delete the selected provinces (their area becomes empty).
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

    /// <summary>Selects every province (Ctrl+A).</summary>
    public void SelectAll()
    {
        Selection.SelectAll();
        StatusMessage?.Invoke(this, Selection.Selected.Count.ToString("N0") + " provinces and "
            + Selection.SelectedCities.Count.ToString("N0") + " cities selected.");
    }

    /// <summary>Copies the selected provinces (Ctrl+C).</summary>
    /// <returns>How many were copied.</returns>
    public int CopySelected()
    {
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
            CopiedProvince? copy = CopiedProvince.From(Editor.Map, provinceId);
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
        if (skipped > 0)
        {
            message += " " + skipped + " with a hole (a lake or a province inside) cannot be copied yet.";
        }

        StatusMessage?.Invoke(this, message);
        return copied.Count;
    }

    /// <summary>Copies, then deletes the selected provinces (Ctrl+X).</summary>
    public void CutSelected()
    {
        if (CopySelected() == 0)
        {
            return;
        }

        // Only what was really copied is deleted: a province with a hole
        // cannot be copied yet, so it stays (and stays selected).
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

    /// <summary>Deletes the selected provinces, as one undo step (Delete key).</summary>
    /// <returns>What happened, or null when nothing was selected.</returns>
    public CommandResult? DeleteSelected()
    {
        if (Selection.Selected.Count == 0)
        {
            StatusMessage?.Invoke(this, "Nothing to delete: select provinces first.");
            return null;
        }

        CommandResult result = RunSafely(() => new DeleteProvincesCommand(Selection.Selected), "Delete provinces");
        StatusMessage?.Invoke(this, result.WasDone ? result.CommandName + ": done (Ctrl+Z brings them back)." : "Not deleted: " + result.RefusalReason);
        return result;
    }

    /// <summary>Pastes the copied provinces, centred on the cursor (Ctrl+V).</summary>
    /// <param name="centreAt">Where to centre them, in map units; null for the cursor (or, when the cursor
    /// is not over the map, a little beside where they were copied).</param>
    /// <returns>What happened, or null when nothing was copied.</returns>
    public CommandResult? Paste(Position? centreAt = null)
    {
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
}
