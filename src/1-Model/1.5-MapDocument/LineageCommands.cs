// LineageCommands.cs
//
// WHAT: the commands that add, change and remove lineages (dynasties and
// houses, format 1.14, subset 1.9), each ONE undo step:
//   - AddLineageCommand: a new lineage (a founder, a branch, or a house of
//     two lineages, depending on the older lineages set on it);
//   - ChangeLineageCommand: any field of one lineage (name, label, colour,
//     founded, older lineages, rule, notes);
//   - RemoveLineageCommand: removes a lineage; its members belong to none
//     any more and its branches forget it (CharacterBook.WithoutLineage);
//   - FoundLineageCommand: "found a new lineage from these two" (spec 1.4):
//     a new lineage whose older lineages are set, and the chosen
//     characters moved into it, together;
//   - JoinLineageCommand: a character joins a lineage, and their descendants
//     with them (DynastyFollowers in subset 1.9 says which).
// A character leaves their lineage with ChangeCharacterCommand.
// Every refusal says why in plain words, from LineageRules.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one lineage. Example: <c>new AddLineageCommand(new Lineage(StableIds.NewLineageId(), "Capet", colour))</c>.</summary>
public sealed class AddLineageCommand : ICharacterCommand
{
    private readonly Lineage lineage;

    /// <summary>Creates the command.</summary>
    /// <param name="lineage">The new lineage (a new ID; its older lineages, if any, must exist).</param>
    public AddLineageCommand(Lineage lineage)
    {
        ArgumentNullException.ThrowIfNull(lineage);
        this.lineage = lineage;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add dynasty"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindLineage(lineage.Id) != null)
        {
            return CharacterEdit.Refused("A dynasty with this ID already exists.");
        }

        return CharacterEdit.Try(() => book.WithLineage(lineage));
    }
}

/// <summary>Changes one lineage. Example: <c>new ChangeLineageCommand(capet with { Name = "Capet" })</c>.</summary>
public sealed class ChangeLineageCommand : ICharacterCommand
{
    private readonly Lineage lineage;

    /// <summary>Creates the command.</summary>
    /// <param name="lineage">The lineage as it should be (same ID as an existing one).</param>
    /// <param name="name">The step's name, "Change lineage" unless given (for example "Set older lineage").</param>
    public ChangeLineageCommand(Lineage lineage, string name = "Change dynasty")
    {
        ArgumentNullException.ThrowIfNull(lineage);
        ArgumentNullException.ThrowIfNull(name);
        this.lineage = lineage;
        Name = name;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        Lineage? old = book.FindLineage(lineage.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This dynasty no longer exists.");
        }

        if (old == lineage)
        {
            return CharacterEdit.Done(book);  // a record compares every field; the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithLineageChanged(lineage));
    }
}

/// <summary>Removes one lineage (see the file header). Example: <c>new RemoveLineageCommand("ln-1")</c>.</summary>
public sealed class RemoveLineageCommand : ICharacterCommand
{
    private readonly string lineageId;

    /// <summary>Creates the command.</summary>
    /// <param name="lineageId">The lineage's ID.</param>
    public RemoveLineageCommand(string lineageId)
    {
        ArgumentException.ThrowIfNullOrEmpty(lineageId);
        this.lineageId = lineageId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove dynasty"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindLineage(lineageId) == null)
        {
            return CharacterEdit.Refused("This dynasty no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithoutLineage(lineageId));
    }
}

/// <summary>
/// "Found a new lineage from these two" (see the file header).
/// Example: <c>new FoundLineageCommand(new Lineage(id, "Valois-Anjou", colour) { FirstParentId = "ln-1", SecondParentId = "ln-2" }, new[] { "ch-7" })</c>.
/// </summary>
public sealed class FoundLineageCommand : ICharacterCommand
{
    private readonly Lineage lineage;
    private readonly List<string> memberIds;

    /// <summary>Creates the command.</summary>
    /// <param name="lineage">The new lineage, with its older lineages set (a new ID).</param>
    /// <param name="memberIds">The characters who move into it (the list is copied; may be empty).</param>
    public FoundLineageCommand(Lineage lineage, IEnumerable<string> memberIds)
    {
        ArgumentNullException.ThrowIfNull(lineage);
        ArgumentNullException.ThrowIfNull(memberIds);
        this.lineage = lineage;
        this.memberIds = new List<string>(memberIds);
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Found dynasty"; }
    }

    /// <summary>The new lineage's ID (to show it once founded).</summary>
    public string NewLineageId
    {
        get { return lineage.Id; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindLineage(lineage.Id) != null)
        {
            return CharacterEdit.Refused("A dynasty with this ID already exists.");
        }

        return CharacterEdit.Try(() => book.WithFounded(lineage, memberIds));
    }
}

/// <summary>One or several characters join a lineage, with their descendants. Example: <c>new JoinLineageCommand("ch-7", "ln-1", DescendantsChoice.Follow)</c>.</summary>
public sealed class JoinLineageCommand : ICharacterCommand
{
    private readonly List<string> characterIds;
    private readonly string lineageId;
    private readonly DescendantsChoice descendants;

    /// <summary>Creates the command.</summary>
    /// <param name="characterId">The character who joins.</param>
    /// <param name="lineageId">The lineage joined.</param>
    /// <param name="descendants">Which of their descendants follow.</param>
    /// <param name="name">The step's name, "Join dynasty" unless given.</param>
    public JoinLineageCommand(string characterId, string lineageId, DescendantsChoice descendants, string name = "Join dynasty")
        : this(new[] { characterId }, lineageId, descendants, name)
    {
    }

    /// <summary>Creates the command for several characters: one step for all.</summary>
    /// <param name="characterIds">The characters who join.</param>
    /// <param name="lineageId">The lineage joined.</param>
    /// <param name="descendants">Which of their descendants follow.</param>
    /// <param name="name">The step's name, "Join dynasty" unless given.</param>
    public JoinLineageCommand(IEnumerable<string> characterIds, string lineageId, DescendantsChoice descendants, string name = "Join dynasty")
    {
        ArgumentNullException.ThrowIfNull(characterIds);
        ArgumentException.ThrowIfNullOrEmpty(lineageId);
        ArgumentNullException.ThrowIfNull(name);
        this.characterIds = new List<string>(characterIds);
        this.characterIds.ForEach(id => ArgumentException.ThrowIfNullOrEmpty(id, nameof(characterIds)));
        this.lineageId = lineageId;
        this.descendants = descendants;
        Name = name;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (characterIds.Exists(id => book.Find(id) == null))
        {
            return CharacterEdit.Refused("This character no longer exists.");
        }

        if (book.FindLineage(lineageId) == null)
        {
            return CharacterEdit.Refused("This dynasty no longer exists.");
        }

        HashSet<string> unique = new HashSet<string>();
        foreach (string characterId in characterIds)
        {
            unique.UnionWith(DynastyFollowers.Of(book, characterId, lineageId, descendants));
        }

        List<string> members = new List<string>(unique);
        if (members.TrueForAll(id => book.Find(id)!.LineageId == lineageId))
        {
            return CharacterEdit.Done(book);  // the same book: the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithMembers(lineageId, members));
    }
}
