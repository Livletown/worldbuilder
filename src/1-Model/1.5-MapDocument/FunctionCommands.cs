// FunctionCommands.cs
//
// WHAT: the commands that add, change and remove the functions of states
// and their holders (format 1.15, subset 1.9), each ONE undo step:
//   - AddFunctionCommand, ChangeFunctionCommand, RemoveFunctionCommand
//     (removing a function removes its holdings too);
//   - AddHoldingCommand, ChangeHoldingCommand, RemoveHoldingCommand.
//
// THE SEATS (spec 3, SeatCheck.cs): a command that would give a function
// more holders at one time than it has seats is refused, with a sentence
// that says when. A function a later change already overfilled (a death
// typed in the Characters window) is not blocked: edits that do not add
// people at once still work, so the user can mend it step by step.
//
// HEAD OF STATE: a state has one head-of-state function (the owner's choice
// A5b). Changing another function into the head moves the mark, in the
// same step (inferred: refusing would force two steps for one wish).
// Adding a NEW function as head while the state has one is refused: the
// window only marks a new function as head when the state has none.
//
// Functions of a removed state go with it, in the same undo step as the
// removal (MapEditorFunctions.cs).

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one function to a state. Example: <c>new AddFunctionCommand(new StateFunction(StableIds.NewFunctionId(), "st-1", "King"))</c>.</summary>
public sealed class AddFunctionCommand : ICharacterCommand
{
    private readonly StateFunction function;

    /// <summary>Creates the command.</summary>
    /// <param name="function">The new function (a new ID; its state should exist).</param>
    public AddFunctionCommand(StateFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        this.function = function;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add office"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindFunction(function.Id) != null)
        {
            return CharacterEdit.Refused("An office with this ID already exists.");
        }

        StateFunction? head = book.HeadOf(function.StateId);
        if (function.IsHeadOfState && head != null)
        {
            return CharacterEdit.Refused("'" + head.ShownName + "' is already this state's head of state.");
        }

        return CharacterEdit.Try(() => book.WithFunction(function));
    }
}

/// <summary>Changes one function (name, seats, head of state). Example: <c>new ChangeFunctionCommand(king with { Seats = 2 })</c>.</summary>
public sealed class ChangeFunctionCommand : ICharacterCommand
{
    private readonly StateFunction function;

    /// <summary>Creates the command.</summary>
    /// <param name="function">The function as it should be (same ID and state as an existing one).</param>
    /// <param name="name">The step's name, "Change function" unless given.</param>
    public ChangeFunctionCommand(StateFunction function, string name = "Change office")
    {
        ArgumentNullException.ThrowIfNull(function);
        ArgumentNullException.ThrowIfNull(name);
        this.function = function;
        Name = name;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        StateFunction? old = book.FindFunction(function.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This office no longer exists.");
        }

        if (old == function)
        {
            return CharacterEdit.Done(book);  // a record compares every field; the editor reports "Nothing changed."
        }

        if (old.StateId != function.StateId)
        {
            return CharacterEdit.Refused("An office cannot move to another state.");
        }

        return CharacterEdit.Try(() =>
        {
            CharacterBook result = book;
            StateFunction? head = book.HeadOf(function.StateId);
            if (function.IsHeadOfState && head != null && head.Id != function.Id)
            {
                result = result.WithFunctionChanged(head with { IsHeadOfState = false });  // the mark moves (see the file header)
            }

            result = result.WithFunctionChanged(function);
            string? seats = SeatProblem.NewOne(book, result, function.Id);
            if (seats != null)
            {
                throw new ArgumentException(seats);
            }

            return result;
        });
    }
}

/// <summary>Removes one function and its holdings. Example: <c>new RemoveFunctionCommand("fn-1")</c>.</summary>
public sealed class RemoveFunctionCommand : ICharacterCommand
{
    private readonly string functionId;

