// Aftermath.cs
//
// WHAT: what really happened after somebody left an office, for the successions
// of the past: who took it, whether the heir was passed over, and whether the
// office stayed empty.
//
// WHO TOOK IT is only said for offices of one seat: in a council of twelve,
// nothing says which newcomer took whose seat. An office of several seats is
// empty when nobody at all holds it.
//
// WHEN SOMEONE COMES: at the first year written, and never before their birth. A
// holding without a first year therefore begins at the birth (as in SeatCheck.cs).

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

    /// <summary>The number at which somebody really comes to office (see the file header).</summary>
    /// <param name="book">The characters.</param>
    /// <param name="holding">The holding.</param>
    /// <returns>The number; minus infinity when neither a first year nor a birth is known.</returns>
    public static double ComesAt(CharacterBook book, Holding holding)
    {
        double birth = book.Find(holding.CharacterId)?.Birth.Number ?? double.NegativeInfinity;
        return Math.Max(holding.Start ?? double.NegativeInfinity, birth);
    }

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
            double comes = ComesAt(book, holding);
            double leaves = holder == null ? comes : holding.LastNumber(holder) ?? double.PositiveInfinity;
            if (comes >= leaves)
            {
                continue;  // nobody, or a reign of 0 years
            }

            if (comes < seat.At && leaves > seat.At && holder!.Id != seat.Before.Id)
            {
                return holding;  // two reigns that overlap: they already have it
            }

            if (comes >= seat.At && (next == null || comes < ComesAt(book, next)))
            {
                next = holding;
            }
        }

        return next;
    }

    /// <summary>"Heir passed over", when somebody else than the heir took office.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="succession">The succession, with who took the office.</param>
    /// <returns>The warning, or null.</returns>
    public static SuccessionWarning? PassedOver(CharacterBook book, Succession succession)
    {
        Character? taker = succession.Taker;
        Character? heir = succession.Heir;
        bool cameBack = taker?.Id == succession.Seat.Before.Id;  // the same ruler, restored
        if (taker == null || heir == null || heir.Id == taker.Id || cameBack)
        {
            return null;
        }

        int place = new List<Character>(succession.Line).FindIndex(person => person.Id == taker.Id) + 1;
        return new SuccessionWarning(WarningKind.HeirPassedOver, book.WholeNameOf(taker) + " took office, not "
            + book.WholeNameOf(heir) + " (" + (place > 0 ? "number " + place + " in line" : "not in line") + ").");
    }

    /// <summary>"Empty throne", when nobody held the office for more than a year and somebody came later.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="seat">The seat left.</param>
    /// <returns>The warning, or null.</returns>
    public static SuccessionWarning? Empty(CharacterBook book, Vacancy seat)
    {
        if (book.HoldersAt(seat.FunctionId, seat.At).Count > 0)
        {
            return null;
        }

        double comesNext = double.PositiveInfinity;
        foreach (Holding holding in book.HoldingsOf(seat.FunctionId))
        {
            double comes = ComesAt(book, holding);
            if (comes >= seat.At && book.HoldsAt(holding, comes))
            {
                comesNext = Math.Min(comesNext, comes);
            }
        }

        if (double.IsPositiveInfinity(comesNext) || comesNext - seat.At <= LongestUsualGap)
        {
            return null;
        }

        return new SuccessionWarning(WarningKind.EmptyThrone,
            "Nobody held the office from " + CharacterDate.NumberText(seat.At) + " to " + CharacterDate.NumberText(comesNext) + ".");
    }
}
