// CharacterListing.cs (subset 3.3 Interface)
//
// WHAT: the rows of the lists of characters (format 1.13): one row per
// character (name with nickname, years, and the date shown's "alive, 34"), sorted by
// name, then by birth. The notes are searched too (ObjectListing.cs).
//
// WHY APART FROM THE WINDOWS: the Characters window and the "choose a
// person" windows show the same rows; the rules are plain code, tested
// without a window.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Builds the rows of character lists (see the file header).</summary>
public static class CharacterListing
{
    /// <summary>One row per character, sorted by name then birth.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="shownNumber">The number at which "alive, 34" is told: the date shown, the filter's "Alive" date, or when a new holder starts (ObjectFilterPanel.AgesAt); null when no date is known.</param>
    /// <returns>A new list.</returns>
    public static List<ObjectRow> RowsOf(CharacterBook book, double? shownNumber)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<Character> people = new List<Character>(book.Characters);

        // Each sorting name is made once: a sort compares every person many times.
        Dictionary<string, string> sortNames = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Character person in people)
        {
            sortNames[person.Id] = book.SortNameOf(person);
        }

        people.Sort((a, b) =>
        {
            int byName = ObjectListing.CompareNames(sortNames[a.Id], sortNames[b.Id]);
            return byName != 0 ? byName : CharacterBook.CompareByBirth(a, b);
        });

        List<ObjectRow> rows = new List<ObjectRow>(people.Count);
        foreach (Character person in people)
        {
            string alive = shownNumber == null ? "" : LifeSpan.InWords(person, shownNumber.Value);
            rows.Add(new ObjectRow(person.Id, book.WholeNameOf(person), person.YearsText, alive, person.Notes)
            {
                SortName = sortNames[person.Id],
                Tags = person.Tags,
                Date = person.Birth.Number,
            });
        }

        return rows;
    }
}
