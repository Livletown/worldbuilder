// Reigns.cs
//
// WHAT: the reigns of one state's rulers, in order (for the timeline's
// rulers row, format 1.26): who held the state's head-of-state function
// (StateFunction.IsHeadOfState), from when to when, and in which colour
// (their lineage's, so a dynasty shows as one colour, as on the model
// picture the project owner gave).
//
// WHEN A REIGN ENDS (inferred, the same rule as the Functions window's
// date generator): its own end number; else the holder's death; else the
// start of the next reign; else it is still going on (End is null).
// A holding with no start number cannot be placed, so it is left out.
//
// WHY HERE (subset 1.9): reigns are read from the characters only; the
// timeline (subset 1.12) stores just which state is shown, so the row
// always matches the Characters and Functions windows.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>One reign (see the file header).</summary>
/// <param name="RulerId">The ruler's character ID.</param>
/// <param name="Name">The ruler's name as shown.</param>
/// <param name="Start">The first number of the reign.</param>
/// <param name="End">The last number, or null when it is still going on.</param>
/// <param name="Colour">The ruler's lineage's colour, or null when the ruler has no lineage.</param>
public sealed record Reign(string RulerId, string Name, double Start, double? End, MapColour? Colour);

/// <summary>Works out the reigns of a state's rulers (see the file header).</summary>
public static class Reigns
{
    /// <summary>The reigns of a state's head-of-state function, sorted by start.</summary>
    /// <param name="book">The characters, functions and holdings.</param>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>The reigns; empty when the state has no head-of-state function or nobody held it.</returns>
    public static List<Reign> Of(CharacterBook book, string stateId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<Reign> reigns = new List<Reign>();
        StateFunction? head = book.HeadOf(stateId);
        if (head == null)
        {
            return reigns;
        }

        List<Holding> holdings = book.HoldingsOf(head.Id).FindAll(holding => holding.Start != null);
        holdings.Sort((first, second) => first.Start!.Value.CompareTo(second.Start!.Value));
        for (int i = 0; i < holdings.Count; i++)
        {
            Holding holding = holdings[i];
            Character? ruler = book.Find(holding.CharacterId);
            if (ruler == null)
            {
                continue;  // a holding of a person removed since: nothing to show
            }

            double start = holding.Start!.Value;
            double? end = holding.End ?? ruler.Death.Number ?? (i + 1 < holdings.Count ? holdings[i + 1].Start : null);
            if (end != null && end < start)
            {
                end = start;  // a death written before the start: a reign of no length, not a backwards one
            }

            MapColour? colour = book.FindLineage(ruler.LineageId)?.Colour;
            reigns.Add(new Reign(ruler.Id, book.WholeNameOf(ruler, head.Id), start, end, colour));
        }

        return reigns;
    }
}
