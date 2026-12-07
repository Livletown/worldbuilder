// HoldingDates.cs (subset 1.10 Generators)
//
// WHAT: the "date generator" of the functions (the project owner's request
// of 2026-12-07): it makes up the END of a holding, so that a list of 100
// kings gets plausible reigns without typing 200 numbers.
//
// THE RULE (as the owner described it):
//   - the end is a random whole year between "the last year of the
//     previous holder" and "the death of the new holder";
//   - or, when "until death" is ticked, the end is the holder's death
//     itself (the king rules until he dies).
// Details (inferred, written down so they can be changed):
//   - "the previous holder" is the holding just before this one when the
//     function's holdings are sorted by their start (InOrder below);
//     its "last year" is its end, or else its holder's death;
//   - a holding with no start gets the previous holder's last year as its
//     start; a typed start is kept, and then it is the lower limit;
//   - a reign lasts at least one year when the dates allow it: the random
//     year is drawn from (lower limit + 1) to the death, both included.
//     When the holder dies the year they take the function, the end is
//     the death (a reign of 0 years, which holds nothing);
//   - a holder with no known death gets no date: there is no upper limit.
//
// "GENERATE ALL" (GenerateAll): goes through the function's holdings in
// order and builds a chain: each holding after the first starts at the end
// just made for the one before it. A holding that cannot get an end (no
// death known) keeps its numbers, and the chain goes on from its own end.
//
// Random numbers come from SeededRandom (plain integer arithmetic), so a
// test with a fixed seed gives the same years on every computer.
// Nothing here changes the map: the window puts the result into one
// ChangeHoldingsCommand (subset 1.5), so one Ctrl+Z takes it back.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>
/// A generated holding, or the reason none could be made.
/// Example: <c>new GeneratedHolding(holding with { End = 1042 }, null)</c>.
/// </summary>
/// <param name="Holding">The holding with its new numbers, or null when none could be made.</param>
/// <param name="Problem">A plain sentence saying why not, or null.</param>
public sealed record GeneratedHolding(Holding? Holding, string? Problem);

/// <summary>Makes up the end years of holdings (see the file header).</summary>
public static class HoldingDates
{
    /// <summary>
    /// A function's holdings in time order: earliest start first (no start
    /// = first of all), then in the order they were made.
    /// </summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The function's ID.</param>
    /// <returns>A new list (empty when none).</returns>
    public static List<Holding> InOrder(CharacterBook book, string functionId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<Holding> made = book.HoldingsOf(functionId);
        List<Holding> sorted = new List<Holding>(made);

        // List.Sort is not "stable" (equal items may swap), so ties are
        // broken by the order of making, written out in the comparison.
        sorted.Sort((a, b) =>
        {
            double first = a.Start ?? double.NegativeInfinity;
            double second = b.Start ?? double.NegativeInfinity;
            return first != second ? first.CompareTo(second) : made.IndexOf(a).CompareTo(made.IndexOf(b));
        });
        return sorted;
    }

    /// <summary>
    /// Makes up the end of one holding (see the file header).
    /// Example: Hugh, who dies in 1080, follows a king whose holding ends in 1050:
    /// the end is a year from 1051 to 1080, or 1080 with untilDeath.
    /// </summary>
    /// <param name="book">The book (to find the previous holder and the deaths).</param>
    /// <param name="holding">The holding to date; it must be in the book.</param>
    /// <param name="untilDeath">True: the end is the holder's death; false: a random year.</param>
    /// <param name="random">The random numbers to draw from.</param>
    /// <returns>The holding with its new start (when it had none) and end, or a problem.</returns>
    public static GeneratedHolding Generate(CharacterBook book, Holding holding, bool untilDeath, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(holding);
        ArgumentNullException.ThrowIfNull(random);
        List<Holding> ordered = InOrder(book, holding.FunctionId);
        int index = ordered.FindIndex(other => other.Id == holding.Id);
        double? previousLast = index > 0 ? LastYearOf(book, ordered[index - 1]) : null;
        return WithEnd(book, holding, holding.Start ?? previousLast, untilDeath, random);
    }

