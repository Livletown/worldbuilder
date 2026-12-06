// FunctionRules.cs
//
// WHAT: the rules the functions and holdings of a book must follow (format 1.15):
//   1. every function ID and every holding ID is unique;
//   2. a state has at most ONE head-of-state function (the owner's choice A5b);
//   3. a holding does not end before it starts (when both numbers are known).
// Called by the book's constructor (every change) and by the file reader
// (subset 2.1), so both use the very same rules. A function's seats are
// always 1 or more (StateFunction refuses less).
//
// WHAT IS NOT A RULE HERE, AND WHY:
//   - "a function has no more holders at a time than seats": checked by
//     the commands that add or change holders (SeatCheck.cs), not here.
//     A death typed later can shorten or lengthen a holding (a dead king
//     rules no more), and a file must never be refused for that: the
//     States window shows a warning instead;
//   - a holding's character or function must exist, a function's state must
//     exist: an older app (format 1.14) keeps these lists unchanged while
//     the user removes characters or states, so a newer file may name
//     people that are gone. Such holdings and functions are kept and
//     ignored, never refused.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of the functions and holdings (see the file header).</summary>
public static class FunctionRules
{
    /// <summary>Adds a plain sentence for every rule broken.</summary>
    /// <param name="functions">The functions of states.</param>
    /// <param name="holdings">The holdings.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddProblems(IReadOnlyList<StateFunction> functions, IReadOnlyList<Holding> holdings, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(functions);
        ArgumentNullException.ThrowIfNull(holdings);
        ArgumentNullException.ThrowIfNull(problems);
        HashSet<string> functionIds = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, StateFunction> headByState = new Dictionary<string, StateFunction>(StringComparer.Ordinal);
        foreach (StateFunction function in functions)
        {
            if (!functionIds.Add(function.Id))
            {
                problems.Add("Two functions have the same ID '" + function.Id + "'.");
            }

            if (function.IsHeadOfState && !headByState.TryAdd(function.StateId, function))
            {
                problems.Add("Functions '" + headByState[function.StateId].ShownName + "' and '" + function.ShownName
                    + "' are both head of the same state; a state has one head-of-state function.");
            }
        }

        HashSet<string> holdingIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in holdings)
        {
            if (!holdingIds.Add(holding.Id))
            {
                problems.Add("Two holdings have the same ID '" + holding.Id + "'.");
            }

            if (holding.Start != null && holding.End != null && holding.End.Value < holding.Start.Value)
            {
                problems.Add("A holding ends (" + CharacterDate.NumberText(holding.End.Value) + ") before it starts ("
                    + CharacterDate.NumberText(holding.Start.Value) + ").");
            }
        }
    }
}
