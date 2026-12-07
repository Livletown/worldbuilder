// IStatesAndCharactersCommand.cs
//
// WHAT: what a command looks like that changes the history (its dates and
// States attributes, subset 1.4) AND the characters (subset 1.9) in one
// step. Its one example so far: "Import characters and states"
// (ImportSharedPartsCommand.cs), which brings states, dates and characters
// from another map at once.
//
// WHY A FIFTH KIND OF COMMAND: a time command (ITimeCommand.cs) sees only
// the history and a character command (ICharacterCommand.cs) only the
// characters. An import needs both, and the user expects ONE undo step:
// Ctrl+Z takes the whole import back. Like the others, it runs only
// through MapEditor.Execute, so the rule "the map changes ONLY through
// commands" (CLAUDE.md, rule 6) still holds.

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A named change of the history and the characters together. Run it with
/// <see cref="MapEditor.Execute(IStatesAndCharactersCommand)"/>, never directly.
/// Example: <c>editor.Execute(new ImportSharedPartsCommand(shared, null))</c>.
/// </summary>
public interface IStatesAndCharactersCommand
{
    /// <summary>A short name for menus and messages, for example "Import characters and states".</summary>
    string Name { get; }

    /// <summary>Works out the change. Called only by MapEditor.</summary>
    /// <param name="history">The attributes with their history, as they are now.</param>
    /// <param name="characters">The characters, as they are now.</param>
    /// <returns>The new history and characters, or why nothing was changed.</returns>
    StatesAndCharactersEdit Apply(TimedAttributes history, CharacterBook characters);
}

/// <summary>What such a command gives back: a new history and book of characters, or a refusal.</summary>
public sealed class StatesAndCharactersEdit
{
    private StatesAndCharactersEdit(TimedAttributes? history, CharacterBook? characters, string? refusal)
    {
        History = history;
        Characters = characters;
        RefusalReason = refusal;
    }

    /// <summary>The new history, or null when refused.</summary>
    public TimedAttributes? History { get; }

    /// <summary>The new characters, or null when refused.</summary>
    public CharacterBook? Characters { get; }

    /// <summary>Why nothing was changed, in plain words, or null when done.</summary>
    public string? RefusalReason { get; }

    /// <summary>The command worked out a new history and characters.</summary>
    /// <param name="history">The new history.</param>
    /// <param name="characters">The new characters.</param>
    /// <returns>The result.</returns>
    public static StatesAndCharactersEdit Done(TimedAttributes history, CharacterBook characters)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(characters);
        return new StatesAndCharactersEdit(history, characters, null);
    }

    /// <summary>The command refuses: nothing changes.</summary>
    /// <param name="reason">Why, in plain words.</param>
    /// <returns>The result.</returns>
    public static StatesAndCharactersEdit Refused(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return new StatesAndCharactersEdit(null, null, reason);
    }
}