    /// <summary>
    /// Dates every holding of a function as one chain (see "GENERATE ALL"
    /// in the file header).
    /// </summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The function's ID.</param>
    /// <param name="untilDeath">True: each end is the holder's death; false: random years.</param>
    /// <param name="random">The random numbers to draw from.</param>
    /// <returns>
    /// The holdings that changed (in time order), and one sentence for each
    /// holding that could not be dated.
    /// </returns>
    public static (List<Holding> Changed, List<string> Problems) GenerateAll(CharacterBook book, string functionId, bool untilDeath, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(random);
        List<Holding> changed = new List<Holding>();
        List<string> problems = new List<string>();
        double? previousLast = null;
        bool first = true;
        foreach (Holding holding in InOrder(book, functionId))
        {
            // The first holding keeps its start; each later one starts where the one before ended.
            double? start = first ? holding.Start : previousLast ?? holding.Start;
            first = false;
            GeneratedHolding made = WithEnd(book, holding, start, untilDeath, random);
            if (made.Holding == null)
            {
                problems.Add(made.Problem!);
                previousLast = LastYearOf(book, holding);
                continue;
            }

            if (made.Holding != holding)
            {
                changed.Add(made.Holding);
            }

            previousLast = made.Holding.End;
        }

        return (changed, problems);
    }

    /// <summary>
    /// Where a new holder's holding starts (inferred, so a list of kings
    /// can be typed one after another): for a function with one seat
    /// whose latest holding has an end, at that end (the successor takes
    /// over then); otherwise at the date shown on the map.
    /// </summary>
    /// <param name="book">The book.</param>
    /// <param name="functionId">The function's ID.</param>
    /// <param name="shown">The number of the date shown on the map, or null.</param>
    /// <returns>The start, or null (no start: the holder holds it from the beginning).</returns>
    public static double? StartForNewHolder(CharacterBook book, string functionId, double? shown)
    {
        ArgumentNullException.ThrowIfNull(book);
        StateFunction? function = book.FindFunction(functionId);
        List<Holding> ordered = InOrder(book, functionId);
        if (function == null || function.Seats != 1 || ordered.Count == 0)
        {
            return shown;
        }

        return ordered[ordered.Count - 1].End ?? shown;
    }

    // The holding with the given start and a made-up end, or why not.
    private static GeneratedHolding WithEnd(CharacterBook book, Holding holding, double? start, bool untilDeath, SeededRandom random)
    {
        Character? holder = book.Find(holding.CharacterId);
        string who = holder == null ? "This holder" : holder.ShownName;
        double? death = holder?.Death.Number;
        if (death == null)
        {
            return new GeneratedHolding(null, who + " has no death year: type it in the Characters window first.");
        }

        if (untilDeath)
        {
            return Checked(holding, start, death.Value, who);
        }

        if (start == null)
        {
            return new GeneratedHolding(null, who + " has no start, and nobody holds the function before: type a \"from\" year first.");
        }

        // Whole years from the year after the start to the death, both included.
        int lowest = (int)Math.Ceiling(start.Value) + 1;
        int highest = (int)Math.Floor(death.Value);
        double end = highest >= lowest ? random.Between(lowest, highest) : death.Value;
        return Checked(holding, start, end, who);
    }

    // Refuses an end before the start (the holder died before the previous one left).
    private static GeneratedHolding Checked(Holding holding, double? start, double end, string who)
    {
        if (start != null && end < start.Value)
        {
            return new GeneratedHolding(null, who + " dies (" + Year(end) + ") before taking the function (" + Year(start.Value) + ").");
        }

        return new GeneratedHolding(holding with { Start = start, End = end }, null);
    }

    // "The last year" of a holder (the owner's words): the holding's end, else the holder's death.
    private static double? LastYearOf(CharacterBook book, Holding holding)
    {
        return holding.End ?? book.Find(holding.CharacterId)?.Death.Number;
    }

    private static string Year(double number)
    {
        return CharacterDate.NumberText(number);
    }
}
