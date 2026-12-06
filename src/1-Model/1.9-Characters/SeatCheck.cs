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
// "Computational Geometry", chapter 2). One person holding the same
// function twice at once counts once (their spans are joined first).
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

        (int most, double when) = MostAtOnceAndWhen(book, functionId);
        if (most <= function.Seats)
        {
            return null;
        }

        string at = double.IsNegativeInfinity(when) ? "before any date" : "at " + CharacterDate.NumberText(when);
        string seats = function.Seats == 1 ? "1 seat" : function.Seats + " seats";
        return "'" + function.ShownName + "' has " + seats + ", but " + most + " people would hold it " + at
            + ". Give a holder an end (or a death), or more seats.";
    }

    /// <summary>The most people holding a function at one time (0 when nobody ever holds it).</summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The function's ID.</param>
    /// <returns>The largest count.</returns>
    public static int MostAtOnce(CharacterBook book, string functionId)
    {
        ArgumentNullException.ThrowIfNull(book);
        return MostAtOnceAndWhen(book, functionId).Most;
    }

    // The sweep of the file header: the largest count, and the first number where it is reached.
    private static (int Most, double When) MostAtOnceAndWhen(CharacterBook book, string functionId)
    {
        List<(double Number, int Change)> points = new List<(double, int)>();
        foreach (List<(double Start, double End)> spans in SpansByPerson(book, functionId).Values)
        {
            foreach ((double start, double end) in Merged(spans))
            {
                points.Add((start, 1));
                points.Add((end, -1));
            }
        }

        // By number; at the same number, ends (-1) before starts (+1).
        points.Sort((a, b) => a.Number != b.Number ? a.Number.CompareTo(b.Number) : a.Change.CompareTo(b.Change));
        int count = 0;
        int most = 0;
        double when = double.NegativeInfinity;
        foreach ((double number, int change) in points)
        {
            count += change;
            if (count > most)
            {
                most = count;
                when = number;
            }
        }

        return (most, when);
    }

    // Each holder's spans: the holding's numbers cut to the holder's life
    // (a missing number is no limit). Loose holdings (FunctionRules.cs) are left out.
    private static Dictionary<string, List<(double Start, double End)>> SpansByPerson(CharacterBook book, string functionId)
    {
        Dictionary<string, List<(double, double)>> byPerson = new Dictionary<string, List<(double, double)>>(StringComparer.Ordinal);
        foreach (Holding holding in book.HoldingsOf(functionId))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder == null)
            {
                continue;
            }

            double start = Math.Max(holding.Start ?? double.NegativeInfinity, holder.Birth.Number ?? double.NegativeInfinity);
            double end = Math.Min(holding.End ?? double.PositiveInfinity, holder.Death.Number ?? double.PositiveInfinity);
            if (start < end)
            {
                if (!byPerson.TryGetValue(holder.Id, out List<(double, double)>? spans))
                {
                    spans = new List<(double, double)>();
                    byPerson.Add(holder.Id, spans);
                }

                spans.Add((start, end));
            }
        }

        return byPerson;
    }

    // One person's spans joined where they overlap: a person holding the
    // same function twice at once still takes ONE seat (as on the map).
    private static List<(double Start, double End)> Merged(List<(double Start, double End)> spans)
    {
        List<(double Start, double End)> sorted = new List<(double, double)>(spans);
        sorted.Sort((a, b) => a.Start.CompareTo(b.Start));
        List<(double Start, double End)> merged = new List<(double, double)>();
        foreach ((double start, double end) in sorted)
        {
            if (merged.Count > 0 && start < merged[merged.Count - 1].End)
            {
                (double lastStart, double lastEnd) = merged[merged.Count - 1];
                merged[merged.Count - 1] = (lastStart, Math.Max(lastEnd, end));
            }
            else
            {
                merged.Add((start, end));
            }
        }

        return merged;
    }
}
