// MapEditorViewMode.cs
//
// WHAT: another part of the MapEditor class ("partial class"): view mode.
// A map in view mode can be looked at in every way (map modes, dates,
// selecting provinces, opening the characters, states, family tree,
// history text and timeline) but nothing in it can be changed until view
// mode is ticked off again. The setting is saved with the map (format
// 1.27), so a map saved in view mode opens in view mode on a friend's
// computer.
//
// WHY HERE, IN THE ONE DOOR: every change of a map goes through this class
// (CLAUDE.md, rule 6). So one check at the top of each Execute, SetLook,
// SetBackground(s), Undo and Redo is enough to make sure that no window,
// tool or shortcut can change a map in view mode, even one written later
// and forgotten in the screen's own locking (the screen also greys out
// its editing tools, but that is only for comfort, not the guarantee).
//
// WHY NOT A PASSWORD: the project owner asked for a mode anyone can untick
// ("not edit them, unless unticking view mode"). It protects a map from
// changes made by mistake, not from someone who wants to change it.
//
// WHY NOT AN UNDO STEP: like the look (MapEditorLook.cs), view mode says
// how the map is used, not what is on it. Ticking it on or off is still
// counted as a change, so the map has unsaved changes until it is saved.

using System;

namespace Worldbuilder.Model.MapDocument;

/// <summary>View mode of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>
    /// The reason every change is refused in view mode, shown in status lines.
    /// </summary>
    public const string ViewModeRefusal = "the map is read-only (untick File > Read-only map to change it).";

    /// <summary>Raised after view mode was ticked on or off.</summary>
    public event EventHandler? ViewModeChanged;

    /// <summary>
    /// Raised each time a change is refused because of view mode. Windows
    /// listen to it to show the map's real values again in place of what
    /// the user just tried to choose or type.
    /// </summary>
    public event EventHandler? EditRefused;

    /// <summary>True when the map is in view mode: it can be looked at but not changed (saved with the map).</summary>
    public bool ViewMode { get; private set; }

    /// <summary>
    /// Ticks view mode on or off (not an undo step: see the file header).
    /// Nothing happens when it is already so.
    /// Example: <c>editor.SetViewMode(true); editor.Execute(command).WasDone</c> is then false.
    /// </summary>
    /// <param name="viewMode">True for view mode, false to allow changes again.</param>
    public void SetViewMode(bool viewMode)
    {
        if (ViewMode == viewMode)
        {
            return;
        }

        ViewMode = viewMode;
        ChangeCount++;
        ViewModeChanged?.Invoke(this, EventArgs.Empty);
    }

    // The answer of every Execute while the map is in view mode: refused,
    // with the plain reason, and the EditRefused notice so that windows show
    // the true values again.
    private CommandResult RefusedInViewMode(string commandName)
    {
        EditRefused?.Invoke(this, EventArgs.Empty);
        return CommandResult.Refused(commandName, ViewModeRefusal);
    }

    // For the changes that answer nothing (look, background, undo, redo):
    // true when they must stop because of view mode (and the notice is sent).
    private bool StopsInViewMode()
    {
        if (!ViewMode)
        {
            return false;
        }

        EditRefused?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
