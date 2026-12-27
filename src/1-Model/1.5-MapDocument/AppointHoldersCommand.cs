// AppointHoldersCommand.cs
//
// WHAT: gives an office one or several new holders at once, with the new people
// made up for it ("Next holder", NextHolder.cs in subset 1.10), or several people chosen in a list ("Add holders").
//
// WHY A COMMAND OF ITS OWN: a person made up and the office they get are one
// wish, so one Ctrl+Z must take both back; the same for twenty kings appointed
// with one click.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds new people and gives an office to holders, in one step (see the file header).
/// Example: <c>new AppointHoldersCommand(new[] { heir }, new[] { new Holding("hd-9", heir.Id, "fn-king") { Start = 1050 } })</c>.
/// </summary>
public sealed class AppointHoldersCommand : ICharacterCommand
{
    private readonly List<Character> people;
    private readonly List<Holding> holdings;
    private readonly string? name;

    /// <summary>Creates the command.</summary>
    /// <param name="people">The new people (the list is copied); may be empty.</param>
    /// <param name="holdings">The new holdings, all of the same office (the list is copied).</param>
    /// <param name="name">The step's name, or null for "Next holder(s)".</param>
    /// <exception cref="ArgumentException">When the holdings belong to different offices.</exception>
    public AppointHoldersCommand(IEnumerable<Character> people, IEnumerable<Holding> holdings, string? name = null)
    {
        this.name = name;
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(holdings);
        this.people = new List<Character>(people);
        this.holdings = new List<Holding>(holdings);
        if (this.holdings.Exists(holding => holding.FunctionId != this.holdings[0].FunctionId))
        {
            throw new ArgumentException("All the holdings must belong to the same office.", nameof(holdings));
        }
    }

    /// <inheritdoc />
    public string Name
    {
        get { return name ?? (holdings.Count == 1 ? "Next holder" : "Next holders"); }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (holdings.Count == 0)
        {
            return CharacterEdit.Refused("There is nobody to appoint.");
        }

        if (book.FindFunction(holdings[0].FunctionId) == null)
        {
            return CharacterEdit.Refused("This office no longer exists.");
        }

        return CharacterEdit.Try(() =>
        {
            CharacterBook after = book.WithMany(people, new List<Marriage>());
            foreach (Holding holding in holdings)
            {
                if (after.Find(holding.CharacterId) == null)
                {
                    throw new ArgumentException("This person no longer exists.");
                }

                after = after.WithHolding(holding);
            }

            return SeatProblem.Checked(book, after, holdings[0].FunctionId);
        });
    }
}
