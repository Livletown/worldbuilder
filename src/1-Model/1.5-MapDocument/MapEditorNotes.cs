// MapEditorNotes.cs
//
// WHAT: another part of the MapEditor class ("partial class"): the history
// texts (format 1.25, subset 1.12): one text per date, typed in the
// history panel under the map, changed only by note commands
// (INoteCommand.cs), each one undo step.
//
// WHY: the rules say the map changes only through commands (CLAUDE.md,
// rule 6); the texts are part of the map (saved in its file), so they too.
// A text belongs to a date's ID, not to the date shown, so changing the
// date shown never changes a text.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The history texts of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the history texts changed (command, undo, redo).</summary>
    public event EventHandler? NotesChanged;

    /// <summary>
    /// Raised at the very start of Undo and Redo, before anything changes:
    /// the history panel hands its typing to the map first, so an undo
    /// never throws away text that was typed but not yet handed over.
    /// </summary>
    public event EventHandler? UndoOrRedoStarting;

    /// <summary>True while Undo or Redo is running: no command may be recorded then (it would clear the redo list).</summary>
    public bool IsUndoingOrRedoing { get; private set; }

    /// <summary>The history texts. Read them; change them only with note commands.</summary>
    public HistoryNotes Notes { get; private set; } = HistoryNotes.Empty;

    /// <summary>
    /// Runs a note command, records it as one undo step and raises Changed
    /// and NotesChanged. A command that changes nothing is refused ("Nothing changed.").
    /// </summary>
    /// <param name="command">The command, for example a <see cref="SetHistoryNoteCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(INoteCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        HistoryNotes after = command.Apply(Notes);
        if (ReferenceEquals(after, Notes))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // A step with no shape, value or feature change: only the texts.
        ElementStates noElements = EmptyStates();
        History.AddNew(new HistoryEntry(command.Name, noElements, noElements, new List<BorderRecipe>(), null, Timed, Timed, Features, Features)
        {
            NotesBefore = Notes,
            NotesAfter = after,
        });
        Notes = after;
        ChangeCount++;
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        Changed?.Invoke(this, noShapeChanges);
        NotesChanged?.Invoke(this, EventArgs.Empty);
        return CommandResult.Done(command.Name, noShapeChanges);
    }

    // Called first by Undo and Redo: tells the listeners, then marks the
    // undo or redo as running (EndUndoOrRedo clears the mark).
    private void StartUndoOrRedo()
    {
        UndoOrRedoStarting?.Invoke(this, EventArgs.Empty);
        IsUndoingOrRedoing = true;
    }

    private void EndUndoOrRedo()
    {
        IsUndoingOrRedoing = false;
    }

    // Puts back the texts kept in an undo step (undo and redo); nothing
    // for a step that did not change them (null).
    private void PutBackNotes(HistoryNotes? notes)
    {
        if (notes == null)
        {
            return;
        }

        Notes = notes;
        NotesChanged?.Invoke(this, EventArgs.Empty);
    }
}
