// FlagCommands.cs
//
// WHAT: the command that gives a state a FLAG from a number on (format
// 1.20, spec 2.6: "a state can have a new flag from a date on"), or takes
// one away, as ONE undo step: SetStateFlagCommand.
//
// WHY ONLY A FILE NAME: the picture itself is not part of the map's data
// (StateFlag.cs says why); the screen keeps the pictures' bytes for the
// session and the storage set writes them beside the map file. So undo
// only has to put the old name back: the picture's bytes are still known.
//
// WHY A "CHARACTER" COMMAND (ICharacterCommand): the flags live in the book
// of characters, next to the state values (CharacterBookFlags.cs says why).

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Sets (or clears) one state's flag from a number on.
/// Example: <c>new SetStateFlagCommand("st-runios", 1205, "flag-3f9a0c1d2e4b.svg")</c>.
/// </summary>
public sealed class SetStateFlagCommand : ICharacterCommand
{
    private readonly string stateId;
    private readonly double? from;
    private readonly string? fileName;

    /// <summary>Creates the command.</summary>
    /// <param name="stateId">The state's ID (a state of a States attribute).</param>
    /// <param name="from">The number from which the flag is used, or null for "from the start".</param>
    /// <param name="fileName">The picture's plain file name (StateFlag.NameFor), or null to remove the flag that starts at this number.</param>
    public SetStateFlagCommand(string stateId, double? from, string? fileName)
    {
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        this.stateId = stateId;
        this.from = from;
        this.fileName = fileName;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return fileName == null ? "Remove flag" : "Set flag"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (from != null && !double.IsFinite(from.Value))
        {
            return CharacterEdit.Refused("The start must be a number such as 1205 (or empty for \"from the start\").");
        }

        if (fileName != null && !StateFlag.IsFlagFileName(fileName))
        {
            return CharacterEdit.Refused("A flag must be an .svg, .png or .jpg picture.");
        }

        StateFlag? existing = null;
        foreach (StateFlag flag in book.Flags)
        {
            if (flag.Matches(stateId, from))
            {
                existing = flag;
            }
        }

        if (fileName == null && existing == null)
        {
            return CharacterEdit.Refused("This state has no flag with this start.");
        }

        if (fileName != null && existing != null && existing.FileName == fileName)
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithFlag(stateId, from, fileName));
    }
}
