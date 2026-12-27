// Aftermath.cs
//
// WHAT: what really happened after somebody left an office, for the successions
// of the past: who took it, whether the heir was passed over, and whether the
// office stayed empty.
//
// ONLY FOR OFFICES OF ONE SEAT: in a council of twelve, nothing says which
// newcomer took whose seat.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Compares the line of succession with what happened (see the file header).</summary>
internal static class Aftermath
{
    // A gap of one year or less may only come from dates written as whole years.
    private const double LongestUsualGap = 1;

    /// <summary>The holding that follows when somebody leaves an office of one seat.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="seat">The seat left.</param>
    /// <returns>The holding (its holder exists), or null when nobody came after.</returns>
    public static Holding? Next(CharacterBook book, Vacancy seat)
    {
        Holding? next = null;
        foreach (Holding holding in book.HoldingsInOrder(seat.FunctionId))
        {
            Character? holder = book.Find(holding.CharacterId);
            double start = holding.Start ?? double.NegativeInfinity;
            double last = holder == null ? start : holding.LastNumber(holder) ?? double.PositiveInfinity;
            bool already = holder != null && holder.Id != seat.Before.Id && start < seat.At && last > seat.At;  // two reigns that overlap
            if (already)
            {
                return holding;
            }

            if (next == null && holder != null && start >= seat.At && start < last)
            {
                next = holding;
            }
        }

        return next;
    }

    /// <summary>The warnings about what happened.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="succession">The succession, with who took the office.</param>
    /// <param name="next">The holding that follows, or null.</param>
    /// <returns>A new list.</returns>
    public static List<SuccessionWarning> Of(CharacterBook book, Succession succession, Holding? next)
    {
        List<SuccessionWarning> warnings = new List<SuccessionWarning>();
        Character? taker = succession.Taker;
        if (next == null || taker == null)
        {
            return warnings;
        }

        Character? heir = succession.Heir;
        bool cameBack = taker.Id == succession.Seat.Before.Id;  // the same ruler, restored
        if (heir != null && heir.Id != taker.Id && !cameBack)
        {
            int place = new List<Character>(succession.Line).FindIndex(person => person.Id == taker.Id) + 1;
            warnings.Add(new SuccessionWarning(WarningKind.HeirPassedOver, book.WholeNameOf(taker) + " took office, not "
                + book.WholeNameOf(heir) + " (" + (place > 0 ? "number " + place + " in line" : "not in line") + ")."));
        }

        double gap = (next.Start ?? double.NegativeInfinity) - succession.Seat.At;
        if (gap > LongestUsualGap)
        {
            warnings.Add(new SuccessionWarning(WarningKind.EmptyThrone, "Nobody held the office from "
                + CharacterDate.NumberText(succession.Seat.At) + " to " + CharacterDate.NumberText(next.Start!.Value) + "."));
        }

        return warnings;
    }
}
