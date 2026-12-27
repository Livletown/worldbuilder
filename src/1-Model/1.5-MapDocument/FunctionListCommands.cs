// FunctionListCommands.cs
//
// WHAT: what the list of a state's functions does with several of them at
// once (0.59.0), each ONE undo step:
//   - RemoveFunctionsCommand: removes them with their holders' dates;
//   - PasteFunctionsCommand: adds copies to a state (the same one, another
//     one, or a state of another map).
// The commands for one function are in FunctionCommands.cs.
//
// WHAT A COPIED FUNCTION KEEPS: its name, seats, parliament view and law of
// succession. Not its
// holders: the same person would hold two functions without anybody having
// decided it. The copy of a head of state is the head of its new state only
// when that state has none (a state has one head at most).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Removes several functions and their holdings. Example: <c>new RemoveFunctionsCommand(ids)</c>.</summary>
public sealed class RemoveFunctionsCommand : ICharacterCommand
{
    private readonly HashSet<string> functionIds;

    /// <summary>Creates the command.</summary>
    /// <param name="functionIds">The functions' IDs (copied). Those already gone are passed over.</param>
    public RemoveFunctionsCommand(IEnumerable<string> functionIds)
    {
        ArgumentNullException.ThrowIfNull(functionIds);
        this.functionIds = new HashSet<string>(functionIds, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public string Name => functionIds.Count == 1 ? "Remove office" : "Remove " + functionIds.Count + " offices";

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        CharacterBook result = book;
        foreach (string id in functionIds)
        {
            result = result.FindFunction(id) == null ? result : result.WithoutFunction(id);
        }

        return ReferenceEquals(result, book) ? CharacterEdit.Refused("These offices no longer exist.") : CharacterEdit.Done(result);
    }
}

/// <summary>Adds copies of functions to a state (see the file header). Example: <c>new PasteFunctionsCommand(copied, "st-1")</c>.</summary>
public sealed class PasteFunctionsCommand : ICharacterCommand
{
    private readonly List<StateFunction> copied;
    private readonly string stateId;
    private readonly Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Creates the command.</summary>
    /// <param name="copied">The functions, as they were when copied.</param>
    /// <param name="stateId">The state that gets the copies (it should exist).</param>
    public PasteFunctionsCommand(IEnumerable<StateFunction> copied, string stateId)
    {
        ArgumentNullException.ThrowIfNull(copied);
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        this.copied = new List<StateFunction>(copied);
        this.stateId = stateId;
        foreach (StateFunction function in this.copied)
        {
            newIds[function.Id] = StableIds.NewFunctionId();
        }
    }

    /// <inheritdoc />
    public string Name => "Paste offices";

    /// <summary>Each copied function's ID, and the ID of its copy.</summary>
    public IReadOnlyDictionary<string, string> NewIds
    {
        get { return newIds; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (copied.Count == 0)
        {
            return CharacterEdit.Refused("There is no copied office.");
        }

        HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (StateFunction function in book.FunctionsOf(stateId))
        {
            taken.Add(function.Name);
        }

        bool hasHead = book.HeadOf(stateId) != null;
        List<StateFunction> added = new List<StateFunction>();
        foreach (StateFunction function in copied)
        {
            bool head = function.IsHeadOfState && !hasHead;
            hasHead = hasHead || head;
            added.Add(new StateFunction(newIds[function.Id], stateId, CharacterCopies.CopyName(function.Name, taken))
            {
                Seats = function.Seats,
                IsHeadOfState = head,
                Parliament = function.Parliament,
                Law = function.Law,
                NumbersNamesChoice = function.NumbersNamesChoice,
                Extras = function.Extras,
            });
        }

        return CharacterEdit.Try(() => book.WithFunctionsAdded(added));
    }
}
