// Vacancy.cs
//
// WHAT: a seat of an office that somebody left and nobody took: after whom,
// and from which year. "Next holder" fills it.
//
// HOW IT IS FOUND: the holdings are read in the order of time. Each time
// someone leaves, their seat waits; each time someone comes, they take the seat
// that has waited longest. The first seat still waiting at the end is the
// vacancy. So a king is followed by one king, and a council of twelve is
// filled seat after seat. Seats that nobody ever took are no vacancy: there is
// no one to succeed (they are filled with "Add holders...").
//
// "LEAVES": at the end of the holding, or at the holder's death when that comes
// first or no end was typed (Holding.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>A seat that waits for its next holder (see the file header).</summary>
/// <param name="FunctionId">The office's ID.</param>
/// <param name="Before">The person who left it.</param>
/// <param name="At">The number from which it is free.</param>
public sealed record Vacancy(string FunctionId, Character Before, double At)
{
    /// <summary>Finds the seat of an office that waits for its next holder.</summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The office's ID.</param>
    /// <returns>The vacancy, or null with a plain sentence saying why there is none.</returns>
    public static (Vacancy? Found, string Problem) Find(CharacterBook book, string functionId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<Vacancy> waiting = new List<Vacancy>();
        Character? stays = null;
        foreach ((double number, bool leaves, Character holder) in Moves(book, functionId))
        {
            if (!leaves)
            {
                if (waiting.Count > 0)
                {
                    waiting.RemoveAt(0);
                }
            }
            else if (double.IsPositiveInfinity(number))
            {
                stays = holder;
            }
            else
            {
                waiting.Add(new Vacancy(functionId, holder, number));
            }
        }

        foreach (Vacancy vacancy in waiting)
        {
            if (HasRoomFrom(book, functionId, vacancy.At))
            {
                return (vacancy, "");
            }
        }

        if (stays != null)
        {
            return (null, book.WholeNameOf(stays, functionId) + " is still in office: give them a last year, or a year of death, first.");
        }

        return waiting.Count > 0
            ? (null, "Every seat is taken by the holders who come later.")
            : (null, "Nobody has held this office yet: choose the first one with Add holders...");
    }

    // Everyone who comes and leaves, in the order of time; at the same
    // number, those who leave go first, so that their seat can be taken.
    private static List<(double Number, bool Leaves, Character Holder)> Moves(CharacterBook book, string functionId)
    {
        List<(double Number, bool Leaves, Character Holder)> moves = new List<(double Number, bool Leaves, Character Holder)>();
        foreach (Holding holding in book.HoldingsInOrder(functionId))
        {
            Character? holder = book.Find(holding.CharacterId);
            double start = holding.Start ?? double.NegativeInfinity;
            double last = holder == null ? start : holding.LastNumber(holder) ?? double.PositiveInfinity;
            if (holder != null && start < last)  // a reign of 0 years takes no seat
            {
                moves.Add((start, false, holder));
                moves.Add((last, true, holder));
            }
        }

        // List.Sort may swap equal items, so their first order is part of the comparison.
        List<int> order = new List<int>();
        for (int i = 0; i < moves.Count; i++)
        {
            order.Add(i);
        }

        order.Sort((a, b) =>
        {
            if (moves[a].Number != moves[b].Number)
            {
                return moves[a].Number.CompareTo(moves[b].Number);
            }

            return moves[a].Leaves != moves[b].Leaves ? moves[b].Leaves.CompareTo(moves[a].Leaves) : a.CompareTo(b);
        });
        return order.ConvertAll(i => moves[i]);
    }

    // True when one more person can hold the office from a number on, for ever.
    // The number of holders only grows when someone comes, so it is enough
    // to count at the number itself and each time someone comes later.
    private static bool HasRoomFrom(CharacterBook book, string functionId, double from)
    {
        int seats = book.FindFunction(functionId)?.Seats ?? 0;
        if (book.HoldersAt(functionId, from).Count >= seats)
        {
            return false;
        }

        foreach (Holding holding in book.HoldingsOf(functionId))
        {
            Character? holder = book.Find(holding.CharacterId);
            double comes = Math.Max(holding.Start ?? double.NegativeInfinity, holder?.Birth.Number ?? double.NegativeInfinity);
            if (comes > from && book.HoldersAt(functionId, comes).Count >= seats)
            {
                return false;
            }
        }

        return true;
    }
}
