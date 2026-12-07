// RelationCommands.cs
//
// WHAT: the commands for the RELATIONS BETWEEN STATES (format 1.19, spec
// 2.5), each ONE undo step:
//   - AddRelationKindCommand, ChangeRelationKindCommand (name, colour),
//     RemoveRelationKindCommand (its relations and leagues go too, in the
//     same step, so Ctrl+Z brings all back);
//   - AddStateRelationCommand ("Runios and Westmarch: Alliance, 1200 to
//     1250"), ChangeStateRelationCommand (another kind or other numbers),
//     RemoveStateRelationCommand.
// The leagues' commands are in LeagueCommands.cs.
//
// WHY "CHARACTER" COMMANDS (ICharacterCommand): the relations live in the
// book of characters, next to the functions and values of states
// (CharacterBookRelations.cs says why), and that book's commands are these.
//
// WHAT THESE COMMANDS CANNOT CHECK: that the states exist (they see only
// the book of characters, not the States attributes). The States window
// checks it before running them; a stray relation would be kept and
// ignored, like relations kept from a file.

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one kind of relation. Example: <c>new AddRelationKindCommand(new RelationKind(StableIds.NewRelationKindId(), "Alliance", blue))</c>.</summary>
public sealed class AddRelationKindCommand : ICharacterCommand
{
    private readonly RelationKind kind;

    /// <summary>Creates the command.</summary>
    /// <param name="kind">The new kind (a new ID).</param>
    public AddRelationKindCommand(RelationKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        this.kind = kind;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add kind of relation"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindRelationKind(kind.Id) != null)
        {
            return CharacterEdit.Refused("A kind of relation with this ID already exists.");
        }

        return CharacterEdit.Try(() => book.WithRelationKind(kind));
    }
}

/// <summary>Changes one kind's name or colour. Example: <c>new ChangeRelationKindCommand(alliance with { Name = "Defensive pact" })</c>.</summary>
public sealed class ChangeRelationKindCommand : ICharacterCommand
{
    private readonly RelationKind kind;

    /// <summary>Creates the command.</summary>
    /// <param name="kind">The kind as it should be (the ID of an existing kind).</param>
    public ChangeRelationKindCommand(RelationKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        this.kind = kind;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Change kind of relation"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        RelationKind? old = book.FindRelationKind(kind.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This kind of relation no longer exists.");
        }

        if (old.Name == kind.Name && old.Colour == kind.Colour)
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithRelationKindChanged(kind));
    }
}

/// <summary>Removes one kind with all its relations and leagues. Example: <c>new RemoveRelationKindCommand("rk-1")</c>.</summary>
public sealed class RemoveRelationKindCommand : ICharacterCommand
{
    private readonly string kindId;

    /// <summary>Creates the command.</summary>
    /// <param name="kindId">The kind's ID.</param>
    public RemoveRelationKindCommand(string kindId)
    {
        ArgumentException.ThrowIfNullOrEmpty(kindId);
        this.kindId = kindId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove kind of relation"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindRelationKind(kindId) == null)
        {
            return CharacterEdit.Refused("This kind of relation no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithoutRelationKind(kindId));
    }
}

/// <summary>
/// Adds a relation between two states.
/// Example: <c>new AddStateRelationCommand(new StateRelation(StableIds.NewRelationId(), "rk-1", "st-a", "st-b") { Span = new DatedSpan(1200, null) })</c>.
/// </summary>
public sealed class AddStateRelationCommand : ICharacterCommand
{
    private readonly StateRelation relation;

    /// <summary>Creates the command.</summary>
    /// <param name="relation">The new relation (a new ID, a kind that exists, two different states).</param>
    public AddStateRelationCommand(StateRelation relation)
    {
        ArgumentNullException.ThrowIfNull(relation);
        this.relation = relation;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add relation"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        string? problem = ProblemOf(book, relation);
        if (problem != null)
        {
            return CharacterEdit.Refused(problem);
        }

        if (book.FindRelation(relation.Id) != null)
        {
            return CharacterEdit.Refused("A relation with this ID already exists.");
        }

        return CharacterEdit.Try(() => book.WithRelation(relation));
    }

    /// <summary>A plain sentence saying what is wrong with a relation, or null when it can go into the book.</summary>
    /// <param name="book">The book it goes into.</param>
    /// <param name="relation">The relation.</param>
    /// <returns>The problem, or null.</returns>
    internal static string? ProblemOf(CharacterBook book, StateRelation relation)
    {
        if (book.FindRelationKind(relation.KindId) == null)
        {
            return "This kind of relation no longer exists.";
        }

        if (relation.FirstStateId == relation.SecondStateId)
        {
            return "A state cannot have a relation with itself: pick another state.";
        }

        if (relation.Span.EndsBeforeItStarts)
        {
            return "The end (" + CharacterDate.NumberText(relation.Span.End!.Value) + ") comes before the start ("
                + CharacterDate.NumberText(relation.Span.Start!.Value) + ").";
        }

        return null;
    }
}

/// <summary>Changes a relation's kind or numbers (same ID). Example: <c>new ChangeStateRelationCommand(alliance with { Span = new DatedSpan(1200, 1250) })</c>.</summary>
public sealed class ChangeStateRelationCommand : ICharacterCommand
{
    private readonly StateRelation relation;

    /// <summary>Creates the command.</summary>
    /// <param name="relation">The relation as it should be (the ID of an existing relation).</param>
    public ChangeStateRelationCommand(StateRelation relation)
    {
        ArgumentNullException.ThrowIfNull(relation);
        this.relation = relation;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Change relation"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        StateRelation? old = book.FindRelation(relation.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This relation no longer exists.");
        }

        if (old.Equals(relation))
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        string? problem = AddStateRelationCommand.ProblemOf(book, relation);
        return problem != null ? CharacterEdit.Refused(problem) : CharacterEdit.Try(() => book.WithRelationChanged(relation));
    }
}

/// <summary>Removes a relation between two states. Example: <c>new RemoveStateRelationCommand("rl-1")</c>.</summary>
public sealed class RemoveStateRelationCommand : ICharacterCommand
{
    private readonly string relationId;

    /// <summary>Creates the command.</summary>
    /// <param name="relationId">The relation's ID.</param>
    public RemoveStateRelationCommand(string relationId)
    {
        ArgumentException.ThrowIfNullOrEmpty(relationId);
        this.relationId = relationId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove relation"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindRelation(relationId) == null)
        {
            return CharacterEdit.Refused("This relation no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithoutRelation(relationId));
    }
}
