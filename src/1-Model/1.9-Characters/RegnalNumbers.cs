// RegnalNumbers.cs
//
// WHAT: the numbers of the holders of one office who share a name: the
// first Harold on the throne is Harold I, the second one Harold II (the
// project owner's request, 27 December 2026). "Regnal" means "of a reign".
//
// THE RULES:
//   - each office counts for itself, in the order of time. James was VI in
//     Scotland and I in England;
//   - a person counts once, at their first time in office: whoever loses the
//     throne and takes it back keeps their number;
//   - which part of the name must be the same is in NumberedName.cs;
//   - a name held only once has no number, as historians usually do (Queen
//     Anne, King Stephen). It becomes "I" by itself when a second one comes;
//   - the user may set a number by hand (Holding.RegnalNumber), or type it in the
//     name. The next one counts on from the highest number so far: after a
//     Harold set to IV comes Harold V. 0 means "no number": that person is
//     left out of the count, as historians do with some usurpers;
//   - someone who died before their time in office began never held it, and
//     is left out.
//
// NOTHING IS SAVED but what the user set by hand: the numbers are worked out
// again after each change, so a Harold added later at the start moves all
// the others up.
//
// WHICH OFFICES: StateFunction.NumbersNames (rulers, unless the user decides otherwise).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Works out the numbers of the holders of an office (see the file header).</summary>
public static class RegnalNumbers
{
    /// <summary>The numbers to show for the holders of one office.</summary>
    /// <param name="book">The characters, offices and holdings.</param>
    /// <param name="function">The office.</param>
    /// <returns>Character ID to number; people without a number are left out (everyone, when the office does not number its holders).</returns>
    public static Dictionary<string, int> Of(CharacterBook book, StateFunction function)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(function);
        Dictionary<string, int> numbers = new Dictionary<string, int>(StringComparer.Ordinal);
        if (!function.NumbersNames)
        {
            return numbers;
        }

        foreach (List<Counted> namesakes in GroupsByName(book, function.Id))
        {
            int highest = 0;
            foreach (Counted one in namesakes)
            {
                int number = Math.Min(one.SetNumber ?? highest + 1, RomanNumbers.Largest);
                highest = Math.Max(highest, number);
                if (namesakes.Count > 1 || one.SetNumber != null)
                {
                    numbers[one.CharacterId] = number;
                }
            }
        }

        return numbers;
    }

    /// <summary>
    /// The number the user set for a person in an office: 0 for "no
    /// number", null when the app counts. Two times in office share one
    /// number: the first one set by hand decides.
    /// </summary>
    /// <param name="book">The characters, offices and holdings.</param>
    /// <param name="characterId">The person.</param>
    /// <param name="functionId">The office.</param>
    /// <returns>The number set, or null.</returns>
    public static int? SetByHand(CharacterBook book, string characterId, string functionId)
    {
        ArgumentNullException.ThrowIfNull(book);
        return book.HoldingsInOrder(functionId).Find(holding => holding.CharacterId == characterId && holding.RegnalNumber != null)?.RegnalNumber;
    }

    // One person to count: the number set by hand or typed in the name, or null.
    private sealed record Counted(string CharacterId, int? SetNumber);

    // Everyone who counts, one list for each shared name, in the order of their first time in office.
    private static IEnumerable<List<Counted>> GroupsByName(CharacterBook book, string functionId)
    {
        List<Holding> holdings = book.HoldingsInOrder(functionId);

        // The number set by hand on any of a person's times in office (the first one wins).
        Dictionary<string, int> setNumbers = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Holding holding in holdings)
        {
            if (holding.RegnalNumber != null)
            {
                setNumbers.TryAdd(holding.CharacterId, holding.RegnalNumber.Value);
            }
        }

        Dictionary<string, List<Counted>> groups = new Dictionary<string, List<Counted>>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in holdings)
        {
            Character? holder = book.Find(holding.CharacterId);
            bool diedBefore = holder?.Death.Number < holding.Start;
            if (holder == null || diedBefore || !seen.Add(holder.Id))
            {
                continue;
            }

            NumberedName name = NumberedName.Of(holder.Name, book.FindLineage(holder.LineageId)?.Name ?? "");
            int? number = name.TypedNumber ?? (setNumbers.TryGetValue(holder.Id, out int set) ? set : null);
            if (name.First.Length == 0 || number == 0)
            {
                continue;
            }

            if (!groups.TryGetValue(name.First, out List<Counted>? group))
            {
                group = new List<Counted>();
                groups.Add(name.First, group);
            }

            group.Add(new Counted(holder.Id, number));
        }

        return groups.Values;
    }
}
