// MapEditorBackground.cs
//
// WHAT: the second half of the MapEditor class ("partial class": one class
// written in several files): the background image and the change counter.
//
// WHY THE BACKGROUND IS NOT AN UNDO STEP: the rules say the map changes
// only through commands (undoable actions). The background image is a
// tracing aid, not part of the map's shapes, like the "Map colours" slider;
// undoing it would also mean keeping every replaced picture in memory.
// It still goes through this class, so that the change is counted (the map
// then has unsaved changes) and every other part of the app sees it.
//
// WHY A CHANGE COUNTER: "are there unsaved changes?" and "has the map
// changed since the last autosave?" are both answered by remembering the
// counter's value at that moment and comparing later. Undo also counts as a
// change: after an undo the map differs from what was last saved (it could
// in rare cases be equal again; saving once more is then harmless).

using System;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Background image and change counter of a map open for editing.</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the background image changed (set or removed).</summary>
    public event EventHandler? BackgroundChanged;

    /// <summary>
    /// Goes up by one after every change: command, undo, redo, background.
    /// Example: remember <c>editor.ChangeCount</c> when saving; a different value later means unsaved changes.
    /// </summary>
    public long ChangeCount { get; private set; }

    /// <summary>The background image's name and place, or null for none.</summary>
    public BackgroundImage? Background { get; private set; }

    /// <summary>Sets or removes the background image (not an undo step: see the file header).</summary>
    /// <param name="background">The new background, or null to remove it.</param>
    public void SetBackground(BackgroundImage? background)
    {
        if (Equals(Background, background))
        {
            return;
        }

        Background = background;
        ChangeCount++;
        BackgroundChanged?.Invoke(this, EventArgs.Empty);
    }
}
