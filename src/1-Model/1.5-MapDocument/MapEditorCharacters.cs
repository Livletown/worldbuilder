// MapEditorCharacters.cs
//
// WHAT: another part of the MapEditor class ("partial class": one class
// written in several files): the characters and marriages of the map
// (format 1.13, subset 1.9), changed only through character commands
// (ICharacterCommand.cs).
//
// WHY UNDO IS SIMPLE HERE: a book of characters is never changed in place
// (CharacterBook.cs); every command gives a new one. The undo step keeps
// the book before and after (HistoryEntry.CharactersBefore/After), and undo
// or redo puts one of them back. Steps that do not touch characters leave
// both null, so older kinds of step did not have to change.
//
// Character dates are numbers, not history dates (spec 1.2), so the date
// shown does not change what a command writes: a character is the same at
// every date.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Characters of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the characters or marriages changed (command, undo, redo).</summary>
    public event EventHandler? CharactersChanged;

    /// <summary>The characters and marriages. Read them; change them only with character commands.</summary>
    public CharacterBook Characters { get; private set; } = CharacterBook.Empty;

    /// <summary>
    /// Runs a character command, records it as one undo step and raises
    /// Changed and CharactersChanged. A refused command changes nothing.
    /// </summary>
    /// <param name="command">The command, for example an <see cref="AddCharacterCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(ICharacterCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        CharacterEdit edit = command.Apply(Characters);
        if (edit.Book == null)
        {
            return CommandResult.Refused(command.Name, edit.RefusalReason ?? "Refused.");
        }

        if (ReferenceEquals(edit.Book, Characters))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // A step with no shape, value or feature change: only the characters.
        ElementStates noElements = EmptyStates();
        CharacterBook before = Characters;
        History.AddNew(new HistoryEntry(command.Name, noElements, noElements, new List<BorderRecipe>(), null, Timed, Timed, Features, Features)
        {
            CharactersBefore = before,
            CharactersAfter = edit.Book,
        });
        Characters = edit.Book;
        ChangeCount++;
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        Changed?.Invoke(this, noShapeChanges);
        CharactersChanged?.Invoke(this, EventArgs.Empty);
        return CommandResult.Done(command.Name, noShapeChanges);
    }

    // Undo and redo of a step that changed the characters (the change itself
    // was already counted and announced by PutBackAndTell).
    private void PutCharacters(CharacterBook book)
    {
        Characters = book;
        CharactersChanged?.Invoke(this, EventArgs.Empty);
    }
}
