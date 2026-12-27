// ChangeHoldingsCommand.cs
//
// WHAT: changes the numbers of SEVERAL holdings of one function in one
// undo step. The Functions window (subset 3.3) uses it for
// "Generate all" (HoldingDates.cs, subset 1.10): dating 100 kings at once
// must be undone with one Ctrl+Z, not 100. It also uses it for the number of
// a ruler (Harold II), kept on each of their times in office.
//
// WHY A SEPARATE COMMAND: ChangeHoldingCommand (FunctionCommands.cs) checks
// the seats after each change; changing a chain of reigns one by one could
// be refused halfway (a new end overlaps the next start before that start
// is moved too). Here every change is made first, and the seats are
// checked once on the result, with the same rule (SeatProblem).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Changes several holdings of one function in one step (see the file header).
/// Example: <c>new ChangeHoldingsCommand(new[] { first with { End = 1050 }, second with { Start = 1050, End = 1071 } })</c>.
/// </summary>
public sealed class ChangeHoldingsCommand : ICharacterCommand
{
    private readonly List<Holding> holdings;

    /// <summary>Creates the command.</summary>
    /// <param name="holdings">The holdings as they should be (same IDs, people and function as existing ones). May be empty.</param>
    /// <param name="name">The step's name, as shown in the status line and by undo.</param>
    /// <exception cref="ArgumentException">When the holdings belong to different functions.</exception>
    public ChangeHoldingsCommand(IEnumerable<Holding> holdings, string name = "Generate holders' dates")
    {
        ArgumentNullException.ThrowIfNull(holdings);
        ArgumentException.ThrowIfNullOrEmpty(name);
        Name = name;
        this.holdings = new List<Holding>(holdings);
        foreach (Holding holding in this.holdings)
        {
            ArgumentNullException.ThrowIfNull(holding);
            if (holding.FunctionId != this.holdings[0].FunctionId)
            {
                throw new ArgumentException("All the holdings must belong to the same office.", nameof(holdings));
            }
        }
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (holdings.Count == 0)
        {
            return CharacterEdit.Done(book);
        }

        foreach (Holding holding in holdings)
        {
            Holding? old = book.FindHolding(holding.Id);
            if (old == null)
            {
                return CharacterEdit.Refused("A holder is no longer there.");
            }

            if (old.CharacterId != holding.CharacterId || old.FunctionId != holding.FunctionId)
            {
                return CharacterEdit.Refused("A holder keeps their person and office: remove them and add another.");
            }
        }

        return CharacterEdit.Try(() =>
        {
            CharacterBook after = book;
            foreach (Holding holding in holdings)
            {
                after = after.WithHoldingChanged(holding);
            }

            return SeatProblem.Checked(book, after, holdings[0].FunctionId);
        });
    }
}
