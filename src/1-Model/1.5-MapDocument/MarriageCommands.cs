// MarriageCommands.cs
//
// WHAT: the commands that add, change and remove marriages (format 1.13):
// AddMarriageCommand, ChangeMarriageCommand (its dates) and
// RemoveMarriageCommand, each one undo step. A marriage is its own object
// (Marriage.cs in subset 1.9), so the two spouses always agree about it.

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one marriage. Example: <c>new AddMarriageCommand(new Marriage(StableIds.NewMarriageId(), "ch-1", "ch-2"))</c>.</summary>
public sealed class AddMarriageCommand : ICharacterCommand
{
    private readonly Marriage marriage;

    /// <summary>Creates the command.</summary>
    /// <param name="marriage">The new marriage (a new ID; both spouses must exist and differ).</param>
    public AddMarriageCommand(Marriage marriage)
    {
        ArgumentNullException.ThrowIfNull(marriage);
        this.marriage = marriage;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add marriage"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindMarriage(marriage.Id) != null)
        {
            return CharacterEdit.Refused("A marriage with this ID already exists.");
        }

        return CharacterEdit.Try(() => book.WithMarriage(marriage));
    }
}

/// <summary>Changes a marriage's dates. Example: <c>new ChangeMarriageCommand(marriage with { Divorced = new CharacterDate(1070, "") })</c>.</summary>
public sealed class ChangeMarriageCommand : ICharacterCommand
{
    private readonly Marriage marriage;

    /// <summary>Creates the command.</summary>
    /// <param name="marriage">The marriage as it should be (same ID and spouses as an existing one).</param>
    public ChangeMarriageCommand(Marriage marriage)
    {
        ArgumentNullException.ThrowIfNull(marriage);
        this.marriage = marriage;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Change marriage"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        Marriage? old = book.FindMarriage(marriage.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This marriage no longer exists.");
        }

        if (old == marriage)
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithMarriageChanged(marriage));
    }
}

/// <summary>Removes a marriage. Example: <c>new RemoveMarriageCommand("mg-1")</c>.</summary>
public sealed class RemoveMarriageCommand : ICharacterCommand
{
    private readonly string marriageId;

    /// <summary>Creates the command.</summary>
    /// <param name="marriageId">The marriage's ID.</param>
    public RemoveMarriageCommand(string marriageId)
    {
        ArgumentException.ThrowIfNullOrEmpty(marriageId);
        this.marriageId = marriageId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove marriage"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindMarriage(marriageId) == null)
        {
            return CharacterEdit.Refused("This marriage no longer exists.");
        }

        return CharacterEdit.Done(book.WithoutMarriage(marriageId));
    }
}
