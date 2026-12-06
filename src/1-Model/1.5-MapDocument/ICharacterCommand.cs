// ICharacterCommand.cs
//
// WHAT: what every character command looks like (format 1.13): a name,
// and one method that takes the current book of characters (subset 1.9)
// and gives the new one.
//
// WHY A FOURTH KIND OF COMMAND: characters touch neither shapes, values
// nor rivers. Like attribute commands (IAttributeCommand.cs), a character
// command returns a new, never-changed book; MapEditor keeps the book
// before and after in the undo step, and undo puts the old one back. The
// rule "the map changes ONLY through commands" (CLAUDE.md, rule 6) holds.

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A named change of the characters. Run it with <see cref="MapEditor.Execute(ICharacterCommand)"/>, never directly.
/// Example: <c>editor.Execute(new AddCharacterCommand(new Character(StableIds.NewCharacterId(), "Robert")))</c>.
/// </summary>
public interface ICharacterCommand
{
    /// <summary>A short name for menus and messages, for example "Add character".</summary>
    string Name { get; }

    /// <summary>Works out the change. Called only by MapEditor.</summary>
    /// <param name="book">The characters and marriages as they are now.</param>
    /// <returns>The new book, or why nothing was changed.</returns>
    CharacterEdit Apply(CharacterBook book);
}

/// <summary>What a character command gives back: a new book, or a refusal.</summary>
public sealed class CharacterEdit
{
    private CharacterEdit(CharacterBook? book, string? refusal)
    {
        Book = book;
        RefusalReason = refusal;
    }

    /// <summary>The new book, or null when refused.</summary>
    public CharacterBook? Book { get; }

    /// <summary>Why nothing was changed, in plain words, or null when done.</summary>
    public string? RefusalReason { get; }

    /// <summary>The command worked out a new book.</summary>
    /// <param name="book">The new book.</param>
    /// <returns>The result.</returns>
    public static CharacterEdit Done(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return new CharacterEdit(book, null);
    }

    /// <summary>The command refuses: nothing changes.</summary>
    /// <param name="reason">Why, in plain words.</param>
    /// <returns>The result.</returns>
    public static CharacterEdit Refused(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return new CharacterEdit(null, reason);
    }

    /// <summary>
    /// Runs a change of the book that may break a rule (CharacterRules), and
    /// turns a broken rule into a refusal with the rule's own sentence.
    /// Example: <c>CharacterEdit.Try(() => book.WithAdded(character))</c>.
    /// </summary>
    /// <param name="change">The change; it throws ArgumentException when a rule is broken.</param>
    /// <returns>Done with the new book, or Refused with the reason.</returns>
    public static CharacterEdit Try(Func<CharacterBook> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        try
        {
            return Done(change());
        }
        catch (ArgumentException broken)
        {
            return Refused(broken.Message);
        }
    }
}
