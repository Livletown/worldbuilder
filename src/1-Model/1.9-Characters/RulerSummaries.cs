// RulerSummaries.cs
//
// WHAT: makes the RulerSummary of one holder of a state's head-of-state
// function, for the state panel (StateSummary.cs): name, colour, life in
// words, the start of the holding, lineage, spouses at the number, and the
// character attributes the user chose. Example:
//     Philip, alive, 38, since 1090, House Valois, married to Margaret, Faith: Catholic
//
// WHY A SEPARATE FILE: StateSummary.cs reads the state; this file reads the
// person. Each stays short enough to read in one go.
//
// SPOUSES AT A NUMBER (inferred): a marriage counts when it began at or
// before the number (or its date is unknown), was not ended by a divorce
// at or before it, and the other person is alive then.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>Makes the summaries of rulers for the state panel (see the file header).</summary>
public static class RulerSummaries
{
    /// <summary>The summary of one holder of a function at a number.</summary>
    /// <param name="ruler">The holder.</param>
    /// <param name="functionId">The function they hold (to find when their holding started).</param>
    /// <param name="book">The book of characters.</param>
    /// <param name="at">The number looked at.</param>
    /// <param name="chosen">The IDs of the character attributes the user chose to show.</param>
    /// <returns>The summary.</returns>
    public static RulerSummary Make(Character ruler, string functionId, CharacterBook book, double at, IReadOnlySet<string> chosen)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        ArgumentNullException.ThrowIfNull(functionId);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(chosen);
        Lineage? lineage = book.FindLineage(ruler.LineageId);
        return new RulerSummary(
            ruler.Id,
            book.WholeNameOf(ruler, functionId),
            CharacterColours.Of(ruler.Id),
            LifeSpan.InWords(ruler, at),
            SinceOf(ruler.Id, functionId, book, at),
            lineage?.Id,
            lineage?.FullName,
            lineage?.Colour,
            SpousesAt(ruler.Id, book, at),
            Lines(ruler, book, at, chosen));
    }

    // The start of the holding that covers the number (null: from the start).
    private static double? SinceOf(string characterId, string functionId, CharacterBook book, double at)
    {
        foreach (Holding holding in book.HoldingsOf(functionId))
        {
            if (holding.CharacterId == characterId && holding.CoversNumber(at))
            {
                return holding.Start;
            }
        }

        return null;
    }

    /// <summary>The names of a person's spouses at a number (see the file header).</summary>
    /// <param name="characterId">The person's ID.</param>
    /// <param name="book">The book of characters.</param>
    /// <param name="at">The number looked at.</param>
    /// <returns>A new list of names, in the order the marriages were made.</returns>
    public static List<string> SpousesAt(string characterId, CharacterBook book, double at)
    {
        return MarriedToAt(characterId, book, at).ConvertAll(book.WholeNameOf);
    }

    /// <summary>A person's spouses at a number (see the file header).</summary>
    /// <param name="characterId">The person's ID.</param>
    /// <param name="book">The book of characters.</param>
    /// <param name="at">The number looked at.</param>
    /// <returns>A new list, in the order the marriages were made.</returns>
    public static List<Character> MarriedToAt(string characterId, CharacterBook book, double at)
    {
        ArgumentNullException.ThrowIfNull(characterId);
        ArgumentNullException.ThrowIfNull(book);
        List<Character> spouses = new List<Character>();
        foreach (Marriage marriage in book.MarriagesOf(characterId))
        {
            double? married = marriage.Married.Number;
            double? divorced = marriage.Divorced.Number;
            bool begun = married == null || married.Value <= at;
            bool ended = divorced != null && divorced.Value <= at;
            Character? spouse = book.Find(marriage.OtherThan(characterId));
            if (begun && !ended && spouse != null && LifeSpan.IsAliveAt(spouse, at))
            {
                spouses.Add(spouse);
            }
        }

        return spouses;
    }

    // One line per chosen character attribute, in the order of the book.
    private static List<SummaryLine> Lines(Character ruler, CharacterBook book, double at, IReadOnlySet<string> chosen)
    {
        List<SummaryLine> lines = new List<SummaryLine>();
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            if (chosen.Contains(attribute.Id))
            {
                lines.Add(StateSummary.LineOf(attribute, ruler.ValueAt(attribute.Id, at)));
            }
        }

        return lines;
    }
}