    /// <summary>Creates the command.</summary>
    /// <param name="functionId">The function's ID.</param>
    public RemoveFunctionCommand(string functionId)
    {
        ArgumentException.ThrowIfNullOrEmpty(functionId);
        this.functionId = functionId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove office"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindFunction(functionId) == null)
        {
            return CharacterEdit.Refused("This office no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithoutFunction(functionId));
    }
}

/// <summary>Gives a function to a character. Example: <c>new AddHoldingCommand(new Holding(StableIds.NewHoldingId(), "ch-1", "fn-1") { Start = 1000 })</c>.</summary>
public sealed class AddHoldingCommand : ICharacterCommand
{
    private readonly Holding holding;

    /// <summary>Creates the command.</summary>
    /// <param name="holding">The new holding (a new ID; its character and function must exist).</param>
    public AddHoldingCommand(Holding holding)
    {
        ArgumentNullException.ThrowIfNull(holding);
        this.holding = holding;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add holder"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindHolding(holding.Id) != null)
        {
            return CharacterEdit.Refused("This holder is already there.");
        }

        if (book.Find(holding.CharacterId) == null || book.FindFunction(holding.FunctionId) == null)
        {
            return CharacterEdit.Refused("This person or this office no longer exists.");
        }

        // Back in the same office: the number set by hand for the first time stays (RegnalNumbers.cs).
        bool numbered = RegnalNumbers.SetByHand(book, holding.FunctionId).TryGetValue(holding.CharacterId, out int number);
        Holding added = numbered && holding.RegnalNumber == null ? holding with { RegnalNumber = number } : holding;
        return CharacterEdit.Try(() => SeatProblem.Checked(book, book.WithHolding(added), added.FunctionId));
    }
}

/// <summary>Changes one holding's numbers. Example: <c>new ChangeHoldingCommand(holding with { End = 1050 })</c>.</summary>
public sealed class ChangeHoldingCommand : ICharacterCommand
{
    private readonly Holding holding;

    /// <summary>Creates the command.</summary>
    /// <param name="holding">The holding as it should be (same ID, character and function as an existing one).</param>
    public ChangeHoldingCommand(Holding holding)
    {
        ArgumentNullException.ThrowIfNull(holding);
        this.holding = holding;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Change holder's dates"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        Holding? old = book.FindHolding(holding.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This holder is no longer there.");
        }

        if (old == holding)
        {
            return CharacterEdit.Done(book);
        }

        if (old.CharacterId != holding.CharacterId || old.FunctionId != holding.FunctionId)
        {
            return CharacterEdit.Refused("A holder keeps their person and office: remove them and add another.");
        }

        return CharacterEdit.Try(() => SeatProblem.Checked(book, book.WithHoldingChanged(holding), holding.FunctionId));
    }
}

/// <summary>Takes a function away from a character (removes one holding). Example: <c>new RemoveHoldingCommand("hd-1")</c>.</summary>
public sealed class RemoveHoldingCommand : ICharacterCommand
{
    private readonly string holdingId;

    /// <summary>Creates the command.</summary>
    /// <param name="holdingId">The holding's ID.</param>
    public RemoveHoldingCommand(string holdingId)
    {
        ArgumentException.ThrowIfNullOrEmpty(holdingId);
        this.holdingId = holdingId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove holder"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindHolding(holdingId) == null)
        {
            return CharacterEdit.Refused("This holder is no longer there.");
        }

        return CharacterEdit.Done(book.WithoutHolding(holdingId));
    }
}

/// <summary>The seat check shared by the commands above (see the file header).</summary>
internal static class SeatProblem
{
    /// <summary>The seat problem the change brings, or null (none, or the function was already overfilled and is not made worse).</summary>
    /// <param name="before">The book before the change.</param>
    /// <param name="after">The book after it.</param>
    /// <param name="functionId">The function changed.</param>
    /// <returns>A plain sentence, or null.</returns>
    public static string? NewOne(CharacterBook before, CharacterBook after, string functionId)
    {
        string? problem = SeatCheck.Problem(after, functionId);
        if (problem == null)
        {
            return null;
        }

        // Already overfilled before: refused only when the change makes it worse (more people at once).
        bool wasOverfilled = SeatCheck.Problem(before, functionId) != null;
        return !wasOverfilled || SeatCheck.MostAtOnce(after, functionId) > SeatCheck.MostAtOnce(before, functionId) ? problem : null;
    }

    /// <summary>The book after the change, or an ArgumentException with the seat problem it brings.</summary>
    /// <param name="before">The book before the change.</param>
    /// <param name="after">The book after it.</param>
    /// <param name="functionId">The function changed.</param>
    /// <returns>The book after.</returns>
    /// <exception cref="ArgumentException">When the change overfills the function.</exception>
    public static CharacterBook Checked(CharacterBook before, CharacterBook after, string functionId)
    {
        string? problem = NewOne(before, after, functionId);
        if (problem != null)
        {
            throw new ArgumentException(problem);
        }

        return after;
    }
}
