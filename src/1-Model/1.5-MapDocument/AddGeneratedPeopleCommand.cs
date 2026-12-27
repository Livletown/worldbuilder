// AddGeneratedPeopleCommand.cs
//
// WHAT: adds everything the window "Generate people" made (BookAdditions.cs,
// subset 1.9), as ONE undo step: a throne's rulers with their families, their
// reigns and the claims against them; a tree of houses; a person's family.
//
// WHY ONE STEP: it was one wish and one click on "Keep", so one Ctrl+Z must take all of it back.

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds generated people and all that comes with them (see the file header).
/// Example: <c>new AddGeneratedPeopleCommand(history.Additions, "Generate rulers")</c>.
/// </summary>
public sealed class AddGeneratedPeopleCommand : ICharacterCommand
{
    private readonly BookAdditions additions;

    /// <summary>Creates the command.</summary>
    /// <param name="additions">What to add.</param>
    /// <param name="name">The step's name, shown by Undo.</param>
    public AddGeneratedPeopleCommand(BookAdditions additions, string name)
    {
        this.additions = additions ?? throw new ArgumentNullException(nameof(additions));
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (additions.IsEmpty)
        {
            return CharacterEdit.Refused("There is nobody to add.");
        }

        foreach (StateFunction office in additions.Offices)
        {
            StateFunction? head = book.HeadOf(office.StateId);
            if (office.IsHeadOfState && head != null)
            {
                return CharacterEdit.Refused("'" + head.ShownName + "' is already this state's head of state.");
            }
        }

        return CharacterEdit.Try(() =>
        {
            CharacterBook after = additions.AddTo(book);
            foreach (Holding holding in additions.Holdings)
            {
                SeatProblem.Checked(book, after, holding.FunctionId);
            }

            return after;
        });
    }
}
