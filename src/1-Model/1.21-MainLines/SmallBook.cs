// SmallBook.cs
//
// WHAT: a book with only the people that the history of a throne, or a tree of
// houses, can meet: the families of the people it begins with.
//
// WHY: each new person makes a new book, whose rules are checked again
// (CharacterBook.cs). On a map of five thousand people, a history of three
// centuries would take minutes; with the family alone, less than a second.
//
// WHO IS KEPT: everyone related to the people given, by blood or by marriage, in
// any number of steps, so that no parent is missing. An election among everyone
// needs the whole map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MainLines;

/// <summary>Takes some families out of a book (see the file header).</summary>
internal static class SmallBook
{
    /// <summary>The book with these people's families only.</summary>
    /// <param name="book">The whole book.</param>
    /// <param name="people">The people whose families are kept.</param>
    /// <param name="office">The office, which may be new; null for houses without a throne.</param>
    /// <returns>A book with every dynasty and attribute, but no other office, state value or relation.</returns>
    public static CharacterBook Of(CharacterBook book, IEnumerable<string> people, StateFunction? office)
    {
        HashSet<string> kept = FamiliesOf(book, people);
        List<Character> characters = new List<Character>();
        foreach (Character person in book.Characters)
        {
            if (kept.Contains(person.Id))
            {
                characters.Add(person);
            }
        }

        List<Marriage> marriages = new List<Marriage>();
        foreach (Marriage marriage in book.Marriages)
        {
            if (kept.Contains(marriage.FirstId))
            {
                marriages.Add(marriage);
            }
        }

        List<StateFunction> offices = new List<StateFunction>();
        List<Holding> holdings = new List<Holding>();
        if (office != null)
        {
            offices.Add(office);
            holdings = book.HoldingsOf(office.Id).FindAll(holding => kept.Contains(holding.CharacterId));
        }

        return new CharacterBook(characters, marriages, book.Lineages, offices, holdings, book.CharacterAttributes);
    }

    private static HashSet<string> FamiliesOf(CharacterBook book, IEnumerable<string> people)
    {
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        Queue<string> toVisit = new Queue<string>(people);
        while (toVisit.Count > 0)
        {
            string id = toVisit.Dequeue();
            Character? person = book.Find(id);
            if (person == null || !kept.Add(id))
            {
                continue;
            }

            foreach (string parent in person.AllParentIds())
            {
                toVisit.Enqueue(parent);
            }

            foreach (Marriage marriage in book.MarriagesOf(id))
            {
                toVisit.Enqueue(marriage.OtherThan(id));
            }

            foreach (bool adoptive in new[] { false, true })
            {
                foreach (Character child in book.ChildrenOf(id, adoptive))
                {
                    toVisit.Enqueue(child.Id);
                }
            }
        }

        return kept;
    }
}
