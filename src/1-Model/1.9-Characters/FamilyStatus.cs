// FamilyStatus.cs (subset 1.9 Characters)
//
// WHAT: three yes-or-no questions about a person, for the filters of the lists
// (the project owner's request, 0.92.0): married? any children? any office?
//
// AT A DATE OR AT ANY TIME: with a date, the answer is the one of that
// year ("who was unmarried in 1066?"); without one, the whole life counts
// ("who never married?"). What has no date counts as true at every date, as for a
// birth or a death that is not known (LifeSpan.cs).
//
// CHILDREN are those born to the person and those they adopted, dead or alive.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Answers questions about a person's family and offices (see the file header).</summary>
public static class FamilyStatus
{
    /// <summary>True when the person is married at a date, or was at any time.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="person">The person.</param>
    /// <param name="at">The date, or null for any time.</param>
    /// <returns>True or false. A widow is not married any more at a date.</returns>
    public static bool IsMarried(CharacterBook book, Character person, double? at)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(person);
        List<Marriage> marriages = book.MarriagesOf(person.Id);
        return at == null ? marriages.Count > 0 : marriages.Exists(marriage => IsInForce(book, marriage, person, at.Value));
    }

    /// <summary>True when the person has a child born by a date, or at any time.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="person">The person.</param>
    /// <param name="at">The date, or null for any time.</param>
    /// <returns>True or false.</returns>
    public static bool HasChildren(CharacterBook book, Character person, double? at)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(person);
        List<Character> children = book.ChildrenOf(person.Id, adoptive: false);
        children.AddRange(book.ChildrenOf(person.Id, adoptive: true));
        return children.Exists(child => at == null || child.Birth.Number == null || child.Birth.Number <= at);
    }

    /// <summary>The people who hold an office at a date, or held one at any time.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="at">The date, or null for any time.</param>
    /// <returns>Their IDs (a new set): asked for once, not person by person, because each question would read every holding.</returns>
    public static HashSet<string> OfficeHolders(CharacterBook book, double? at)
    {
        ArgumentNullException.ThrowIfNull(book);
        HashSet<string> holders = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in book.Holdings)
        {
            if (book.FindFunction(holding.FunctionId) != null && (at == null || book.HoldsAt(holding, at.Value)))
            {
                holders.Add(holding.CharacterId);
            }
        }

        return holders;
    }

    private static bool IsInForce(CharacterBook book, Marriage marriage, Character person, double at)
    {
        Character? spouse = book.Find(marriage.OtherThan(person.Id));
        bool begun = marriage.Married.Number == null || marriage.Married.Number <= at;
        bool ended = marriage.Divorced.Number <= at || person.Death.Number <= at || spouse?.Death.Number <= at;
        return begun && !ended;
    }
}
