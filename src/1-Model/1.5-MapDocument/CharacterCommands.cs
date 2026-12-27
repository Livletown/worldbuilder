// CharacterCommands.cs
//
// WHAT: the commands that add, change and remove characters (format 1.13):
//   - AddCharacterCommand: a new character (with parents already set, for
//     "Add child" in the Characters window);
//   - ChangeCharacterCommand: any of the fixed fields of one character
//     (name, sex, birth, death, parents, mark, lineage, notes) as ONE undo step;
//   - RemoveCharacterCommand: removes a character; their children lose
//     them as a parent and their marriages go (CharacterBook.WithRemoved);
//   - RemoveCharactersCommand: the same for several characters at once, as
//     ONE undo step, with the lineages to remove along with them.
// Every refusal says why in plain words (for example "would be their own
// ancestor"), from CharacterRules.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one character. Example: <c>new AddCharacterCommand(new Character(StableIds.NewCharacterId(), "Robert"))</c>.</summary>
public sealed class AddCharacterCommand : ICharacterCommand
{
    private readonly Character character;

    /// <summary>Creates the command.</summary>
    /// <param name="character">The new character (a new ID; parents, if any, must exist).</param>
    /// <param name="name">The step's name, "Add character" unless given (for example "Add child").</param>
    public AddCharacterCommand(Character character, string name = "Add character")
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(name);
        this.character = character;
        Name = name;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.Find(character.Id) != null)
        {
            return CharacterEdit.Refused("A character with this ID already exists.");
        }

        return CharacterEdit.Try(() => book.WithAdded(character));
    }
}

/// <summary>Changes one character's fixed fields. Example: <c>new ChangeCharacterCommand(robert with { Name = "Robert II" })</c>.</summary>
public sealed class ChangeCharacterCommand : ICharacterCommand
{
    private readonly Character character;

    /// <summary>Creates the command.</summary>
    /// <param name="character">The character as it should be (same ID as an existing one).</param>
    /// <param name="name">The step's name, "Change character" unless given (for example "Set father").</param>
    public ChangeCharacterCommand(Character character, string name = "Change character")
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(name);
        this.character = character;
        Name = name;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        Character? old = book.Find(character.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This character no longer exists.");
        }

        if (SameFields(old, character))
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithChanged(character));
    }

    // Records compare lists by reference, so the parents' lists are compared by content here.
    private static bool SameFields(Character a, Character b)
    {
        bool sameAdoptive = a.AdoptiveParentIds.Count == b.AdoptiveParentIds.Count;
        for (int i = 0; sameAdoptive && i < a.AdoptiveParentIds.Count; i++)
        {
            sameAdoptive = a.AdoptiveParentIds[i] == b.AdoptiveParentIds[i];
        }

        return sameAdoptive && a.Name == b.Name && a.Nickname == b.Nickname && a.Sex == b.Sex && a.Birth == b.Birth && a.Death == b.Death
            && a.FatherId == b.FatherId && a.MotherId == b.MotherId && a.OutOfWedlock == b.OutOfWedlock && a.Notes == b.Notes
            && a.LineageId == b.LineageId && a.PortraitFileName == b.PortraitFileName && TagList.Same(a.Tags, b.Tags);
    }
}

/// <summary>Removes one character and every link to them. Example: <c>new RemoveCharacterCommand("ch-1")</c>.</summary>
public sealed class RemoveCharacterCommand : ICharacterCommand
{
    private readonly string characterId;

    /// <summary>Creates the command.</summary>
    /// <param name="characterId">The character's ID.</param>
    public RemoveCharacterCommand(string characterId)
    {
        ArgumentException.ThrowIfNullOrEmpty(characterId);
        this.characterId = characterId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove character"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.Find(characterId) == null)
        {
            return CharacterEdit.Refused("This character no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithRemoved(characterId));
    }
}

/// <summary>
/// Removes several characters and every link to them, as one undo step.
/// Example: <c>new RemoveCharactersCommand(new[] { "ch-1", "ch-2" }, new[] { "ln-1" })</c>.
/// </summary>
public sealed class RemoveCharactersCommand : ICharacterCommand
{
    private readonly HashSet<string> characterIds;
    private readonly List<string> lineageIds;

    /// <summary>Creates the command.</summary>
    /// <param name="characterIds">The characters' IDs. Those already gone are passed over.</param>
    /// <param name="lineageIds">Lineages to remove in the same step (for example those left without members), or null for none.</param>
    public RemoveCharactersCommand(IEnumerable<string> characterIds, IEnumerable<string>? lineageIds = null)
    {
        ArgumentNullException.ThrowIfNull(characterIds);
        this.characterIds = new HashSet<string>(characterIds, StringComparer.Ordinal);
        this.lineageIds = new List<string>(lineageIds ?? Array.Empty<string>());
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove " + characterIds.Count + " characters"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return CharacterEdit.Try(() =>
        {
            CharacterBook changed = book.WithRemoved(characterIds);
            if (ReferenceEquals(changed, book))
            {
                throw new ArgumentException("These characters no longer exist.");  // Try turns it into a refusal
            }

            foreach (string lineageId in lineageIds)
            {
                changed = changed.WithoutLineage(lineageId);
            }

            return changed;
        });
    }
}
