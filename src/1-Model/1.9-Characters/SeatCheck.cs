// SeatCheck.cs
//
// WHAT: checks that a function never has more holders at the same time
// than it has seats (spec 3: "up to a number of seats per function that
// the app checks"). Example: "King of Runios" has 1 seat; Robert holds it
// from 1000 (no end typed) and dies in 1050; Hugh from 1050: fine. Hugh
// from 1040: refused, two kings from 1040 to 1050.
//
// HOW: each holding counts from its start to its end, cut to its holder's
// life (Holding.cs: a dead king rules no more). A missing number is no
// limit (minus or plus infinity). The intervals are then swept in order
// of their numbers, keeping a running count: +1 when one starts, -1 when
// one ends; ends are taken before starts at the same number, because an
// end is excluded (a holding ending at 1050 and one starting at 1050 never
// overlap). The largest count is the most holders at one time. This is
// the textbook "sweep line" over interval end points (de Berg et al.,
// "Computational Geometry", chapter 2).
//
// Used by the holding and function commands (subset 1.5) to refuse a
// change, and by the States window to warn about a function a later
// change (a death typed) has overfilled.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Checks a function's seats (see the file header).</summary>
public static class SeatCheck
{
    /// <summary>Says what is wrong when a function has more holders at one time than seats.</summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The function's ID.</param>
    /// <returns>A plain sentence, or null when all is well (or there is no such function).</returns>
    public static string? Problem(CharacterBook book, string functionId)
    {
        ArgumentNullException.ThrowIfNull(book);
        StateFunction? function = book.FindFunction(functionId);
        if (function == null)
        {
            return null;
        }

        // Each end point: its number, and +1 (a start) or -1 (an end).
        List<(double Number, int Change)> points = new List<(double, int)>();
        foreach (Holding holding in book.HoldingsOf(functionId))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder == null)
            {
                continue;  // a loose holding (FunctionRules.cs): ignored
            }

            double start = Math.Max(holding.Start ?? double.NegativeInfinity, holder.Birth.Number ?? double.NegativeInfinity);
            double end = Math.Min(holding.End ?? double.PositiveInfinity, holder.Death.Number ?? double.PositiveInfinity);
            if (start < end)
            {
                points.Add((start, 1));
                points.Add((end, -1));
            }
        }

        // By number; at the same number, ends (-1) before starts (+1).
        points.Sort((a, b) => a.Number != b.Number ? a.Number.CompareTo(b.Number) : a.Change.CompareTo(b.Change));
        int count = 0;
        foreach ((double number, int change) in points)
        {
            count += change;
            if (count > function.Seats)
            {
                string when = double.IsNegativeInfinity(number) ? "before any date" : "at " + CharacterDate.NumberText(number);
                string seats = function.Seats == 1 ? "1 seat" : function.Seats + " seats";
                return "'" + function.ShownName + "' has " + seats + ", but " + count + " people would hold it " + when
                    + ". Give a holder an end (or a death), or more seats.";
            }
        }

        return null;
    }
}
